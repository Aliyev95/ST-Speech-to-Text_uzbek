package uz.st.dictation;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.Context;
import android.content.SharedPreferences;
import android.os.Bundle;
import android.text.Editable;
import android.text.TextWatcher;
import android.view.Gravity;
import android.view.View;
import android.view.inputmethod.InputMethodManager;
import android.widget.*;
import java.util.ArrayList;
import java.util.Locale;

public class LanguagePacksActivity extends Activity implements LanguagePacks.Listener {
    private LinearLayout rows;
    private TextView status, cancel;
    private ProgressBar progress;
    private EditText search;
    private String previousActive;
    private int dp(float n) { return GlassViews.dp(this,n); }
    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        getWindow().setStatusBarColor(0xffeaf3ff);
        getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR);
        LinearLayout page=new LinearLayout(this); page.setOrientation(LinearLayout.VERTICAL);
        page.setPadding(dp(18),dp(12),dp(18),0);
        page.setBackground(GlassViews.surface(this,0xfff2f8ff,0xffe1edfc,0,0));
        LinearLayout header=new LinearLayout(this); header.setGravity(Gravity.CENTER_VERTICAL); page.addView(header);
        TextView back=GlassViews.label(this,"‹",30,0xff175ebc); back.setGravity(Gravity.CENTER);
        back.setContentDescription("Orqaga"); header.addView(back,new LinearLayout.LayoutParams(dp(40),dp(44)));
        back.setOnClickListener(v->finish());
        TextView title=GlassViews.label(this,"Til modellari",23,0xff164eae);
        title.setPadding(dp(8),0,0,0); header.addView(title);
        TextView note=GlassViews.label(this,"TinyASR paketlarini yuklang. Yuklangan tillar internetsiz ishlaydi.",14,0xff537493);
        note.setPadding(dp(4),dp(5),dp(4),dp(10)); page.addView(note);
        search=new EditText(this); search.setSingleLine(true); search.setTextSize(16);
        search.setHint("Tilni qidirish"); search.setPadding(dp(14),0,dp(14),0);
        search.setBackground(GlassViews.surface(this,0xfffcfeff,0xffeaf4ff,18,0xffffffff));
        page.setFocusableInTouchMode(true); page.addView(search,new LinearLayout.LayoutParams(-1,dp(46)));
        page.requestFocus();
        LinearLayout transfer=new LinearLayout(this); transfer.setGravity(Gravity.CENTER_VERTICAL);
        transfer.setPadding(dp(4),dp(7),dp(4),0); page.addView(transfer);
        status=GlassViews.label(this,"",13,0xff40658c);
        transfer.addView(status,new LinearLayout.LayoutParams(0,-2,1));
        cancel=GlassViews.label(this,"Bekor qilish",14,0xff175ebc);
        cancel.setPadding(dp(8),dp(7),dp(8),dp(7)); transfer.addView(cancel);
        cancel.setOnClickListener(v->LanguagePacks.cancel());
        progress=new ProgressBar(this,null,android.R.attr.progressBarStyleHorizontal);
        progress.setMax(100); page.addView(progress,new LinearLayout.LayoutParams(-1,dp(8)));
        ScrollView scroll=new ScrollView(this); page.addView(scroll,new LinearLayout.LayoutParams(-1,0,1));
        rows=new LinearLayout(this); rows.setOrientation(LinearLayout.VERTICAL);
        rows.setPadding(0,dp(6),0,dp(20)); scroll.addView(rows);
        setContentView(page);
        search.addTextChangedListener(new TextWatcher() {
            public void beforeTextChanged(CharSequence s,int start,int count,int after) {}
            public void onTextChanged(CharSequence s,int start,int before,int count) { renderRows(); }
            public void afterTextChanged(Editable s) {}
        });
    }
    @Override protected void onStart() { super.onStart(); LanguagePacks.attach(this); previousActive=null; renderRows(); packsChanged(); }
    @Override protected void onStop() { LanguagePacks.detach(this); super.onStop(); }
    @Override public void packsChanged() {
        String active=LanguagePacks.active();
        if(active!=null) {
            status.setText("Yuklanmoqda · "+LanguagePacks.progress()+"%");
            progress.setProgress(LanguagePacks.progress());
        } else status.setText(LanguagePacks.status());
        cancel.setVisibility(active==null?View.GONE:View.VISIBLE);
        progress.setVisibility(active==null?View.GONE:View.VISIBLE);
        if(active==null || !active.equals(previousActive)) renderRows();
        previousActive=active;
    }
    private String label(PackCatalog.Pack p) {
        StringBuilder b=new StringBuilder();
        for(String code:p.codes()) {
            if(b.length()>0) b.append(" · ");
            b.append(LanguagePacks.name(code));
        }
        return b.toString();
    }
    private void renderRows() {
        if(rows==null) return;
        rows.removeAllViews();
        String query=fold(search.getText().toString().trim());
        ArrayList<PackCatalog.Pack> local=new ArrayList<>(), remote=new ArrayList<>();
        for(PackCatalog.Pack p:PackCatalog.ALL) {
            StringBuilder aliases=new StringBuilder();
            for(String code:p.codes()) aliases.append(' ').append(LanguagePacks.searchAlias(code));
            String hay=fold(label(p)+" "+p.id+" "+String.join(" ",p.codes())+aliases);
            if(!hay.contains(query)) continue;
            (LanguagePacks.installed(this,p)?local:remote).add(p);
        }
        if(!local.isEmpty()) { heading("O‘rnatilgan"); for(PackCatalog.Pack p:local) addPack(p); }
        if(!remote.isEmpty()) { heading("Yuklab olish mumkin"); for(PackCatalog.Pack p:remote) addPack(p); }
        if(local.isEmpty() && remote.isEmpty()) heading("Til topilmadi");
    }
    private String fold(String s) {
        return java.text.Normalizer.normalize(s,java.text.Normalizer.Form.NFD)
            .replaceAll("\\p{M}+","").toLowerCase(Locale.ROOT);
    }
    private void heading(String s) {
        TextView t=GlassViews.label(this,s,15,0xff456b95);
        t.setPadding(dp(4),dp(13),0,dp(5)); rows.addView(t);
    }
    private void addPack(PackCatalog.Pack p) {
        boolean installed=LanguagePacks.installed(this,p);
        LinearLayout box=new LinearLayout(this); box.setOrientation(LinearLayout.VERTICAL);
        box.setPadding(dp(12),dp(10),dp(12),dp(10));
        box.setBackground(GlassViews.surface(this,0xfffcfeff,0xffeaf4ff,18,0xffffffff));
        LinearLayout.LayoutParams bp=new LinearLayout.LayoutParams(-1,-2); bp.topMargin=dp(6); rows.addView(box,bp);
        TextView name=GlassViews.label(this,label(p),15,0xff193a60); box.addView(name);
        String detail=p.bundled()?"Ilovaga kiritilgan":installed?"Yuklangan · "+size(p):size(p)+" · yuklama";
        TextView sub=GlassViews.label(this,detail,12,0xff537493);
        sub.setPadding(0,dp(3),0,dp(5)); box.addView(sub);
        LinearLayout actions=new LinearLayout(this); actions.setGravity(Gravity.CENTER_VERTICAL); box.addView(actions);
        boolean enabled=LanguagePacks.active()==null;
        if(installed) {
            button(actions,"Tanlash",enabled,v->select(p));
            if(!p.bundled()) button(actions,"O‘chirish",enabled,v->confirmRemove(p));
        } else button(actions,"Yuklab olish",enabled,v->{
            ((InputMethodManager)getSystemService(Context.INPUT_METHOD_SERVICE)).hideSoftInputFromWindow(search.getWindowToken(),0);
            LanguagePacks.download(this,p);
        });
    }
    private String size(PackCatalog.Pack p) { return String.format(Locale.US,"%.1f MiB",p.bytes/1048576.0); }
    private void button(LinearLayout parent,String text,boolean enabled,View.OnClickListener action) {
        TextView b=GlassViews.label(this,text,14,0xff175ebc);
        b.setGravity(Gravity.CENTER); b.setPadding(dp(12),0,dp(12),0);
        b.setBackground(GlassViews.surface(this,0xffe4f1ff,0xffd8e9ff,16,0));
        LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-2,dp(36)); lp.rightMargin=dp(7);
        parent.addView(b,lp); b.setEnabled(enabled); b.setAlpha(enabled?1f:.45f); b.setOnClickListener(action);
    }
    private void select(PackCatalog.Pack p) {
        String[] codes=p.codes();
        new AlertDialog.Builder(this).setTitle("Ovoz tilini tanlang")
            .setItems(LanguagePacks.names(codes),(d,i)->{
                getSharedPreferences("st",MODE_PRIVATE).edit().putString("language",codes[i]).apply();
                finish();
            }).setNegativeButton("Bekor",null).show();
    }
    private void confirmRemove(PackCatalog.Pack p) {
        new AlertDialog.Builder(this).setTitle("Paketni o‘chirish?")
            .setMessage(label(p)).setNegativeButton("Bekor",null)
            .setPositiveButton("O‘chirish",(d,w)->LanguagePacks.remove(this,p)).show();
    }
}
