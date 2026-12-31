package uz.st.dictation;

import android.annotation.SuppressLint;
import android.content.Context;
import android.net.Uri;
import android.os.Handler;
import android.os.Looper;
import android.view.View;
import android.webkit.JavascriptInterface;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import java.io.ByteArrayInputStream;
import java.io.InputStream;
import java.util.Arrays;
import java.util.HashSet;
import org.json.JSONObject;

final class STEngine {
    interface Listener {
        void ready();
        void started(int id);
        void partial(int id, String text);
        void commit(int id, String text);
        void language(int id, String language, boolean fallback);
        void done(int id);
        void error(int id, String message);
    }
    private final Handler main = new Handler(Looper.getMainLooper());
    private final Listener listener;
    private final Context context;
    final WebView view;
    private static final HashSet<String> ASSETS = new HashSet<>(Arrays.asList(
        "index.html", "engine.js", "tinyasr.wasm", "silero_vad.onnx",
        "uz.tzf", "en-ru-uk.tzf", "tinylid.bin"));
    @SuppressLint({"SetJavaScriptEnabled", "AddJavascriptInterface"})
    STEngine(Context context, Listener listener) {
        this.context=context.getApplicationContext();
        this.listener = listener;
        view = new WebView(context);
        view.getSettings().setJavaScriptEnabled(true);
        view.getSettings().setAllowFileAccess(false);
        view.getSettings().setAllowContentAccess(false);
        view.setFocusable(false);
        view.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO_HIDE_DESCENDANTS);
        view.setWebViewClient(new WebViewClient() {
            @Override public boolean shouldOverrideUrlLoading(WebView v, WebResourceRequest r) { return true; }
            @Override public WebResourceResponse shouldInterceptRequest(WebView v, WebResourceRequest r) {
                Uri u = r.getUrl();
                String path = u.getPath();
                if (!"https".equals(u.getScheme()) || !"st.local".equals(u.getHost()) ||
                    path == null || !path.startsWith("/")) return denied();
                String name = path.substring(1);
                if (!ASSETS.contains(name)) {
                    try { return new WebResourceResponse("application/octet-stream",null,LanguagePacks.open(context,name)); }
                    catch(Exception e) { return denied(); }
                }
                String mime = name.endsWith(".html") ? "text/html" : name.endsWith(".js") ? "application/javascript" :
                    name.endsWith(".wasm") ? "application/wasm" : "application/octet-stream";
                try {
                    InputStream in = context.getAssets().open(name);
                    return new WebResourceResponse(mime, null, in);
                } catch (Exception e) { return denied(); }
            }
        });
        view.addJavascriptInterface(new Bridge(), "TinyBridge");
        view.loadUrl("https://st.local/index.html");
    }
    private static WebResourceResponse denied() {
        return new WebResourceResponse("text/plain", "UTF-8", 403, "Forbidden", null,
            new ByteArrayInputStream(new byte[0]));
    }
    private void js(String code) { view.evaluateJavascript(code, null); }
    void start(int id, String language, String script) {
        JSONObject models=new JSONObject(LanguagePacks.available(context));
        if (!"auto".equals(language) && !models.has(language)) language = "uz";
        if (!Arrays.asList("latin1995","latin1993","cyrillic").contains(script)) script = "latin1995";
        js("start(" + id + "," + JSONObject.quote(language) + "," + JSONObject.quote(script) + "," + models + ")");
    }
    void audio(int id, String base64) { js("audio(" + id + ",'" + base64 + "')"); }
    void stop(int id) { js("stop(" + id + ")"); }
    void cancel(int id) { js("cancel(" + id + ")"); }
    void destroy() {
        view.removeJavascriptInterface("TinyBridge");
        view.stopLoading();
        view.destroy();
    }
    final class Bridge {
        @JavascriptInterface public void ready() { main.post(() -> listener.ready()); }
        @JavascriptInterface public void started(int id) { main.post(() -> listener.started(id)); }
        @JavascriptInterface public void partial(int id, String s) { main.post(() -> listener.partial(id, s)); }
        @JavascriptInterface public void commit(int id, String s) { main.post(() -> listener.commit(id, s)); }
        @JavascriptInterface public void language(int id, String s, boolean fallback) { main.post(() -> listener.language(id, s, fallback)); }
        @JavascriptInterface public void done(int id) { main.post(() -> listener.done(id)); }
        @JavascriptInterface public void error(int id, String s) { main.post(() -> listener.error(id, s)); }
    }
}
