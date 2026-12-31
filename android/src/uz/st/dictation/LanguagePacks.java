package uz.st.dictation;

import android.content.Context;
import android.content.SharedPreferences;
import android.os.Handler;
import android.os.Looper;
import android.util.Log;
import java.io.*;
import java.lang.ref.WeakReference;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.file.Files;
import java.nio.file.StandardCopyOption;
import java.security.MessageDigest;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.zip.GZIPInputStream;

final class LanguagePacks {
    interface Listener { void packsChanged(); }
    private static final Handler MAIN=new Handler(Looper.getMainLooper());
    private static final ExecutorService WORK=Executors.newSingleThreadExecutor();
    private static WeakReference<Listener> listener=new WeakReference<>(null);
    private static Job current;
    private static int percent;
    private static String message="";
    private static final class Job {
        final PackCatalog.Pack pack;
        volatile boolean cancelled;
        Job(PackCatalog.Pack p) { pack=p; }
        void check() throws IOException { if(cancelled) throw new IOException("cancelled"); }
    }
    static void attach(Listener l) { listener=new WeakReference<>(l); }
    static void detach(Listener l) { if(listener.get()==l) listener.clear(); }
    private static void changed() { Listener l=listener.get(); if(l!=null) l.packsChanged(); }
    static String active() { return current==null?null:current.pack.id; }
    static int progress() { return percent; }
    static String status() { return message; }
    private static File directory(Context c) { return new File(c.getFilesDir(),"language-models"); }
    private static File model(Context c,String id) { return new File(directory(c),id+".tzf"); }
    static boolean installed(Context c,PackCatalog.Pack p) {
        return p.bundled() || (model(c,p.id).isFile() && model(c,p.id).length()>0);
    }
    static InputStream open(Context c,String filename) throws IOException {
        if(!filename.endsWith(".tzf")) throw new FileNotFoundException();
        PackCatalog.Pack p=PackCatalog.find(filename.substring(0,filename.length()-4));
        if(p==null || p.bundled() || !installed(c,p)) throw new FileNotFoundException();
        return new FileInputStream(model(c,p.id));
    }
    static Map<String,String> available(Context c) {
        Map<String,String> map=new LinkedHashMap<>();
        map.put("uz","uz"); map.put("ru","en-ru-uk"); map.put("en","en-ru-uk"); map.put("uk","en-ru-uk");
        for(PackCatalog.Pack p:PackCatalog.ALL) if(installed(c,p))
            for(String code:p.codes()) if(!map.containsKey(code)) map.put(code,p.id);
        return map;
    }
    static void download(Context context,PackCatalog.Pack p) {
        if(current!=null || p==null || p.bundled() || installed(context,p)) return;
        Context c=context.getApplicationContext();
        Job job=new Job(p); current=job; percent=0; message=""; changed();
        WORK.execute(()->{
            String result="";
            File dir=directory(c), gz=new File(dir,p.id+".gz.part"), out=new File(dir,p.id+".tzf.part");
            try {
                if(!dir.isDirectory() && !dir.mkdirs()) throw new IOException("storage");
                downloadFile(job,gz);
                job.check(); publish(job,86);
                try(InputStream raw=new FileInputStream(gz); GZIPInputStream zip=new GZIPInputStream(raw);
                    OutputStream dst=new FileOutputStream(out)) {
                    byte[] buf=new byte[65536]; long total=0; int n;
                    while((n=zip.read(buf))!=-1) {
                        job.check(); total+=n;
                        if(total>256L*1024*1024) throw new IOException("size");
                        dst.write(buf,0,n);
                    }
                    if(total<1024) throw new IOException("empty");
                }
                job.check();
                try {
                    Files.move(out.toPath(),model(c,p.id).toPath(),StandardCopyOption.REPLACE_EXISTING,StandardCopyOption.ATOMIC_MOVE);
                } catch(java.nio.file.AtomicMoveNotSupportedException e) {
                    Files.move(out.toPath(),model(c,p.id).toPath(),StandardCopyOption.REPLACE_EXISTING);
                }
                result="Til paketi yuklandi.";
            } catch(Exception e) {
                String reason=e.getMessage();
                boolean known=reason!=null && (reason.matches("http [0-9]{3}") ||
                    reason.equals("size") || reason.equals("checksum") || reason.equals("redirect"));
                Log.w("STLanguage","Download failed: "+e.getClass().getSimpleName()+(known?" "+reason:""));
                if(job.cancelled) result="Yuklash bekor qilindi.";
                else if("checksum".equals(reason) || "size".equals(reason)) result="Fayl tekshiruvdan o‘tmadi. Qayta urinib ko‘ring.";
                else if(e instanceof java.net.UnknownHostException) result="Server manzili topilmadi. Internetni tekshiring.";
                else if(e instanceof java.net.SocketTimeoutException) result="Server javobi kechikdi. Qayta urinib ko‘ring.";
                else if(e instanceof javax.net.ssl.SSLException) result="Xavfsiz ulanish amalga oshmadi. Sana va internetni tekshiring.";
                else if(known && reason.startsWith("http ")) result="Server yuklashga javob bermadi ("+reason+").";
                else result="Yuklab bo‘lmadi. Internet va bo‘sh joyni tekshiring.";
            } finally {
                gz.delete(); out.delete();
                final String done=result;
                MAIN.post(()->{ if(current==job) { current=null; percent=0; message=done; changed(); } });
            }
        });
    }
    private static void publish(Job job,int value) {
        MAIN.post(()->{ if(current==job && value!=percent) { percent=value; changed(); } });
    }
    private static void downloadFile(Job job,File dst) throws Exception {
        String address="https://huggingface.co/TelegramMessenger/TinyASR/resolve/"+
            PackCatalog.REVISION+"/models/"+job.pack.id+".tzf.gz";
        HttpURLConnection conn=null;
        try {
            for(int redirects=0;redirects<=5;redirects++) {
                job.check(); URL url=new URL(address);
                if(!"https".equalsIgnoreCase(url.getProtocol())) throw new IOException("https");
                conn=(HttpURLConnection)url.openConnection();
                conn.setInstanceFollowRedirects(false); conn.setConnectTimeout(20000); conn.setReadTimeout(30000);
                conn.setRequestProperty("Accept-Encoding","identity"); conn.setRequestProperty("User-Agent","ST-Android/0.8");
                int code=conn.getResponseCode();
                if(code==301 || code==302 || code==303 || code==307 || code==308) {
                    String location=conn.getHeaderField("Location"); conn.disconnect(); conn=null;
                    if(location==null) throw new IOException("redirect");
                    address=new URL(url,location).toString(); continue;
                }
                if(code!=200) throw new IOException("http "+code);
                long length=conn.getContentLengthLong();
                if(length>0 && length!=job.pack.bytes) throw new IOException("size");
                MessageDigest digest=MessageDigest.getInstance("SHA-256");
                try(InputStream in=conn.getInputStream(); OutputStream out=new FileOutputStream(dst)) {
                    byte[] buf=new byte[65536]; long total=0; int n,last=-1;
                    while((n=in.read(buf))!=-1) {
                        job.check(); total+=n;
                        if(total>job.pack.bytes) throw new IOException("size");
                        digest.update(buf,0,n); out.write(buf,0,n);
                        int progress=(int)(total*85/job.pack.bytes);
                        if(progress!=last) { last=progress; publish(job,progress); }
                    }
                    if(total!=job.pack.bytes) throw new IOException("size");
                }
                StringBuilder hex=new StringBuilder();
                for(byte b:digest.digest()) hex.append(String.format(java.util.Locale.ROOT,"%02x",b&255));
                if(!hex.toString().equals(job.pack.sha)) throw new IOException("checksum");
                return;
            }
            throw new IOException("redirect");
        } finally { if(conn!=null) conn.disconnect(); }
    }
    static void cancel() { if(current!=null) { current.cancelled=true; message="Bekor qilinmoqda…"; changed(); } }
    static boolean remove(Context c,PackCatalog.Pack p) {
        if(current!=null || p==null || p.bundled()) return false;
        if(!model(c,p.id).delete()) { message="Paketni o‘chirib bo‘lmadi."; changed(); return false; }
        SharedPreferences prefs=c.getSharedPreferences("st",Context.MODE_PRIVATE);
        String selected=prefs.getString("language","uz");
        if(!selected.equals("auto") && !available(c).containsKey(selected)) prefs.edit().putString("language","uz").apply();
        message="Til paketi o‘chirildi."; changed(); return true;
    }
    static String name(String code) {
        switch(code) {
            case "auto": return "Avto aniqlash";
            case "uz": return "O‘zbekcha";
            case "ru": return "Русский";
            case "en": return "English";
            case "uk": return "Українська";
            case "tr": return "Türkçe";
            case "kk": return "Қазақша";
            case "ky": return "Кыргызча";
            case "tg": return "Тоҷикӣ";
            case "tk": return "Türkmençe";
            case "es": return "Español";
            case "fr": return "Français";
            case "de": return "Deutsch";
            case "ar": return "العربية";
            case "zh": return "中文";
            case "ja": return "日本語";
            case "ko": return "한국어";
            case "ku-Kurmanji": return "Kurdî (Kurmancî)";
            case "ku-Sorani": return "کوردی (سۆرانی)";
            case "no-Bokmål": return "Norsk (Bokmål)";
            case "no-Nynorsk": return "Norsk (Nynorsk)";
            case "sr_latn": return "Srpski (latin)";
        }
        java.util.Locale locale=java.util.Locale.forLanguageTag(code);
        String display=locale.getDisplayLanguage(locale);
        return display.isEmpty()?code:display.substring(0,1).toUpperCase(locale)+display.substring(1);
    }
    static String[] choices(Context c) {
        java.util.ArrayList<String> codes=new java.util.ArrayList<>(available(c).keySet());
        codes.add("auto"); return codes.toArray(new String[0]);
    }
    static String[] names(String[] codes) {
        String[] names=new String[codes.length];
        for(int i=0;i<codes.length;i++) names[i]=name(codes[i]);
        return names;
    }
    static String searchAlias(String code) {
        switch(code) {
            case "uz": return "o‘zbek uzbek";
            case "ru": return "rus ruscha";
            case "en": return "ingliz inglizcha";
            case "uk": return "ukrain ukraincha";
            case "tr": return "turk turkcha";
            case "az": return "ozarbayjon";
            case "kk": return "qozoq qozoqcha";
            case "ky": return "qirg‘iz qirgiz";
            case "tg": return "tojik tojikcha";
            case "tk": return "turkman";
            case "es": return "ispan ispancha";
            case "fr": return "fransuz fransuzcha";
            case "de": return "nemis nemischa";
            case "ar": return "arab arabcha";
            case "zh": return "xitoy xitoycha";
            case "ja": return "yapon yaponcha";
            case "ko": return "koreys koreyscha";
            case "hi": return "hind hindcha";
            case "fa": return "fors forscha";
            case "it": return "italyan italyancha";
            case "pt": return "portugal portugalcha";
            default: return "";
        }
    }
    private LanguagePacks() {}
}
