using UnityEngine;

/// <summary>Player choices from the Settings screen. Saved with PlayerPrefs.</summary>
public static class GameSettings
{
    public static bool SoundOn { get => Get("SoundOn"); set => Set("SoundOn", value); }
    public static bool MusicOn { get => Get("MusicOn"); set => Set("MusicOn", value); }
    public static bool VibrationOn { get => Get("VibrationOn"); set => Set("VibrationOn", value); }
    public static bool NotificationsOn { get => Get("NotificationsOn"); set => Set("NotificationsOn", value); }

    private static bool Get(string key) => PlayerPrefs.GetInt(key, 1) == 1;

    private static void Set(string key, bool value)
    {
        PlayerPrefs.SetInt(key, value ? 1 : 0);
        PlayerPrefs.Save();
        Apply();
    }

    /// <summary>
    /// Sound effects follow the listener volume. The music source ignores the listener,
    /// so sound and music can be switched off separately.
    /// </summary>
    public static void Apply()
    {
        AudioListener.volume = SoundOn ? 1f : 0f;
        BackgroundMusic.ApplySettings();
    }
}
