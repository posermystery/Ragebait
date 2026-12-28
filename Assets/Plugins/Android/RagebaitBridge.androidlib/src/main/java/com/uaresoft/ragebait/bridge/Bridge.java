package com.uaresoft.ragebait.bridge;

import android.app.Activity;
import android.content.ClipData;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.content.res.Resources;
import android.media.AudioManager;
import android.net.Uri;
import android.os.BatteryManager;
import android.os.PowerManager;
import android.os.VibrationEffect;
import android.os.Vibrator;
import android.provider.Settings;
import android.util.Log;

import com.google.android.play.core.review.ReviewManager;
import com.google.android.play.core.review.ReviewManagerFactory;

/** Called from AndroidBridge.cs. */
public final class Bridge {
    private static final String TAG = "RagebaitBridge";

    private Bridge() {}

    public static void vibrate(Activity activity, int milliseconds, int strength) {
        Vibrator vibrator = (Vibrator) activity.getSystemService(Context.VIBRATOR_SERVICE);
        if (vibrator == null || !vibrator.hasVibrator()) return;
        int amplitude = vibrator.hasAmplitudeControl() ? strength : VibrationEffect.DEFAULT_AMPLITUDE;
        vibrator.vibrate(VibrationEffect.createOneShot(milliseconds, amplitude));
    }

    /** Level 15. Also true when the battery is full or the phone has paused charging. */
    public static boolean isPluggedIn(Activity activity) {
        Intent battery = activity.registerReceiver(null, new IntentFilter(Intent.ACTION_BATTERY_CHANGED));
        return battery != null && battery.getIntExtra(BatteryManager.EXTRA_PLUGGED, 0) != 0;
    }

    /** Level 17. Volume of games and music, 0 to 100. The volume keys always change this one while the game is open. */
    public static int mediaVolume(Activity activity) {
        if (activity.getVolumeControlStream() != AudioManager.STREAM_MUSIC) {
            activity.runOnUiThread(() -> activity.setVolumeControlStream(AudioManager.STREAM_MUSIC));
        }
        AudioManager audio = (AudioManager) activity.getSystemService(Context.AUDIO_SERVICE);
        int max = audio.getStreamMaxVolume(AudioManager.STREAM_MUSIC);
        return max <= 0 ? -1 : (int) Math.ceil(audio.getStreamVolume(AudioManager.STREAM_MUSIC) * 100.0 / max);
    }

    /** Level 21. 1 while the phone is in airplane mode, also when Wi-Fi was switched on again. Needs no permission. */
    public static int airplaneMode(Activity activity) {
        return Settings.Global.getInt(activity.getContentResolver(), Settings.Global.AIRPLANE_MODE_ON, 0) != 0 ? 1 : 0;
    }

    /** Level 22. The brightness slider, 0 to 100, or -1. Reading it needs no permission. */
    public static int brightness(Activity activity) {
        int now = Settings.System.getInt(activity.getContentResolver(), Settings.System.SCREEN_BRIGHTNESS, -1);
        if (now < 0) return -1;
        // Usually 255, but some phones count much further
        int max = 255;
        Resources system = Resources.getSystem();
        int id = system.getIdentifier("config_screenBrightnessSettingMaximum", "integer", "android");
        if (id != 0) max = Math.max(max, system.getInteger(id));
        return Math.min(100, Math.round(now * 100f / max));
    }

    /** Level 23. 1 while the battery saver is on. Needs no permission. */
    public static int batterySaver(Activity activity) {
        PowerManager power = (PowerManager) activity.getSystemService(Context.POWER_SERVICE);
        if (power != null && power.isPowerSaveMode()) return 1;
        try {
            // Xiaomi has its own battery saver and does not always tell Android about it
            return Settings.System.getInt(activity.getContentResolver(), "POWER_SAVE_MODE_OPEN", 0) == 1 ? 1 : 0;
        } catch (RuntimeException e) {
            return 0;
        }
    }

    public static void shareImage(Activity activity, String path, String text) {
        ShareProvider.setFile(path);
        Uri uri = Uri.parse("content://" + activity.getPackageName() + ".sharecard/ragebait.png");
        Intent send = new Intent(Intent.ACTION_SEND);
        send.setType("image/png");
        send.putExtra(Intent.EXTRA_STREAM, uri);
        send.putExtra(Intent.EXTRA_TEXT, text);
        send.setClipData(ClipData.newRawUri("", uri));
        send.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
        activity.runOnUiThread(() -> activity.startActivity(Intent.createChooser(send, null)));
    }

    public static void requestReview(Activity activity) {
        activity.runOnUiThread(() -> {
            ReviewManager manager = ReviewManagerFactory.create(activity);
            manager.requestReviewFlow().addOnCompleteListener(request -> {
                if (!request.isSuccessful()) {
                    Log.w(TAG, "Review popup not available", request.getException());
                    return;
                }
                manager.launchReviewFlow(activity, request.getResult());
            });
        });
    }
}
