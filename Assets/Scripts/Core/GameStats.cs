using System.Collections.Generic;
using UnityEngine;
#if RAGEBAIT_FIREBASE
using Firebase;
using Firebase.Analytics;
#endif

/// <summary>
/// The only place the game sends statistics from: which level players start, die on, finish and leave.
/// Uses Firebase Analytics, compiled only when RAGEBAIT_FIREBASE is defined (Player Settings > Android).
/// Nothing is sent before Google's consent form says it is fine (AdMobAds calls Allow).
/// </summary>
public static class GameStats
{
    private struct Entry { public string name; public int level; public int deaths; }

    private const int MaxWaiting = 50;
    private static readonly Queue<Entry> waiting = new Queue<Entry>(); // Happened before Firebase was ready
    private static int lastStarted;
    private static bool allowed;

    /// <summary>True once Firebase is running and events go out straight away.</summary>
    public static bool Ready { get; private set; }

    // The Editor keeps old values between two plays (domain reload is off), but Firebase shuts down after each one
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        waiting.Clear();
        lastStarted = 0;
        allowed = Ready = false;
    }

    /// <summary>A retry reloads the scene, so the same level in a row counts as one start.</summary>
    public static void LevelStart(int level, int deaths)
    {
        if (level == lastStarted) return;
        lastStarted = level;
        Send("level_start", level, deaths);
    }

    public static void LevelDeath(int level, int deaths) => Send("level_death", level, deaths);
    public static void LevelComplete(int level, int deaths) => Send("level_complete", level, deaths);
    public static void HintUnlocked(int level, int deaths) => Send("hint_unlocked", level, deaths);
    public static void LevelSkipped(int level, int deaths) => Send("level_skipped", level, deaths);

    /// <summary>Call on the main thread once consent is settled. Safe to call again.</summary>
    public static void Allow()
    {
        if (allowed) return;
        allowed = true;
#if RAGEBAIT_FIREBASE
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task => AdsManager.OnMainThread(() =>
        {
            if (task.IsFaulted || task.IsCanceled || task.Result != DependencyStatus.Available)
            {
                Debug.LogWarning("Statistics are off: Firebase is not available on this device.");
                waiting.Clear();
                return;
            }
            try { FirebaseAnalytics.SetAnalyticsCollectionEnabled(true); } // Off by default in RagebaitBridge's manifest
            catch (System.Exception e) { TurnOff(e); return; }
            Ready = true;
            while (Ready && waiting.Count > 0) Log(waiting.Dequeue());
        }));
#endif
    }

    private static void Send(string name, int level, int deaths)
    {
        Entry entry = new Entry { name = name, level = level, deaths = deaths };
        if (Ready) Log(entry);
        else if (waiting.Count < MaxWaiting) waiting.Enqueue(entry);
    }

    private static void Log(Entry entry)
    {
#if RAGEBAIT_FIREBASE
        // "level" is text with two digits, so the reports sort 01, 02 ... 10 correctly
        try
        {
            FirebaseAnalytics.LogEvent(entry.name,
                new Parameter("level", entry.level.ToString("00")),
                new Parameter("deaths", (long)entry.deaths));
        }
        catch (System.Exception e) { TurnOff(e); }
#endif
    }

#if RAGEBAIT_FIREBASE
    /// <summary>A problem with statistics must never stop the game, so they just stay off until the next launch.</summary>
    private static void TurnOff(System.Exception e)
    {
        Ready = false;
        waiting.Clear();
        Debug.LogWarning("Statistics are off: " + e.Message);
    }
#endif
}
