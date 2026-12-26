package com.uaresoft.ragebait.bridge;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;

import java.io.File;
import java.io.FileNotFoundException;

/** Read-only access to the current share picture and nothing else. */
public class ShareProvider extends ContentProvider {
    private static volatile String filePath;

    static void setFile(String path) { filePath = path; }

    private File file() {
        if (filePath != null) return new File(filePath);
        // The app was restarted while the other app still holds the link
        File inCache = new File(getContext().getCacheDir(), "share/ragebait.png");
        File external = getContext().getExternalCacheDir();
        return inCache.exists() || external == null ? inCache : new File(external, "share/ragebait.png");
    }

    // Runs before the game screen is created, so the launch guard starts from here
    @Override public boolean onCreate() {
        LaunchGuard.install(getContext());
        return true;
    }
    @Override public String getType(Uri uri) { return "image/png"; }

    @Override public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        if (!"r".equals(mode)) throw new SecurityException("Read only");
        return ParcelFileDescriptor.open(file(), ParcelFileDescriptor.MODE_READ_ONLY);
    }

    @Override public Cursor query(Uri uri, String[] projection, String selection, String[] args, String order) {
        String[] columns = projection != null ? projection : new String[] {OpenableColumns.DISPLAY_NAME, OpenableColumns.SIZE};
        Object[] row = new Object[columns.length];
        for (int i = 0; i < columns.length; i++) {
            if (OpenableColumns.DISPLAY_NAME.equals(columns[i])) row[i] = "ragebait.png";
            else if (OpenableColumns.SIZE.equals(columns[i])) row[i] = file().length();
        }
        MatrixCursor cursor = new MatrixCursor(columns, 1);
        cursor.addRow(row);
        return cursor;
    }

    @Override public Uri insert(Uri uri, ContentValues values) { return null; }
    @Override public int delete(Uri uri, String selection, String[] args) { return 0; }
    @Override public int update(Uri uri, ContentValues values, String selection, String[] args) { return 0; }
}
