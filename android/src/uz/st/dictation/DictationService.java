package uz.st.dictation;

import android.Manifest;
import android.animation.ValueAnimator;
import android.view.animation.LinearInterpolator;
import android.accessibilityservice.AccessibilityService;
import android.accessibilityservice.AccessibilityServiceInfo;
import android.accessibilityservice.InputMethod;
import android.app.*;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.res.Configuration;
import android.content.pm.PackageManager;
import android.content.pm.ServiceInfo;
import android.graphics.Color;
import android.graphics.PixelFormat;
import android.graphics.Point;
import android.graphics.drawable.ColorDrawable;
import android.graphics.drawable.GradientDrawable;
import android.media.AudioFormat;
import android.media.AudioRecord;
import android.media.MediaRecorder;
import android.os.*;
import android.text.InputType;
import android.util.Base64;
import android.util.Log;
import android.view.Gravity;
import android.view.View;
import android.view.WindowManager;
import android.view.Display;
import android.view.accessibility.AccessibilityEvent;
import android.view.accessibility.AccessibilityNodeInfo;
import android.view.accessibility.AccessibilityWindowInfo;
import android.view.inputmethod.EditorInfo;
import android.text.TextUtils;
import android.widget.TextView;
import android.widget.LinearLayout;
import android.widget.Button;
import android.widget.Toast;
import java.util.List;
import java.lang.ref.WeakReference;

public class DictationService extends AccessibilityService implements STEngine.Listener, OrbView.Gestures {
    private static final String TAG="STDictation", CHANNEL="st_recording";
    private static final int IDLE=0, HELD=1, LOCKED=2, FINISHING=3;
    private final Handler main=new Handler(Looper.getMainLooper());
    private WindowManager wm;
    private STEngine engine;
    private OrbView orb;
    private LockView lock;
    private LockGuideView lockGuide;
    private ValueAnimator lockAnimator;
    private float lockProgress=-1, lockDistance=65, lockSize=30, lockOpen;
    private boolean lockAnimating;
    private GlassViews.Handle handle;
    private GlassViews.Preview preview;
    private GlassViews.Edge edge;
    private LinearLayout menuPanel;
    private LinearLayout positionPanel;
    private SharedPreferences prefs;
    private boolean editing, dragging, edgeAttached, edgeReady, lockHint;
    private float positionX=-1, positionY=-1, touchX, touchY;
    private float beforeX, beforeY;
    private int dragX, dragY;
    private static WeakReference<DictationService> activeService=new WeakReference<>(null);
    static void setFloatingVisible(android.content.Context context,boolean visible) {
        context.getSharedPreferences("st",MODE_PRIVATE).edit()
            .putBoolean("orb_enabled",visible).putBoolean("orb_hidden",false).apply();
        DictationService s=activeService.get();
        if(s!=null) {
            if(!visible && s.mode!=IDLE) s.cancelSession();
            if(!visible) s.editing=false;
            s.updateOverlay();
        }
    }
    static boolean beginPositionEdit() {
        DictationService s=activeService.get();
        if(s==null || s.wm==null) return false;
        if(s.mode!=IDLE) s.cancelSession();
        s.prefs.edit().putBoolean("orb_enabled",true).putBoolean("orb_hidden",false).apply();
        s.editing=true; s.updateOverlay();
        if(!s.orbAttached || s.positionPanel==null) {
            s.editing=false; s.updateOverlay(); return false;
        }
        return true;
    }
    private boolean webAttached, orbAttached, lockAttached, previewAttached, ready, editor, requested, stopSent, foreground, hasInserted;
    private int mode=IDLE, generation;
    private String editorKey="", partial="";
    private AccessibilityNodeInfo legacyTarget;
    private volatile boolean capturing;
    private volatile AudioRecord recorder;
    private Thread captureThread;
    private float level;
    private final Runnable legacyRefresh=() -> refreshLegacyEditor();

    private int dp(float n) { return Math.round(n*getResources().getDisplayMetrics().density); }
    private void message(String text) {
        Toast.makeText(this,text,Toast.LENGTH_SHORT).show();
        Log.i(TAG,text);
    }
    @Override protected void onServiceConnected() {
        super.onServiceConnected();
        AccessibilityServiceInfo info=getServiceInfo();
        if (Build.VERSION.SDK_INT>=33) info.flags|=AccessibilityServiceInfo.FLAG_INPUT_METHOD_EDITOR;
        info.flags|=AccessibilityServiceInfo.FLAG_RETRIEVE_INTERACTIVE_WINDOWS;
        setServiceInfo(info);
        wm=(WindowManager)getSystemService(WINDOW_SERVICE);
        prefs=getSharedPreferences("st",MODE_PRIVATE);
        positionX=prefs.getFloat("orb_x",-1); positionY=prefs.getFloat("orb_y",-1);
        if(engine==null) {
            engine=new STEngine(this,this);
            try {
                WindowManager.LayoutParams p=params(1,1,0,0);
                p.flags|=WindowManager.LayoutParams.FLAG_NOT_TOUCHABLE;
                wm.addView(engine.view,p); webAttached=true;
            } catch(Exception e) { Log.e(TAG,"WebView overlay",e); }
        }
        updateOverlay();
        activeService=new WeakReference<>(this);
    }
    private WindowManager.LayoutParams params(int w,int h,int x,int y) {
        WindowManager.LayoutParams p=new WindowManager.LayoutParams(w,h,
            WindowManager.LayoutParams.TYPE_ACCESSIBILITY_OVERLAY,
            WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE |
            WindowManager.LayoutParams.FLAG_NOT_TOUCH_MODAL |
            WindowManager.LayoutParams.FLAG_LAYOUT_IN_SCREEN, PixelFormat.TRANSLUCENT);
        p.gravity=Gravity.TOP|Gravity.END; p.x=x; p.y=y; return p;
    }
    private int screenWidth() {
        Point p=new Point(); wm.getDefaultDisplay().getRealSize(p); return p.x;
    }
    private int screenHeight() {
        Point p=new Point(); wm.getDefaultDisplay().getRealSize(p); return p.y;
    }
    private int barHeight(String name) {
        int id=getResources().getIdentifier(name,"dimen","android");
        return id==0?dp(24):getResources().getDimensionPixelSize(id);
    }
    private int minY() { return barHeight("status_bar_height")+dp(4); }
    private int minOrbY() { return minY()+dp(53); }
    private int maxX() { return Math.max(0,screenWidth()-dp(56)); }
    private int maxY() { return Math.max(minOrbY(),screenHeight()-barHeight("navigation_bar_height")-dp(60)); }
    private int clamp(int n,int lo,int hi) { return Math.max(lo,Math.min(hi,n)); }
    private int orbX() {
        return positionX<0?Math.max(0,maxX()-dp(8)):clamp(Math.round(positionX*maxX()),0,maxX());
    }
    private int orbY() {
        return positionY<0?clamp(Math.round(getResources().getDisplayMetrics().heightPixels*.52f)-dp(56),minOrbY(),maxY()):
            clamp(minOrbY()+Math.round(positionY*(maxY()-minOrbY())),minOrbY(),maxY());
    }
    private WindowManager.LayoutParams at(int w,int h,int x,int y) {
        WindowManager.LayoutParams p=params(w,h,x,y);
        p.gravity=Gravity.TOP|Gravity.LEFT; return p;
    }
    private WindowManager.LayoutParams lockParams() {
        int x=clamp(orbX()+dp(28)-dp(23),0,Math.max(0,screenWidth()-dp(46)));
        int y=orbY()+dp(28)-dp(lockDistance)-dp(23);
        y=clamp(y,minY(),Math.max(minY(),screenHeight()-barHeight("navigation_bar_height")-dp(46)));
        WindowManager.LayoutParams p=at(dp(46),dp(46),x,y);
        if(mode!=LOCKED || lockAnimating) p.flags|=WindowManager.LayoutParams.FLAG_NOT_TOUCHABLE;
        return p;
    }
    private WindowManager.LayoutParams guideParams() {
        int x=clamp(orbX()+dp(28)-dp(13),0,Math.max(0,screenWidth()-dp(26)));
        int y=Math.max(minY(),orbY()-dp(32));
        WindowManager.LayoutParams p=at(dp(26),dp(30),x,y);
        p.flags|=WindowManager.LayoutParams.FLAG_NOT_TOUCHABLE;
        return p;
    }
    private float availableLockDistance() {
        float d=getResources().getDisplayMetrics().density;
        return Math.max(30,(orbY()+dp(28)-minY()-dp(23))/d);
    }
    private float smooth(float t) {
        t=Math.max(0,Math.min(1,t)); return t*t*(3-2*t);
    }
    private void restLockPose() {
        lockDistance=Math.min(65,availableLockDistance()); lockSize=30; lockOpen=0;
    }
    private void resetLockMotion() {
        if(lockAnimator!=null) { lockAnimator.cancel(); lockAnimator=null; }
        lockAnimating=false; lockHint=false; lockProgress=-1; restLockPose();
    }
    private void syncLockVisuals() {
        if(wm==null) return;
        boolean showGuide=orbAttached && !editing && lockHint && mode==IDLE;
        boolean showLock=orbAttached && !editing && (mode!=IDLE || (lockHint && lockProgress>.04f));
        if(showGuide && lockGuide==null) {
            LockGuideView g=new LockGuideView(this);
            try { wm.addView(g,guideParams()); lockGuide=g; }
            catch(Exception e) { Log.w(TAG,"Guide overlay",e); }
        } else if(!showGuide && lockGuide!=null) {
            try { wm.removeView(lockGuide); } catch(Exception ignored) {}
            lockGuide=null;
        }
        if(lockGuide!=null) {
            lockGuide.setAlpha(Math.max(.15f,1-Math.max(0,lockProgress)*1.25f));
            try { wm.updateViewLayout(lockGuide,guideParams()); } catch(Exception ignored) {}
        }
        if(showLock && !lockAttached) {
            lock=new LockView(this);
            lock.setOnClickListener(v -> { if(mode==LOCKED && !lockAnimating) requestStop(); });
            try { wm.addView(lock,lockParams()); lockAttached=true; }
            catch(Exception e) { Log.w(TAG,"Lock overlay",e); }
        } else if(!showLock && lockAttached) {
            try { wm.removeView(lock); } catch(Exception ignored) {}
            lockAttached=false; lock=null;
        }
        if(lockAttached && lock!=null) {
            lock.pose(lockSize,lockOpen);
            try { wm.updateViewLayout(lock,lockParams()); } catch(Exception ignored) {}
        }
    }
    private WindowManager.LayoutParams previewParams() {
        int x=orbX(), right=screenWidth()-x-dp(62), left=x-dp(8);
        boolean onLeft=left>=right;
        int w=Math.max(dp(110),Math.min(dp(254),onLeft?left:right));
        w=Math.min(w,screenWidth()-dp(8));
        int px=onLeft?x-dp(8)-w:x+dp(64);
        int height=dp(113);
        if(preview!=null) {
            preview.measure(View.MeasureSpec.makeMeasureSpec(w,View.MeasureSpec.EXACTLY),
                View.MeasureSpec.makeMeasureSpec(0,View.MeasureSpec.UNSPECIFIED));
            height=preview.getMeasuredHeight();
        }
        int py=clamp(orbY()+dp(56)-height,minY(),
            Math.max(minY(),screenHeight()-barHeight("navigation_bar_height")-height-dp(4)));
        WindowManager.LayoutParams p=at(w,WindowManager.LayoutParams.WRAP_CONTENT,
            clamp(px,0,Math.max(0,screenWidth()-w)),py);
        return p;
    }
    private void updatePositions() {
        if(wm==null) return;
        try {
            if(orbAttached) wm.updateViewLayout(orb,at(dp(56),dp(56),orbX(),orbY()));
            syncLockVisuals();
            if(handle!=null) wm.updateViewLayout(handle,handleParams());
            if(previewAttached) wm.updateViewLayout(preview,previewParams());
        } catch(Exception e) { Log.w(TAG,"Overlay position",e); }
    }
    @Override public void moveStart(float x,float y) {
        if(mode!=IDLE) return;
        closeMenu();
        dragging=true; touchX=x; touchY=y; dragX=orbX(); dragY=orbY();
        beforeX=positionX; beforeY=positionY; edgeReady=false;
    }
    @Override public void moveTo(float x,float y) {
        if(!dragging) return;
        int nx=clamp(dragX+Math.round(x-touchX),0,maxX());
        int ny=clamp(dragY+Math.round(y-touchY),minOrbY(),maxY());
        positionX=maxX()==0?0:(float)nx/maxX();
        positionY=maxY()==minOrbY()?0:(float)(ny-minOrbY())/(maxY()-minOrbY());
        updatePositions();
        int center=orbX()+dp(28), distance=Math.min(center,screenWidth()-center);
        boolean right=center>screenWidth()/2;
        float toward=right?x-touchX:touchX-x;
        float rawDistance=right?screenWidth()-x:x;
        edgeReady=distance<=dp(44) && (toward>dp(16) || (rawDistance<=dp(16) && toward>dp(4)));
        if(distance<=dp(68)) showEdge(right,distance);
        else removeEdge();
    }
    @Override public void moveEnd(boolean cancelled) {
        if(!dragging) return;
        dragging=false; removeEdge();
        if(cancelled || edgeReady) {
            boolean right=orbX()+dp(28)>screenWidth()/2;
            float handleY=positionY;
            positionX=beforeX; positionY=beforeY;
            if(!cancelled && edgeReady) {
                editing=false;
                prefs.edit().putBoolean("orb_hidden",true).putBoolean("handle_right",right)
                    .putFloat("handle_y",handleY).apply();
                updateOverlay();
            } else updatePositions();
        } else savePosition();
        edgeReady=false;
    }
    private void showEdge(boolean right,int distance) {
        int w=dp(56),h=dp(120), x=right?screenWidth()-w:0;
        int y=clamp(orbY()+dp(28)-h/2,minY(),
            Math.max(minY(),screenHeight()-barHeight("navigation_bar_height")-h));
        WindowManager.LayoutParams p=at(w,h,x,y);
        p.flags|=WindowManager.LayoutParams.FLAG_NOT_TOUCHABLE;
        if(!edgeAttached) {
            edge=new GlassViews.Edge(this);
            try { wm.addView(edge,p); edgeAttached=true; }
            catch(Exception e) { Log.w(TAG,"Edge overlay",e); edge=null; return; }
        } else try { wm.updateViewLayout(edge,p); } catch(Exception ignored) {}
        float amount=dp(8)+dp(30)*Math.max(0,Math.min(1,(dp(68)-distance)/(float)dp(40)));
        edge.update(right,amount,orbX()+dp(28)-x,orbY()+dp(28)-y);
    }
    private void removeEdge() {
        if(edgeAttached) try { wm.removeView(edge); } catch(Exception ignored) {}
        edgeAttached=false; edge=null;
    }
    private void savePosition() {
        if(prefs!=null) prefs.edit().putFloat("orb_x",positionX).putFloat("orb_y",positionY).apply();
    }
    private WindowManager.LayoutParams handleParams() {
        boolean right=prefs.getBoolean("handle_right",true);
        float fraction=prefs.getFloat("handle_y",.5f);
        int center=minOrbY()+dp(28)+Math.round(fraction*(maxY()-minOrbY()));
        int y=clamp(center-dp(26),minY(),Math.max(minY(),screenHeight()-barHeight("navigation_bar_height")-dp(52)));
        return at(dp(30),dp(52),right?screenWidth()-dp(30):0,y);
    }
    private void restoreHandle() {
        boolean right=prefs.getBoolean("handle_right",true);
        int x=right?Math.max(0,maxX()-dp(8)):Math.min(maxX(),dp(8));
        positionX=maxX()==0?0:(float)x/maxX();
        positionY=prefs.getFloat("handle_y",.5f);
        prefs.edit().putBoolean("orb_hidden",false).apply();
        savePosition(); updateOverlay();
    }
    private void updatePositionPanel() {
        if(!editing && positionPanel!=null) {
            try { wm.removeView(positionPanel); } catch(Exception ignored) {}
            positionPanel=null;
        } else if(editing && positionPanel==null) {
            LinearLayout panel=new LinearLayout(this);
            panel.setGravity(Gravity.CENTER_VERTICAL);
            panel.setPadding(dp(8),dp(2),dp(8),dp(2));
            GradientDrawable bg=new GradientDrawable(); bg.setColor(0xffe5efff); bg.setCornerRadius(dp(18));
            panel.setBackground(bg);
            TextView hint=new TextView(this); hint.setText("Tugmani sudrang"); hint.setTextColor(0xff17345b);
            panel.addView(hint);
            Button reset=new Button(this); reset.setText("Asl joyi"); reset.setAllCaps(false);
            reset.setOnClickListener(v -> { positionX=positionY=-1; savePosition(); updatePositions(); });
            panel.addView(reset);
            Button done=new Button(this); done.setText("Tayyor"); done.setAllCaps(false);
            done.setOnClickListener(v -> { moveEnd(true); editing=false; updateOverlay(); });
            panel.addView(done);
            WindowManager.LayoutParams p=params(WindowManager.LayoutParams.WRAP_CONTENT,WindowManager.LayoutParams.WRAP_CONTENT,0,minY());
            p.gravity=Gravity.TOP|Gravity.CENTER_HORIZONTAL;
            try { wm.addView(panel,p); positionPanel=panel; }
            catch(Exception e) { Log.w(TAG,"Position panel",e); }
        }
    }
    @Override public void onConfigurationChanged(Configuration config) {
        super.onConfigurationChanged(config); main.post(this::updatePositions);
    }
    private String languageLabel() {
        String lang=prefs==null?"uz":prefs.getString("language","uz");
        return LanguagePacks.name(lang);
    }
    private void closeMenu() {
        if(menuPanel!=null) {
            try { wm.removeView(menuPanel); } catch(Exception ignored) {}
            menuPanel=null;
        }
    }
    private void openMenu(boolean languages) {
        if(menuPanel!=null) { closeMenu(); return; }
        if(wm==null || preview==null || !previewAttached) return;
        LinearLayout menu=new LinearLayout(this); menu.setOrientation(LinearLayout.VERTICAL);
        menu.setPadding(dp(7),dp(7),dp(7),dp(7));
        menu.setBackground(GlassViews.surface(this,0xfff8fcff,0xffe1efff,17,0xffffffff));
        menu.setElevation(dp(6));
        TextView title=GlassViews.label(this,languages?"Ovoz tili":"O‘zbekcha yozuv",12,0xff53799e);
        title.setPadding(dp(10),dp(5),dp(8),dp(4)); menu.addView(title);
        String[] values=languages?LanguagePacks.choices(this):
            new String[]{"latin1995","latin1993","cyrillic"};
        String[] names=languages?LanguagePacks.names(values):new String[]{"Odatiy lotin","Yangi lotin","Kirill"};
        LinearLayout items=new LinearLayout(this); items.setOrientation(LinearLayout.VERTICAL);
        int visible=Math.min(5,values.length);
        if(values.length>visible) {
            android.widget.ScrollView scroll=new android.widget.ScrollView(this);
            scroll.addView(items); menu.addView(scroll,new LinearLayout.LayoutParams(-1,dp(38*visible)));
        } else menu.addView(items);
        String key=languages?"language":"script";
        String current=prefs.getString(key,languages?"uz":"latin1995");
        for(int i=0;i<names.length;i++) {
            final String value=values[i]; boolean selected=value.equals(current);
            TextView row=GlassViews.label(this,(selected?"✓   ":"     ")+names[i],14,selected?0xff125ec2:0xff234c75);
            row.setGravity(Gravity.CENTER_VERTICAL); row.setPadding(dp(10),0,dp(10),0);
            if(selected) row.setBackground(GlassViews.surface(this,0xffdeedff,0xffd4e6ff,10,0));
            row.setOnClickListener(v->{
                boolean changed=!value.equals(current);
                prefs.edit().putString(key,value).apply(); closeMenu();
                if(preview!=null) preview.update(partial,languageLabel(),level);
                if(changed) message("Keyingi diktovkada qo‘llanadi");
            });
            items.addView(row,new LinearLayout.LayoutParams(-1,dp(38)));
        }
        WindowManager.LayoutParams anchor=previewParams();
        int w=Math.min(dp(220),screenWidth()-dp(12));
        int h=dp(28+14+38*visible);
        int y=anchor.y-h-dp(4);
        if(y<minY()) {
            int previewHeight=preview.getMeasuredHeight();
            y=anchor.y+previewHeight+dp(4);
        }
        y=clamp(y,minY(),Math.max(minY(),screenHeight()-barHeight("navigation_bar_height")-h));
        WindowManager.LayoutParams p=at(w,WindowManager.LayoutParams.WRAP_CONTENT,
            clamp(anchor.x,0,screenWidth()-w),y);
        try { wm.addView(menu,p); menuPanel=menu; }
        catch(Exception e) { Log.w(TAG,"Settings menu",e); }
    }
    private void showPreview(String text) {
        if(wm==null) return;
        if(mode==IDLE || !editor || editing) {
            closeMenu();
            if(previewAttached) try { wm.removeView(preview); } catch(Exception ignored) {}
            previewAttached=false; preview=null; return;
        }
        if(!previewAttached) {
            preview=new GlassViews.Preview(this,()->openMenu(false),()->openMenu(true));
            preview.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);
            preview.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_AUTO);
            preview.update(text,languageLabel(),level);
            WindowManager.LayoutParams p=previewParams();
            try { wm.addView(preview,p); previewAttached=true; }
            catch(Exception e) { Log.w(TAG,"Preview overlay",e); preview=null; }
        } else {
            preview.update(text,languageLabel(),level);
            try { wm.updateViewLayout(preview,previewParams()); } catch(Exception ignored) {}
        }
    }
    private void updateOverlay() {
        if(wm==null) return;
        boolean hidden=prefs!=null && prefs.getBoolean("orb_hidden",false);
        boolean enabled=prefs==null || prefs.getBoolean("orb_enabled",true);
        boolean available=ready && editor && checkSelfPermission(Manifest.permission.RECORD_AUDIO)==PackageManager.PERMISSION_GRANTED;
        boolean show=editing || (enabled && !hidden && available);
        boolean showHandle=enabled && hidden && available && !editing;
        if(showHandle && handle==null) {
            GlassViews.Handle h=new GlassViews.Handle(this,prefs.getBoolean("handle_right",true));
            h.setOnClickListener(v->restoreHandle());
            try { wm.addView(h,handleParams()); handle=h; }
            catch(Exception e) { Log.w(TAG,"Handle overlay",e); }
        } else if(!showHandle && handle!=null) {
            try { wm.removeView(handle); } catch(Exception ignored) {}
            handle=null;
        }
        if(!show) resetLockMotion();
        if(show && !orbAttached) {
            orb=new OrbView(this,this);
            try { wm.addView(orb,at(dp(56),dp(56),orbX(),orbY())); orbAttached=true; }
            catch(Exception e) { Log.e(TAG,"Orb overlay",e); }
        } else if(!show && orbAttached) {
            try { wm.removeView(orb); } catch(Exception ignored) {}
            orbAttached=false; orb=null;
        }
        if(orb!=null) { orb.setEditing(editing); orb.update(mode!=IDLE,level); }
        if(mode!=LOCKED && lockAnimating) resetLockMotion();
        syncLockVisuals();
        updatePositionPanel();
        if(show && !editing && mode!=IDLE) showPreview(partial);
        else {
            closeMenu();
            if(previewAttached) try { wm.removeView(preview); } catch(Exception ignored) {}
            previewAttached=false; preview=null;
        }
    }
    private boolean textEditor(EditorInfo e) {
        if(e==null || e.packageName==null) return false;
        int type=e.inputType, cls=type&InputType.TYPE_MASK_CLASS, variation=type&InputType.TYPE_MASK_VARIATION;
        return cls==InputType.TYPE_CLASS_TEXT &&
            variation!=InputType.TYPE_TEXT_VARIATION_PASSWORD &&
            variation!=InputType.TYPE_TEXT_VARIATION_VISIBLE_PASSWORD &&
            variation!=InputType.TYPE_TEXT_VARIATION_WEB_PASSWORD;
    }
    private void editorChanged(boolean allowed,String key,boolean restarting) {
        if(mode!=IDLE && (!allowed || !key.equals(editorKey))) cancelSession();
        editor=allowed; editorKey=allowed?key:""; updateOverlay();
    }
    @Override public InputMethod onCreateInputMethod() {
        if(Build.VERSION.SDK_INT<33) return null;
        return new InputMethod(this) {
            @Override public void onStartInput(EditorInfo info,boolean restarting) {
                super.onStartInput(info,restarting);
                boolean ok=textEditor(info);
                String key=ok?info.packageName+":"+info.fieldId:"";
                editorChanged(ok,key,restarting);
            }
            @Override public void onFinishInput() {
                super.onFinishInput(); editorChanged(false,"",false);
            }
        };
    }
    @Override public void onAccessibilityEvent(AccessibilityEvent event) {
        if(Build.VERSION.SDK_INT<33 && event!=null) {
            main.removeCallbacks(legacyRefresh); main.postDelayed(legacyRefresh,80);
        }
    }
    private AccessibilityNodeInfo focusedNode() {
        AccessibilityNodeInfo root=getRootInActiveWindow();
        AccessibilityNodeInfo node=root==null?null:root.findFocus(AccessibilityNodeInfo.FOCUS_INPUT);
        if(node!=null && node.isEditable() && !node.isPassword()) return node;
        List<AccessibilityWindowInfo> windows=getWindows();
        if(windows!=null) for(AccessibilityWindowInfo w:windows) {
            if(w.getType()!=AccessibilityWindowInfo.TYPE_APPLICATION) continue;
            AccessibilityNodeInfo r=w.getRoot();
            AccessibilityNodeInfo n=r==null?null:r.findFocus(AccessibilityNodeInfo.FOCUS_INPUT);
            if(n!=null && n.isEditable() && !n.isPassword()) return n;
        }
        return null;
    }
    private void refreshLegacyEditor() {
        AccessibilityNodeInfo node=focusedNode();
        boolean ok=node!=null && node.isEditable() && !node.isPassword();
        boolean same=ok && legacyTarget!=null && legacyTarget.equals(node);
        if(mode!=IDLE && !same) cancelSession();
        legacyTarget=ok?node:null; editor=ok;
        editorKey=ok?String.valueOf(node.getWindowId()):"";
        updateOverlay();
    }
    @Override public void ready() { ready=true; updateOverlay(); }
    @Override public void lockPreview(float progress) {
        if(mode!=IDLE || editing) return;
        if(progress<0) {
            lockHint=false; lockProgress=-1; restLockPose();
        } else {
            lockHint=true; lockProgress=Math.max(0,Math.min(1,progress));
            float cap=availableLockDistance(), near=Math.min(39,cap), far=Math.min(110,cap);
            lockDistance=near+(far-near)*smooth(lockProgress);
            lockSize=26+16*(float)Math.sin(lockProgress*Math.PI/2); lockOpen=1;
        }
        syncLockVisuals();
    }
    @Override public void startLocked() {
        boolean animate=lockHint && lockProgress>=.95f;
        lockHint=false;
        down();
        if(mode==HELD) {
            slideLock();
            if(animate && mode==LOCKED) animateLock();
            else { restLockPose(); syncLockVisuals(); }
        } else { resetLockMotion(); updateOverlay(); }
    }
    private void animateLock() {
        final float fromDistance=lockDistance, fromSize=lockSize;
        final float target=Math.min(65,availableLockDistance());
        lockAnimating=true; syncLockVisuals();
        ValueAnimator a=ValueAnimator.ofFloat(0,1); lockAnimator=a;
        a.setDuration(520); a.setInterpolator(new LinearInterpolator());
        a.addUpdateListener(v -> {
            if(!lockAnimating || mode!=LOCKED) return;
            float t=(Float)v.getAnimatedValue(), close=smooth(t/.34f), travel=smooth((t-.25f)/.75f);
            float bounce=t>.7f?(float)Math.sin((t-.7f)/.3f*Math.PI)*2:0;
            lockDistance=fromDistance+(target-fromDistance)*travel-bounce;
            lockSize=fromSize+(30-fromSize)*travel; lockOpen=1-close;
            if(t>=1) { lockAnimating=false; lockAnimator=null; restLockPose(); }
            syncLockVisuals();
        });
        a.start();
    }
    @Override public void stopLocked() {
        if(mode==HELD || mode==LOCKED) requestStop();
    }
    private void down() {
        if(editing || mode!=IDLE || !ready || !editor) return;
        if(checkSelfPermission(Manifest.permission.RECORD_AUDIO)!=PackageManager.PERMISSION_GRANTED) {
            message("ST sozlamalarida mikrofonga ruxsat bering"); return;
        }
        generation++; mode=HELD; requested=stopSent=false;
        partial=""; hasInserted=false; level=0; updateOverlay();
        Intent i=new Intent(this,DictationService.class).setAction("record").putExtra("id",generation);
        try {
            if(Build.VERSION.SDK_INT>=26) startForegroundService(i); else startService(i);
        } catch(Exception e) { Log.e(TAG,"Foreground start",e); cancelSession(); message("Mikrofon xizmatini ishga tushirib bo‘lmadi"); }
    }
    private void slideLock() {
        if(mode==HELD) { mode=LOCKED; if(orb!=null) orb.performHapticFeedback(android.view.HapticFeedbackConstants.LONG_PRESS); updateOverlay(); }
    }
    private Notification notification() {
        NotificationManager nm=(NotificationManager)getSystemService(NOTIFICATION_SERVICE);
        if(Build.VERSION.SDK_INT>=26) nm.createNotificationChannel(new NotificationChannel(CHANNEL,"ST diktovka",NotificationManager.IMPORTANCE_LOW));
        Intent open=new Intent(this,SettingsActivity.class);
        PendingIntent pi=PendingIntent.getActivity(this,0,open,PendingIntent.FLAG_UPDATE_CURRENT|PendingIntent.FLAG_IMMUTABLE);
        Notification.Builder b=Build.VERSION.SDK_INT>=26?new Notification.Builder(this,CHANNEL):new Notification.Builder(this);
        return b.setSmallIcon(android.R.drawable.ic_btn_speak_now).setContentTitle("ST tinglayapti")
            .setContentText("Qulf tugmasi orqali diktovkani to‘xtating").setContentIntent(pi).setOngoing(true).build();
    }
    @Override public int onStartCommand(Intent intent,int flags,int startId) {
        if(intent==null || !"record".equals(intent.getAction())) return START_NOT_STICKY;
        int id=intent.getIntExtra("id",-1);
        try {
            Notification n=notification();
            if(Build.VERSION.SDK_INT>=30) startForeground(41,n,ServiceInfo.FOREGROUND_SERVICE_TYPE_MICROPHONE);
            else startForeground(41,n);
            foreground=true;
        } catch(Exception e) {
            Log.e(TAG,"Microphone foreground service",e);
            if(id==generation) { cancelSession(); message("Android mikrofon xizmatiga ruxsat bermadi"); }
            stopSelf(startId); return START_NOT_STICKY;
        }
        if(id!=generation || mode==IDLE || mode==FINISHING || !editor || engine==null) {
            if(id==generation) complete();
            else { stopForeground(STOP_FOREGROUND_REMOVE); foreground=false; stopSelf(startId); }
            return START_NOT_STICKY;
        }
        SharedPreferences prefs=getSharedPreferences("st",MODE_PRIVATE);
        requested=true;
        engine.start(id,prefs.getString("language","uz"),prefs.getString("script","latin1995"));
        return START_NOT_STICKY;
    }
    @Override public void started(int id) {
        if(id!=generation) return;
        if(mode==FINISHING) { sendStop(id); return; }
        if(mode!=HELD && mode!=LOCKED) return;
        int min=AudioRecord.getMinBufferSize(16000,AudioFormat.CHANNEL_IN_MONO,AudioFormat.ENCODING_PCM_16BIT);
        if(min<=0) { message("Mikrofon formati qo‘llanmaydi"); requestStop(); return; }
        try {
            AudioRecord r=new AudioRecord(MediaRecorder.AudioSource.VOICE_RECOGNITION,16000,
                AudioFormat.CHANNEL_IN_MONO,AudioFormat.ENCODING_PCM_16BIT,Math.max(min,12800));
            recorder=r;
            if(r.getState()!=AudioRecord.STATE_INITIALIZED) throw new IllegalStateException("Mikrofon ochilmadi");
            r.startRecording();
            if(r.getRecordingState()!=AudioRecord.RECORDSTATE_RECORDING) throw new IllegalStateException("Mikrofon ishga tushmadi");
            capturing=true;
            captureThread=new Thread(() -> capture(id,r),"ST microphone");
            captureThread.start();
        } catch(Exception e) {
            Log.e(TAG,"AudioRecord",e);
            if(recorder!=null) { recorder.release(); recorder=null; }
            message("Mikrofonni ochib bo‘lmadi"); requestStop();
        }
    }
    private void capture(int id,AudioRecord r) {
        // Short reads drive the meter. Keep the recognizer's existing 200 ms batches.
        byte[] buf=new byte[1280], batch=new byte[6400];
        int used=0;
        try {
            while(capturing && id==generation) {
                int n=r.read(buf,0,buf.length);
                if(n<0) { if(capturing) main.post(() -> { if(id==generation) { message("Mikrofon o‘qish xatosi"); requestStop(); } }); break; }
                if(n==0) continue;
                double sum=0;
                for(int i=0;i+1<(n&~1);i+=2) { short v=(short)((buf[i]&255)|(buf[i+1]<<8)); double f=v/32768.0; sum+=f*f; }
                double amplitude=Math.sqrt(sum/Math.max(1,n/2));
                double db=20*Math.log10(Math.max(1e-6,amplitude));
                float normalized=(float)Math.max(0,Math.min(1,(db+48)/28));
                final float rms=smooth(normalized);
                main.post(() -> {
                    if(id!=generation || mode==IDLE) return;
                    level=rms; if(orb!=null) orb.update(true,level);
                    if(preview!=null) preview.update(partial,languageLabel(),level);
                });
                int offset=0, count=n&~1;
                while(offset<count) {
                    int take=Math.min(count-offset,batch.length-used);
                    System.arraycopy(buf,offset,batch,used,take); offset+=take; used+=take;
                    if(used==batch.length) { postAudio(id,batch,used); used=0; }
                }
            }
        } catch(Exception e) { Log.e(TAG,"Capture",e); }
        finally {
            if(used>0) postAudio(id,batch,used);
            try { r.stop(); } catch(Exception ignored) {}
            r.release(); if(recorder==r) recorder=null;
            main.post(() -> {
                if(id!=generation) return;
                captureThread=null;
                if(mode!=IDLE) { mode=FINISHING; sendStop(id); updateOverlay(); }
            });
        }
    }
    private void postAudio(int id,byte[] bytes,int count) {
        final String data=Base64.encodeToString(bytes,0,count,Base64.NO_WRAP);
        main.post(() -> { if(id==generation && mode!=IDLE && engine!=null) engine.audio(id,data); });
    }
    private void requestStop() {
        if(mode==IDLE || mode==FINISHING) return;
        mode=FINISHING; capturing=false; updateOverlay();
        AudioRecord r=recorder;
        if(r!=null) { try { r.stop(); } catch(Exception ignored) {} }
        if(captureThread==null && requested) sendStop(generation);
        // If the foreground start is still pending, onStartCommand completes it.
    }
    private void sendStop(int id) {
        if(id!=generation || stopSent) return;
        stopSent=true;
        if(engine!=null && requested) engine.stop(id); else complete();
    }
    private void complete() {
        mode=IDLE; level=0; requested=stopSent=false; captureThread=null;
        resetLockMotion();
        partial=""; hasInserted=false; showPreview("");
        if(foreground) { stopForeground(STOP_FOREGROUND_REMOVE); foreground=false; }
        stopSelf(); updateOverlay();
    }
    private void cancelSession() {
        int old=generation++;
        capturing=false;
        AudioRecord r=recorder; if(r!=null) { try { r.stop(); } catch(Exception ignored) {} }
        if(engine!=null && requested) engine.cancel(old);
        complete();
    }
    @Override public void partial(int id,String text) {
        if(id!=generation || mode==IDLE) return;
        partial=text==null?"":text; showPreview(partial);
    }
    @Override public void commit(int id,String text) {
        if(id!=generation || mode==IDLE) return;
        if(text==null || text.trim().isEmpty()) return;
        text=text.trim();
        // Partial hypotheses may change. Only finalized segments enter the editor.
        // Never delete text that an app or keyboard may have changed meanwhile.
        String addition=(hasInserted && !",.!?;:".contains(text.substring(0,1))?" ":"")+text;
        boolean ok=Build.VERSION.SDK_INT>=33?writeModern(addition):writeLegacy(addition);
        if(!ok) {
            message("Bu maydonga matn kiritib bo‘lmadi. Maydonni qayta tanlang.");
            cancelSession(); return;
        }
        hasInserted=true;
        partial=partial.startsWith(text)?partial.substring(text.length()).trim():"";
        showPreview(partial);
    }
    @android.annotation.TargetApi(33)
    private boolean writeModern(String add) {
        try {
            InputMethod im=getInputMethod();
            InputMethod.AccessibilityInputConnection ic=im==null?null:im.getCurrentInputConnection();
            EditorInfo info=im==null?null:im.getCurrentInputEditorInfo();
            if(ic==null || !textEditor(info) || !(info.packageName+":"+info.fieldId).equals(editorKey)) return false;
            ic.commitText(add,1,null);
            return true;
        } catch(Exception e) { Log.w(TAG,"Input connection",e); return false; }
    }
    private boolean writeLegacy(String add) {
        try {
            AccessibilityNodeInfo node=focusedNode();
            if(node==null || legacyTarget==null || !legacyTarget.equals(node) || node.isPassword()) return false;
            CharSequence cs=node.getText();
            String value=cs==null || node.isShowingHintText()?"":cs.toString();
            int a=node.getTextSelectionStart(), b=node.getTextSelectionEnd();
            if(value.isEmpty() && a<0 && b<0) a=b=0;
            if(a<0 || b<a || b>value.length()) return false;
            int start=a;
            String next=value.substring(0,start)+add+value.substring(b);
            Bundle args=new Bundle(); args.putCharSequence(AccessibilityNodeInfo.ACTION_ARGUMENT_SET_TEXT_CHARSEQUENCE,next);
            if(!node.performAction(AccessibilityNodeInfo.ACTION_SET_TEXT,args)) return false;
            node.refresh(); Bundle sel=new Bundle();
            sel.putInt(AccessibilityNodeInfo.ACTION_ARGUMENT_SELECTION_START_INT,start+add.length());
            sel.putInt(AccessibilityNodeInfo.ACTION_ARGUMENT_SELECTION_END_INT,start+add.length());
            node.performAction(AccessibilityNodeInfo.ACTION_SET_SELECTION,sel);
            return true;
        } catch(Exception e) { Log.w(TAG,"Legacy input",e); return false; }
    }
    @Override public void language(int id,String language,boolean fallback) {
        if(id==generation && fallback) message("Til noaniq. Oxirgi til ishlatilmoqda.");
    }
    @Override public void done(int id) { if(id==generation) complete(); }
    @Override public void error(int id,String error) {
        Log.e(TAG,"Engine: "+error);
        if(id==0) { ready=false; updateOverlay(); message("ST modeli yuklanmadi"); }
        else if(id==generation) { cancelSession(); message("Diktovka xatosi"); }
    }
    @Override public void onInterrupt() { if(mode!=IDLE) cancelSession(); }
    @Override public void onDestroy() {
        if(activeService.get()==this) activeService.clear();
        if(mode!=IDLE) cancelSession();
        resetLockMotion();
        main.removeCallbacksAndMessages(null);
        if(wm!=null) {
            closeMenu(); removeEdge();
            if(positionPanel!=null) try { wm.removeView(positionPanel); } catch(Exception ignored) {}
            if(handle!=null) try { wm.removeView(handle); } catch(Exception ignored) {}
            if(lockGuide!=null) try { wm.removeView(lockGuide); } catch(Exception ignored) {}
            if(previewAttached) try { wm.removeView(preview); } catch(Exception ignored) {}
            if(orbAttached) try { wm.removeView(orb); } catch(Exception ignored) {}
            if(lockAttached) try { wm.removeView(lock); } catch(Exception ignored) {}
            if(webAttached && engine!=null) try { wm.removeView(engine.view); } catch(Exception ignored) {}
        }
        if(engine!=null) { engine.destroy(); engine=null; }
        super.onDestroy();
    }
}
