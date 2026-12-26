package com.uaresoft.ragebait.bridge;

import android.app.Activity;
import android.app.Application;
import android.content.Context;
import android.content.Intent;
import android.os.Bundle;
import android.os.Process;

/**
 * Unity can start only once in a process. If Android creates the game screen a second time in the same
 * process, Unity crashes ("UnityFoldingFeaturesWrapper.init() should be called only once"). This restarts
 * the game in a fresh process instead. A normal launch is not touched. Android 10 and newer.
 */
final class LaunchGuard implements Application.ActivityLifecycleCallbacks {
    private static final String GAME = "com.unity3d.player.UnityPlayerGameActivity";
    private boolean started;

    static void install(Context context) {
        Context app = context == null ? null : context.getApplicationContext();
        if (app instanceof Application) ((Application) app).registerActivityLifecycleCallbacks(new LaunchGuard());
    }

    @Override public void onActivityPreCreated(Activity activity, Bundle state) {
        if (!GAME.equals(activity.getClass().getName())) return;
        if (!started) { started = true; return; }
        try {
            activity.startActivity(new Intent(activity, RestartActivity.class)
                    .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
                    .putExtra(RestartActivity.OLD_PROCESS, Process.myPid()));
        } catch (RuntimeException e) {
            return; // Could not restart: leave everything as it was
        }
        Process.killProcess(Process.myPid());
    }

    @Override public void onActivityCreated(Activity activity, Bundle state) { }
    @Override public void onActivityStarted(Activity activity) { }
    @Override public void onActivityResumed(Activity activity) { }
    @Override public void onActivityPaused(Activity activity) { }
    @Override public void onActivityStopped(Activity activity) { }
    @Override public void onActivitySaveInstanceState(Activity activity, Bundle state) { }
    @Override public void onActivityDestroyed(Activity activity) { }
}
