using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One notification every evening to bring the player back. The game hands the texts to Android each time it is
/// used; Android then shows one per day by itself. Nothing is sent over the internet.
/// </summary>
public static class DailyRoast
{
    // Phone's own time, 24 hour clock
    private const int Hour = 20, Minute = 30;
    // Whoever played this recently is left alone until the next evening
    private const int QuietHours = 4;
    // Ask for permission only once the player has seen a bit of the game
    private const int AskFromLevel = 3;

    private const string Title = "The King";

    private static readonly string[] lines =
    {
        "You were bad yesterday. Let's check today.",
        "I saved your seat. And your failures.",
        "Free this evening? Good. Come and lose.",
        "Your thumbs had all day to rest. No excuses now.",
        "It's quiet here. Nobody is dying. Please fix that.",
        "I told everyone you gave up. Prove me wrong.",
        "Five minutes. That's all I need to ruin your mood.",
        "Good news: I'm still unfair."
    };

    // Only for players who have not finished the game. {0} is their level.
    private static readonly string[] levelLines =
    {
        "Level {0} is still laughing at you.",
        "Level {0} asked about you. I said you were scared.",
        "Still stuck on level {0}? Asking for everyone.",
        "Level {0} is getting bored. Come die a little."
    };

    /// <summary>Call whenever the game starts or is left, so the texts name the right level.</summary>
    public static void Refresh()
    {
        if (!GameSettings.NotificationsOn)
        {
            AndroidBridge.CancelDaily();
            return;
        }

        List<string> all = new List<string>(lines);
        int level = Mathf.Max(1, PlayerPrefs.GetInt("UnlockedLevel", 1));
        if (Application.CanStreamedLevelBeLoaded("Level" + level))
            foreach (string line in levelLines) all.Add(string.Format(line, level));

        for (int i = all.Count - 1; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            (all[i], all[other]) = (all[other], all[i]);
        }
        AndroidBridge.ScheduleDaily(Title, string.Join("\n", all), Hour, Minute, QuietHours);
    }

    /// <summary>Called by the main menu. Shows Android's own question, once. Returns true if it asked.</summary>
    public static bool AskOnce()
    {
        if (!GameSettings.NotificationsOn || PlayerPrefs.GetInt("UnlockedLevel", 1) < AskFromLevel || PlayerPrefs.GetInt("NotifyAsked", 0) == 1) return false;
        PlayerPrefs.SetInt("NotifyAsked", 1);
        PlayerPrefs.Save();
        AndroidBridge.AskNotificationPermission(false);
        return true;
    }

    /// <summary>The toggle in Settings.</summary>
    public static void Switch(bool on)
    {
        GameSettings.NotificationsOn = on;
        if (on) AndroidBridge.AskNotificationPermission(true);
        Refresh();
    }
}
