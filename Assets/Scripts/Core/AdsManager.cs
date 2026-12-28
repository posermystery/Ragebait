using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum AdResult { Rewarded, Skipped, NotAvailable }

/// <summary>
/// The only place the game asks for ads.
///  - Rewarded ad: only when the player taps the hint or skip button and agrees.
///  - Interstitial: after every 3 finished levels, never after a death.
///
/// Real ads need the "Google Mobile Ads" package, the AdMob App ID in Assets > Google Mobile Ads > Settings,
/// and RAGEBAIT_ADMOB in Player Settings > Android > Scripting Define Symbols. All three are set up.
/// A release build uses the real ad units, a Development Build uses Google's test ads,
/// and the Editor on another platform than Android shows a fake "TEST AD".
/// </summary>
public static class AdsManager
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD || RAGEBAIT_TEST_ADS
    // Google's own test ads, so nobody taps a real ad while testing (that can get the AdMob account banned)
    public const string RewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917";
    public const string InterstitialAdUnitId = "ca-app-pub-3940256099942544/1033173712";
#else
    public const string RewardedAdUnitId = "ca-app-pub-6018407935909292/5452495318";
    public const string InterstitialAdUnitId = "ca-app-pub-6018407935909292/2279537064";
#endif
    public const int LevelsPerInterstitial = 3;

    private const string CountKey = "LevelsSinceAd";
    private static readonly Queue<Action> mainThread = new Queue<Action>();

    public static bool IsShowing { get; private set; }

    // The Editor keeps static values between two plays, so an ad left open would block the next play
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        IsShowing = false;
        AudioListener.pause = false;
        lock (mainThread) mainThread.Clear();
#if RAGEBAIT_ADMOB
        AdMobAds.Reset();
#endif
    }

    public static void Init()
    {
#if RAGEBAIT_ADMOB
        AdMobAds.Init();
#endif
    }

    /// <summary>True where the law wants a way to change the ad consent later (Europe, for example).</summary>
    public static bool PrivacyChoicesNeeded
    {
        get
        {
#if RAGEBAIT_ADMOB
            return AdMobAds.PrivacyChoicesNeeded;
#else
            return false;
#endif
        }
    }

    public static void ShowPrivacyChoices()
    {
#if RAGEBAIT_ADMOB
        AdMobAds.ShowPrivacyChoices();
#endif
    }

    /// <summary>Ad callbacks can arrive on another thread, so they are run from GameSystems.Update.</summary>
    public static void OnMainThread(Action action)
    {
        lock (mainThread) mainThread.Enqueue(action);
    }

    public static void Tick()
    {
        while (true)
        {
            Action action;
            lock (mainThread)
            {
                if (mainThread.Count == 0) return;
                action = mainThread.Dequeue();
            }
            action();
        }
    }

    // ---------------------------------------------------------------- rewarded

    public static void ShowRewarded(Action<AdResult> done)
    {
        if (IsShowing) return;
        Action<AdResult> finish = result => { End(); done(result); };
#if RAGEBAIT_ADMOB
        if (!AdMobAds.RewardedReady) { done(AdResult.NotAvailable); return; }
        Begin();
        AdMobAds.ShowRewarded(finish);
#elif UNITY_EDITOR || DEVELOPMENT_BUILD
        Begin();
        GameSystems.Run(FakeAd("TEST AD (rewarded)", () => finish(AdResult.Rewarded)));
#else
        done(AdResult.NotAvailable);
#endif
    }

    // ---------------------------------------------------------------- interstitial

    public static void CountFinishedLevel()
    {
        PlayerPrefs.SetInt(CountKey, PlayerPrefs.GetInt(CountKey, 0) + 1);
        PlayerPrefs.Save();
    }

    /// <summary>Shows an interstitial if 3 levels were finished since the last one, then calls done.</summary>
    public static void ShowInterstitialIfDue(Action done)
    {
        if (IsShowing || PlayerPrefs.GetInt(CountKey, 0) < LevelsPerInterstitial) { done(); return; }
#if RAGEBAIT_ADMOB
        if (!AdMobAds.InterstitialReady) { done(); return; } // Not loaded: try again after the next level
        ResetCount();
        Begin();
        AdMobAds.ShowInterstitial(() => { End(); done(); });
#elif UNITY_EDITOR || DEVELOPMENT_BUILD
        ResetCount();
        Begin();
        GameSystems.Run(FakeAd("TEST AD (interstitial)", () => { End(); done(); }));
#else
        done();
#endif
    }

    private static void ResetCount()
    {
        PlayerPrefs.SetInt(CountKey, 0);
        PlayerPrefs.Save();
    }

    private static void Begin()
    {
        IsShowing = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    private static void End()
    {
        IsShowing = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    private static IEnumerator FakeAd(string title, Action done)
    {
        Canvas canvas = GameUI.NewCanvas("FakeAd", 20000);
        UnityEngine.Object.DontDestroyOnLoad(canvas.gameObject);
        GameObject back = new GameObject("Back");
        back.AddComponent<UnityEngine.UI.Image>().color = new Color(0.1f, 0.25f, 0.5f);
        GameUI.Fill(back, canvas.transform);
        GameUI.Label(title + "\n\nThe real ad goes here", canvas.transform, Vector2.zero, new Vector2(900f, 500f), 60, Color.white);
        yield return new WaitForSecondsRealtime(1.5f);
        UnityEngine.Object.Destroy(canvas.gameObject);
        done();
    }
}
