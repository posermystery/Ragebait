package com.uaresoft.ragebait.bridge;

import android.app.Activity;
import android.content.Context;
import android.content.SharedPreferences;
import android.util.Log;

import com.google.android.play.core.appupdate.AppUpdateManager;
import com.google.android.play.core.appupdate.AppUpdateManagerFactory;
import com.google.android.play.core.appupdate.AppUpdateOptions;
import com.google.android.play.core.install.model.AppUpdateType;
import com.google.android.play.core.install.model.InstallStatus;
import com.google.android.play.core.install.model.UpdateAvailability;

/**
 * Google Play's own small update popup. The download runs while the game is played;
 * UpdatePrompt.cs then offers the restart. Only works in copies installed from Google Play.
 */
public final class Updates {
    private static final String TAG = "RagebaitUpdates";
    private static final long ONE_DAY = 24 * 3600000L;

    private static AppUpdateManager manager;
    private static volatile boolean ready;

    private Updates() {}

    public static void check(Activity activity) {
        activity.runOnUiThread(() -> {
            if (manager == null) {
                manager = AppUpdateManagerFactory.create(activity.getApplicationContext());
                manager.registerListener(state -> ready = state.installStatus() == InstallStatus.DOWNLOADED);
            }
            manager.getAppUpdateInfo().addOnSuccessListener(info -> {
                if (info.installStatus() == InstallStatus.DOWNLOADED) { // Downloaded last time, never restarted
                    ready = true;
                    return;
                }
                if (info.updateAvailability() != UpdateAvailability.UPDATE_AVAILABLE || !info.isUpdateTypeAllowed(AppUpdateType.FLEXIBLE)) return;

                // Whoever says no is asked again the next day at the earliest
                SharedPreferences prefs = activity.getSharedPreferences("ragebait_updates", Context.MODE_PRIVATE);
                long now = System.currentTimeMillis();
                if (Math.abs(now - prefs.getLong("asked", 0)) < ONE_DAY || activity.isFinishing()) return;
                prefs.edit().putLong("asked", now).apply();
                manager.startUpdateFlow(info, activity, AppUpdateOptions.newBuilder(AppUpdateType.FLEXIBLE).build());
            }).addOnFailureListener(e -> Log.w(TAG, "No update check: " + e.getMessage()));
        });
    }

    /** True once a new version is downloaded and only needs a restart. */
    public static boolean isReady(Activity activity) { return ready; }

    /** Installs the downloaded version and restarts the game. */
    public static void install(Activity activity) {
        activity.runOnUiThread(() -> { if (manager != null) manager.completeUpdate(); });
    }
}
