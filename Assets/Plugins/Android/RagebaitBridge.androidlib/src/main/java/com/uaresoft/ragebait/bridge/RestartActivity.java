package com.uaresoft.ragebait.bridge;

import android.app.Activity;
import android.content.Intent;
import android.os.Bundle;
import android.os.Process;

/** Invisible, runs in its own small process: ends the old game process and opens the game again. See LaunchGuard. */
public class RestartActivity extends Activity {
    static final String OLD_PROCESS = "oldProcess";

    @Override protected void onCreate(Bundle state) {
        super.onCreate(state);
        int old = getIntent().getIntExtra(OLD_PROCESS, 0);
        if (old > 0 && old != Process.myPid()) Process.killProcess(old);
        Intent game = getPackageManager().getLaunchIntentForPackage(getPackageName());
        if (game != null) startActivity(game.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK));
        finish();
    }
}
