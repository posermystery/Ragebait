using UnityEngine;

/// <summary>Calls into Assets/Plugins/Android/RagebaitBridge.androidlib. Does nothing outside Android.</summary>
public static class AndroidBridge
{
    private static void Call(string method, params object[] args) => CallClass("Bridge", method, args);

    private static void CallClass(string className, string method, params object[] args)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaClass bridge = new AndroidJavaClass("com.uaresoft.ragebait.bridge." + className))
            {
                object[] all = new object[args.Length + 1];
                all[0] = activity;
                args.CopyTo(all, 1);
                bridge.CallStatic(method, all);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("AndroidBridge " + className + "." + method + " failed: " + e.Message);
        }
#endif
    }

    public static void Vibrate(int milliseconds, int strength)
    {
        if (GameSettings.VibrationOn) Call("vibrate", milliseconds, strength);
    }

    public static void ShareImage(string path, string text) => Call("shareImage", path, text);

    /// <summary>Google Play's own rating popup. Google decides whether it really appears.</summary>
    public static void RequestReview() => Call("requestReview");

    /// <summary>One notification a day at this time. messages: one text per line.</summary>
    public static void ScheduleDaily(string title, string messages, int hour, int minute, int quietHours)
        => CallClass("DailyRoast", "schedule", title, messages, hour, minute, quietHours);

    public static void CancelDaily() => CallClass("DailyRoast", "cancel");

    /// <summary>True while any charger or USB cable is connected, even if the battery is full.</summary>
    public static bool IsPluggedIn() => Ask("Bridge", "isPluggedIn");

    /// <summary>Lets Google Play show its update popup if there is a newer version.</summary>
    public static void CheckForUpdate() => CallClass("Updates", "check");
    public static bool UpdateReady() => Ask("Updates", "isReady");
    public static void InstallUpdate() => CallClass("Updates", "install");

    /// <summary>Volume of games and music on the phone, 0 to 100. -1 if it can't be read.</summary>
    public static int MediaVolume() => Get("Bridge", "mediaVolume", -1);

    /// <summary>1 if the phone is in airplane mode, 0 if not, -1 if it can't be read.</summary>
    public static int AirplaneMode() => Get("Bridge", "airplaneMode", -1);

    /// <summary>Screen brightness set on the phone, 0 to 100. -1 if it can't be read.</summary>
    public static int Brightness() => Get("Bridge", "brightness", -1);

    /// <summary>1 if the phone's battery saver is on, 0 if not, -1 if it can't be read.</summary>
    public static int BatterySaver() => Get("Bridge", "batterySaver", -1);

    // A yes or no question. Always no outside Android.
    private static bool Ask(string className, string method) => Get(className, method, false);

    private static T Get<T>(string className, string method, T fallback)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaClass bridge = new AndroidJavaClass("com.uaresoft.ragebait.bridge." + className))
                return bridge.CallStatic<T>(method, activity);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("AndroidBridge " + className + "." + method + " failed: " + e.Message);
        }
#endif
        return fallback;
    }

    public static void AskNotificationPermission(bool fromSettings) => CallClass("DailyRoast", "askPermission", fromSettings);
}
