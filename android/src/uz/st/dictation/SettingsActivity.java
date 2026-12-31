package uz.st.dictation;

import android.Manifest;
import android.app.Activity;
import android.app.AlertDialog;
import android.content.ComponentName;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.os.Build;
import android.os.Bundle;
import android.provider.Settings;
import android.view.Gravity;
import android.view.View;
import android.view.accessibility.AccessibilityManager;
import android.widget.*;

public class SettingsActivity extends Activity {
    private static final String[] SCRIPT={"latin1995","latin1993","cyrillic"};
    private static final String[] SCRIPT_NAMES={"Odatiy lotin","Yangi lotin","Kirill"};
    private SharedPreferences prefs;
    private TextView status, languageValue, scriptValue;
    private Switch floating;
    private boolean refreshing;
    private int dp(float n) { return GlassViews.dp(this,n); }
    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        prefs=getSharedPreferences("st",MODE_PRIVATE);
        getWindow().setStatusBarColor(0xffeaf3ff);
        getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR);
        ScrollView scroll=new ScrollView(this);
        scroll.setBackground(GlassViews.surface(this,0xfff2f8ff,0xffe1edfc,0,0));
        LinearLayout box=new LinearLayout(this); box.setOrientation(LinearLayout.VERTICAL);
        box.setPadding(dp(20),dp(24),dp(20),dp(28)); scroll.addView(box);
        LinearLayout head=new LinearLayout(this); head.setGravity(Gravity.CENTER_VERTICAL);
        box.addView(head,new LinearLayout.LayoutParams(-1,-2));
        ImageView logo=new ImageView(this); logo.setImageResource(R.drawable.st_logo);
        logo.setContentDescription("ST logosi");
        head.addView(logo,new LinearLayout.LayoutParams(dp(60),dp(60)));
        LinearLayout title=new LinearLayout(this); title.setOrientation(LinearLayout.VERTICAL);
        title.setPadding(dp(14),0,0,0); head.addView(title);
        title.addView(GlassViews.label(this,"ST",30,0xff164eae));
        title.addView(GlassViews.label(this,"Speech to Text",14,0xff54769a));
        section(box,"Diktovka");
        LinearLayout dict=card(box);
        floating=new Switch(this); floating.setText("Suzuvchi tugma"); floating.setTextSize(16);
        floating.setTextColor(0xff193a60); floating.setPadding(dp(4),dp(9),dp(4),dp(9));
        dict.addView(floating,new LinearLayout.LayoutParams(-1,-2));
        floating.setOnCheckedChangeListener((b,checked)->{
            if(!refreshing) DictationService.setFloatingVisible(this,checked);
        });
        note(dict,"Yuqoriga surib diktovkani qulflang. Yon tomonga sudrab joyini o‘zgartiring. Chetga tashlasangiz ko‘k tutqich orqali qaytarasiz.");
        languageValue=choice(dict,"Ovoz tili",new String[]{"uz"},new String[]{"O‘zbekcha"},"language","uz");
        scriptValue=choice(dict,"O‘zbekcha yozuv",SCRIPT,SCRIPT_NAMES,"script","latin1995");
        action(dict,"Til modellarini yuklab olish",v->startActivity(new Intent(this,LanguagePacksActivity.class)));
        section(box,"Ruxsatlar");
        LinearLayout permissions=card(box);
        status=GlassViews.label(this,"",14,0xff40658c);
        status.setPadding(dp(4),dp(7),dp(4),dp(8)); permissions.addView(status);
        action(permissions,"Mikrofon ruxsati",v->{
            if(Build.VERSION.SDK_INT>=33) requestPermissions(new String[]{Manifest.permission.RECORD_AUDIO,Manifest.permission.POST_NOTIFICATIONS},1);
            else requestPermissions(new String[]{Manifest.permission.RECORD_AUDIO},1);
        });
        action(permissions,"Maxsus imkoniyatlarda ST’ni yoqish",v->disclosure());
        section(box,"Sinash");
        LinearLayout test=card(box);
        action(test,"Sinov maydoni",v->startActivity(new Intent(this,TestActivity.class)));
        note(test,"Istalgan klaviaturani ishlatishingiz mumkin. Ko‘k tugmadan barmoqni yuqoridagi qulfga suring va gapiring. Tugatish uchun qulfni yoki mikrofonni bosing.");
        setContentView(scroll);
    }
    private void section(LinearLayout box,String text) {
        TextView t=GlassViews.label(this,text,15,0xff456b95);
        t.setPadding(dp(5),dp(18),0,dp(7)); box.addView(t);
    }
    private LinearLayout card(LinearLayout box) {
        LinearLayout c=new LinearLayout(this); c.setOrientation(LinearLayout.VERTICAL);
        c.setPadding(dp(13),dp(8),dp(13),dp(10));
        c.setBackground(GlassViews.surface(this,0xfffcfeff,0xffeaf4ff,21,0xffffffff));
        box.addView(c,new LinearLayout.LayoutParams(-1,-2)); return c;
    }
    private void note(LinearLayout c,String text) {
        TextView t=GlassViews.label(this,text,13,0xff537493);
        t.setPadding(dp(4),dp(5),dp(4),dp(8)); c.addView(t);
    }
    private void action(LinearLayout c,String text,View.OnClickListener click) {
        TextView t=GlassViews.label(this,text,15,0xff175ebc);
        t.setGravity(Gravity.CENTER_VERTICAL); t.setPadding(dp(10),0,dp(10),0);
        t.setBackground(GlassViews.surface(this,0xffe4f1ff,0xffd8e9ff,14,0));
        LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,dp(44)); p.topMargin=dp(6);
        c.addView(t,p); t.setOnClickListener(click);
    }
    private TextView choice(LinearLayout c,String label,String[] values,String[] names,String key,String fallback) {
        LinearLayout row=new LinearLayout(this); row.setGravity(Gravity.CENTER_VERTICAL);
        row.setPadding(dp(4),0,dp(4),0);
        c.addView(row,new LinearLayout.LayoutParams(-1,dp(50)));
        row.addView(GlassViews.label(this,label,15,0xff193a60),new LinearLayout.LayoutParams(0,-2,1));
        TextView value=GlassViews.label(this,"",14,0xff2466bd); row.addView(value);
        value.setText(names[index(values,prefs.getString(key,fallback))]);
        row.setOnClickListener(v->{
            if(key.equals("language")) { chooseLanguage(value); return; }
            new AlertDialog.Builder(this).setTitle(label)
            .setSingleChoiceItems(names,index(values,prefs.getString(key,fallback)),(dialog,which)->{
                prefs.edit().putString(key,values[which]).apply(); value.setText(names[which]); dialog.dismiss();
            }).setNegativeButton("Yopish",null).show();
        });
        return value;
    }
    private void chooseLanguage(TextView value) {
        String[] codes=LanguagePacks.choices(this), names=LanguagePacks.names(codes);
        new AlertDialog.Builder(this).setTitle("Ovoz tili")
            .setSingleChoiceItems(names,index(codes,prefs.getString("language","uz")),(dialog,which)->{
                prefs.edit().putString("language",codes[which]).apply();
                value.setText(names[which]); dialog.dismiss();
            }).setNeutralButton("Til yuklash",(d,w)->startActivity(new Intent(this,LanguagePacksActivity.class)))
            .setNegativeButton("Yopish",null).show();
    }
    private static int index(String[] a,String v) {
        for(int i=0;i<a.length;i++) if(a[i].equals(v)) return i; return 0;
    }
    private void disclosure() {
        new AlertDialog.Builder(this).setTitle("ST qanday ishlaydi?")
                .setMessage("ST maxsus imkoniyatlar xizmatidan faol matn maydoniga yozish va suzuvchi tugmani ko‘rsatish uchun foydalanadi. Ovoz qulfga surib diktovka boshlanganda yoziladi va qurilmada qayta ishlanadi. Parol maydonlarida diktovka o‘chiq.")
            .setNegativeButton("Bekor",null).setPositiveButton("Tushundim",(d,w)->
                startActivity(new Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS))).show();
    }
    private boolean serviceEnabled() {
        AccessibilityManager a=(AccessibilityManager)getSystemService(ACCESSIBILITY_SERVICE);
        ComponentName target=new ComponentName(this,DictationService.class);
        for(android.accessibilityservice.AccessibilityServiceInfo i:a.getEnabledAccessibilityServiceList(-1)) {
            android.content.pm.ServiceInfo s=i.getResolveInfo().serviceInfo;
            if(target.equals(new ComponentName(s.packageName,s.name))) return true;
        }
        return false;
    }
    private void refresh() {
        if(status==null) return;
        status.setText((checkSelfPermission(Manifest.permission.RECORD_AUDIO)==PackageManager.PERMISSION_GRANTED?"Mikrofon tayyor":"Mikrofon ruxsati kerak")+
            " · "+(serviceEnabled()?"ST xizmati yoqilgan":"ST xizmatini yoqing"));
        refreshing=true; floating.setChecked(prefs.getBoolean("orb_enabled",true)); refreshing=false;
        languageValue.setText(LanguagePacks.name(prefs.getString("language","uz")));
        scriptValue.setText(SCRIPT_NAMES[index(SCRIPT,prefs.getString("script","latin1995"))]);
    }
    @Override protected void onResume() { super.onResume(); refresh(); }
    @Override public void onRequestPermissionsResult(int r,String[] p,int[] g) { super.onRequestPermissionsResult(r,p,g); refresh(); }
}
