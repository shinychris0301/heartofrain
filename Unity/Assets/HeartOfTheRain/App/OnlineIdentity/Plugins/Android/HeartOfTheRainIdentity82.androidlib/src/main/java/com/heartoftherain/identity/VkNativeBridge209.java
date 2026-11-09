package com.heartoftherain.identity;

import android.app.Activity;
import android.content.ComponentName;
import android.content.Intent;
import android.content.pm.PackageManager;
import java.util.regex.Pattern;

/** In-memory, single-flight bridge. No VK code or token is logged or persisted. */
public final class VkNativeBridge209 {
    private static final Pattern PROOF = Pattern.compile("[A-Za-z0-9_-]{43}");
    private static boolean busy;
    private static String result;

    private VkNativeBridge209() {}

    public static synchronized boolean begin(Activity caller, String state, String challenge) {
        if (busy || caller == null || state == null || challenge == null
                || !PROOF.matcher(state).matches() || !PROOF.matcher(challenge).matches()) return false;
        try {
            android.content.pm.ActivityInfo info = caller.getPackageManager().getActivityInfo(
                    new ComponentName(caller, "com.vk.id.internal.auth.AuthActivity"), PackageManager.GET_META_DATA);
            String secret = info.metaData == null ? null : info.metaData.getString("VKIDClientSecret");
            if (secret == null || secret.isEmpty() || "UNCONFIGURED".equals(secret)) return false;
        } catch (Exception missingConfiguration) { return false; }
        busy = true;
        result = null;
        try {
            Intent intent = new Intent(caller, VkNativeAuthActivity209.class);
            intent.putExtra("state", state);
            intent.putExtra("challenge", challenge);
            caller.startActivity(intent);
            return true;
        } catch (RuntimeException failure) {
            busy = false;
            return false;
        }
    }

    static synchronized void complete(String value) {
        if (!busy) return;
        result = value;
        busy = false;
    }

    public static synchronized String takeResult() {
        String value = result;
        result = null;
        return value;
    }
}
