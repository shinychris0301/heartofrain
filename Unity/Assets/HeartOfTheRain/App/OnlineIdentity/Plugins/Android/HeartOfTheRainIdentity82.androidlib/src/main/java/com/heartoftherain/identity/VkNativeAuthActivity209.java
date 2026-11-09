package com.heartoftherain.identity;

import android.os.Bundle;
import androidx.activity.ComponentActivity;
import com.vk.id.AccessToken;
import com.vk.id.VKID;
import com.vk.id.VKIDAuthFail;
import com.vk.id.auth.AuthCodeData;
import com.vk.id.auth.VKIDAuthCallback;
import com.vk.id.auth.VKIDAuthParams;
import org.json.JSONObject;

/** VK ID Android SDK owns the browser/app redirect; the game receives code only. */
public final class VkNativeAuthActivity209 extends ComponentActivity {
    private boolean finished;

    @Override protected void onCreate(Bundle saved) {
        super.onCreate(saved);
        String state = getIntent().getStringExtra("state");
        String challenge = getIntent().getStringExtra("challenge");
        if (state == null || challenge == null) { end("failed"); return; }
        try {
            VKID.Companion.init(getApplicationContext());
            VKIDAuthParams.Builder builder = new VKIDAuthParams.Builder();
            builder.setState(state);
            builder.setCodeChallenge(challenge);
            VKID.Companion.getInstance().authorize(this, new VKIDAuthCallback() {
                @Override public void onAuth(AccessToken ignored) { end("failed"); }
                @Override public void onAuthCode(AuthCodeData data, boolean isCompletion) {
                    if (!isCompletion || data == null || data.getCode() == null || data.getDeviceId() == null) {
                        end("failed"); return;
                    }
                    try {
                        JSONObject value = new JSONObject();
                        value.put("status", "code");
                        value.put("code", data.getCode());
                        value.put("deviceId", data.getDeviceId());
                        end(value.toString());
                    } catch (Exception ignored) { end("failed"); }
                }
                @Override public void onFail(VKIDAuthFail ignored) { end("cancelled"); }
            }, builder.build());
        } catch (RuntimeException failure) { end("failed"); }
    }

    private void end(String value) {
        if (finished) return;
        finished = true;
        VkNativeBridge209.complete(value.startsWith("{") ? value : "{\"status\":\"" + value + "\"}");
        finish();
    }

    @Override protected void onDestroy() {
        if (!finished && isFinishing()) end("cancelled");
        super.onDestroy();
    }
}
