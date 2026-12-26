package com.uaresoft.ragebait.bridge;

import android.app.Activity;
import android.app.AlarmManager;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.os.Build;
import android.provider.Settings;

import java.util.Calendar;

/**
 * One notification every evening. DailyRoast.cs hands over the time and the texts whenever the game is used;
 * from then on this works without the game running, also after the phone restarts.
 */
public final class DailyRoast extends BroadcastReceiver {
    private static final String PREFS = "ragebait_daily_roast";
    private static final String CHANNEL = "daily_roast";
    private static final String ACTION_SHOW = "com.uaresoft.ragebait.DAILY_ROAST";
    private static final String PERMISSION = "android.permission.POST_NOTIFICATIONS";
    private static final int ID = 830;

    // ------------------------------------------------ called from DailyRoast.cs

    /** @param quietHours no notification this soon after playing; it waits for the next evening instead */
    public static void schedule(Activity activity, String title, String messages, int hour, int minute, int quietHours) {
        prefs(activity).edit()
                .putBoolean("on", true)
                .putString("title", title)
                .putString("messages", messages)
                .putInt("hour", hour)
                .putInt("minute", minute)
                .putLong("notBefore", System.currentTimeMillis() + quietHours * 3600000L)
                .apply();
        notifications(activity).cancel(ID); // Already playing, so an old one is pointless
        setAlarm(activity);
    }

    public static void cancel(Activity activity) {
        prefs(activity).edit().putBoolean("on", false).apply();
        alarms(activity).cancel(showIntent(activity));
        notifications(activity).cancel(ID);
    }

    /**
     * Android 13 and newer show nothing until the player agrees.
     * @param fromSettings the player switched it on: if Android will not ask again, open the phone's settings page
     */
    public static void askPermission(Activity activity, boolean fromSettings) {
        activity.runOnUiThread(() -> {
            boolean asked = prefs(activity).getBoolean("asked", false);
            if (Build.VERSION.SDK_INT >= 33 && activity.checkSelfPermission(PERMISSION) != PackageManager.PERMISSION_GRANTED
                    && (!asked || activity.shouldShowRequestPermissionRationale(PERMISSION))) {
                prefs(activity).edit().putBoolean("asked", true).apply();
                activity.requestPermissions(new String[] { PERMISSION }, ID);
            } else if (fromSettings && !notifications(activity).areNotificationsEnabled()) {
                activity.startActivity(new Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS)
                        .putExtra(Settings.EXTRA_APP_PACKAGE, activity.getPackageName()));
            }
        });
    }

    // ------------------------------------------------ called by Android

    @Override
    public void onReceive(Context context, Intent intent) {
        if (!prefs(context).getBoolean("on", false)) return;
        if (ACTION_SHOW.equals(intent.getAction())) show(context);
        setAlarm(context); // Next evening. Also after a restart, an update or a new time zone.
    }

    private static void setAlarm(Context context) {
        SharedPreferences prefs = prefs(context);
        Calendar next = Calendar.getInstance();
        next.set(Calendar.HOUR_OF_DAY, prefs.getInt("hour", 20));
        next.set(Calendar.MINUTE, prefs.getInt("minute", 30));
        next.set(Calendar.SECOND, 0);
        next.set(Calendar.MILLISECOND, 0);
        long earliest = Math.max(System.currentTimeMillis(), prefs.getLong("notBefore", 0));
        while (next.getTimeInMillis() <= earliest) next.add(Calendar.DAY_OF_YEAR, 1);
        // Not exact to the minute, so no special alarm permission is needed
        alarms(context).setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, next.getTimeInMillis(), showIntent(context));
    }

    private static void show(Context context) {
        SharedPreferences prefs = prefs(context);
        NotificationManager manager = notifications(context);
        Intent launch = context.getPackageManager().getLaunchIntentForPackage(context.getPackageName());
        String[] messages = prefs.getString("messages", "").split("\n");
        if (launch == null || messages[0].isEmpty() || !manager.areNotificationsEnabled()) return;

        int index = prefs.getInt("index", 0);
        prefs.edit().putInt("index", (index + 1) % 100000).apply();
        String text = messages[index % messages.length];

        manager.createNotificationChannel(new NotificationChannel(CHANNEL, "Daily roast", NotificationManager.IMPORTANCE_DEFAULT));
        manager.notify(ID, new Notification.Builder(context, CHANNEL)
                .setSmallIcon(R.drawable.ragebait_notify)
                .setColor(0xFFE41420)
                .setContentTitle(prefs.getString("title", "Ragebait"))
                .setContentText(text)
                .setStyle(new Notification.BigTextStyle().bigText(text))
                .setContentIntent(PendingIntent.getActivity(context, ID, launch, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE))
                .setAutoCancel(true)
                .build());
    }

    private static PendingIntent showIntent(Context context) {
        Intent intent = new Intent(context, DailyRoast.class).setAction(ACTION_SHOW);
        return PendingIntent.getBroadcast(context, ID, intent, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
    }

    private static SharedPreferences prefs(Context context) { return context.getSharedPreferences(PREFS, Context.MODE_PRIVATE); }
    private static AlarmManager alarms(Context context) { return (AlarmManager) context.getSystemService(Context.ALARM_SERVICE); }
    private static NotificationManager notifications(Context context) { return (NotificationManager) context.getSystemService(Context.NOTIFICATION_SERVICE); }
}
