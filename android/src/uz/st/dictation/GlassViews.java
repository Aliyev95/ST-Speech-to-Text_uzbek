package uz.st.dictation;

import android.content.Context;
import android.graphics.*;
import android.graphics.drawable.GradientDrawable;
import android.view.Gravity;
import android.view.MotionEvent;
import android.view.View;
import android.widget.LinearLayout;
import android.widget.TextView;

final class GlassViews {
    static int dp(Context c,float n) { return Math.round(n*c.getResources().getDisplayMetrics().density); }
    static GradientDrawable surface(Context c,int top,int bottom,float radius,int border) {
        GradientDrawable d=new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{top,bottom});
        d.setCornerRadius(dp(c,radius)); if(border!=0) d.setStroke(dp(c,1),border); return d;
    }
    static TextView label(Context c,String value,float size,int color) {
        TextView t=new TextView(c); t.setText(value); t.setTextSize(size); t.setTextColor(color); return t;
    }
    static final class Glyph extends View {
        static final int GEAR=0,GLOBE=1,CHEVRON=2;
        private final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
        private final Path path=new Path();
        private final int kind;
        Glyph(Context c,int kind) { super(c); this.kind=kind; }
        @Override protected void onDraw(Canvas c) {
            float s=dp(getContext(),17)/24f;
            c.save(); c.translate((getWidth()-24*s)/2,(getHeight()-24*s)/2); c.scale(s,s);
            p.setColor(0xff245b9b); p.setStyle(Paint.Style.STROKE);
            p.setStrokeWidth(1.8f); p.setStrokeCap(Paint.Cap.ROUND); p.setStrokeJoin(Paint.Join.ROUND);
            if(kind==GEAR) {
                float[] xs=new float[32],ys=new float[32];
                for(int i=0;i<32;i++) {
                    int k=i%4; float r=(k==1||k==2)?9.5f:7.5f;
                    double a=(i/4+(new float[]{-.46f,-.22f,.22f,.46f})[k])*Math.PI/4-Math.PI/2;
                    xs[i]=12+r*(float)Math.cos(a); ys[i]=12+r*(float)Math.sin(a);
                }
                path.reset(); path.moveTo((xs[31]+xs[0])/2,(ys[31]+ys[0])/2);
                for(int i=0;i<32;i++) { int n=(i+1)%32; path.quadTo(xs[i],ys[i],(xs[i]+xs[n])/2,(ys[i]+ys[n])/2); }
                path.close(); c.drawPath(path,p); c.drawCircle(12,12,3.1f,p);
            } else if(kind==GLOBE) {
                c.drawCircle(12,12,9,p); c.drawOval(7.5f,3,16.5f,21,p); c.drawLine(3,12,21,12,p);
            } else { c.drawLine(6,9,12,15,p); c.drawLine(12,15,18,9,p); }
            c.restore();
        }
    }
    static final class Meter extends View {
        private final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
        private final float[] history=new float[7], bars=new float[13];
        private float target, envelope;
        private long lastFrame, lastSample;
        Meter(Context c) { super(c); setImportantForAccessibility(IMPORTANT_FOR_ACCESSIBILITY_NO); }
        void update(float n) { target=Math.max(0,Math.min(1,n)); invalidate(); }
        @Override protected void onDraw(Canvas c) {
            float d=getResources().getDisplayMetrics().density, mid=getHeight()/2f;
            long now=android.os.SystemClock.uptimeMillis();
            float dt=lastFrame==0?16:Math.min(50,now-lastFrame); lastFrame=now;
            float rate=1-(float)Math.exp(-dt/(target>envelope?45:160));
            envelope+=(target-envelope)*rate;
            if(envelope<.008f && target==0) envelope=0;
            if(lastSample==0 || now-lastSample>=40) {
                for(int i=history.length-1;i>0;i--) history[i]=history[i-1];
                history[0]=envelope; lastSample=now;
            }
            boolean moving=envelope>0 || target>0;
            for(int i=0;i<bars.length;i++) {
                int offset=Math.abs(i-6);
                float shape=1-offset*.085f;
                float modulation=.78f+.22f*(float)Math.sin(now*.012+i*1.8);
                float desired=history[offset]*shape*modulation;
                bars[i]+=(desired-bars[i])*(1-(float)Math.exp(-dt/65));
                if(bars[i]<.008f && desired==0) bars[i]=0;
                if(bars[i]>0) moving=true;
                float a=Math.min(1,bars[i]*2);
                p.setColor(Color.rgb((int)(167-105*a),(int)(197-63*a),(int)(224+14*a)));
                float x=(2+i*7.2f)*d, half=(1.5f+bars[i]*7)*d;
                c.drawRoundRect(x-1.5f*d,mid-half,x+1.5f*d,mid+half,1.5f*d,1.5f*d,p);
            }
            if(moving) postInvalidateOnAnimation();
        }
    }
    static final class Preview extends LinearLayout {
        private final TextView words,language;
        private final Meter meter;
        Preview(Context c,Runnable settings,Runnable languages) {
            super(c); setOrientation(VERTICAL);
            setClipToPadding(false); setPadding(dp(c,3),dp(c,2),dp(c,3),dp(c,5));
            LinearLayout bar=new LinearLayout(c); bar.setGravity(Gravity.CENTER_VERTICAL);
            addView(bar,new LayoutParams(-1,dp(c,36)));
            Glyph gear=new Glyph(c,Glyph.GEAR);
            gear.setContentDescription("ST sozlamalari"); gear.setBackground(surface(c,0xfff9fdff,0xffe0efff,18,0xffffffff));
            gear.setOnClickListener(v->settings.run()); bar.addView(gear,new LayoutParams(dp(c,34),dp(c,32)));
            LinearLayout lang=new LinearLayout(c); lang.setGravity(Gravity.CENTER_VERTICAL);
            lang.setPadding(dp(c,5),0,dp(c,5),0);
            lang.setBackground(surface(c,0xfff9fdff,0xffe0efff,18,0xffffffff));
            lang.setOnClickListener(v->languages.run()); lang.setContentDescription("Ovoz tilini tanlash");
            lang.addView(new Glyph(c,Glyph.GLOBE),new LayoutParams(dp(c,20),dp(c,22)));
            language=label(c,"O‘zbekcha",12,0xff245b9b); language.setSingleLine(true);
            lang.addView(language,new LayoutParams(-2,-2));
            lang.addView(new Glyph(c,Glyph.CHEVRON),new LayoutParams(dp(c,17),dp(c,22)));
            LayoutParams lp=new LayoutParams(-2,dp(c,32)); lp.leftMargin=dp(c,5); bar.addView(lang,lp);
            LinearLayout card=new LinearLayout(c); card.setOrientation(VERTICAL);
            card.setPadding(dp(c,12),dp(c,10),dp(c,12),dp(c,8));
            card.setBackground(surface(c,0xfff9fdff,0xffe0efff,21,0xffffffff));
            addView(card,new LayoutParams(-1,-2));
            words=label(c,"Tinglayapti…",15,0xff83a3c1); words.setMaxLines(2); words.setGravity(Gravity.START);
            card.addView(words,new LayoutParams(-1,-2));
            LinearLayout meterRow=new LinearLayout(c); meterRow.setGravity(Gravity.CENTER_VERTICAL);
            LayoutParams mp=new LayoutParams(-1,dp(c,18)); mp.topMargin=dp(c,5); card.addView(meterRow,mp);
            meter=new Meter(c); meterRow.addView(meter,new LayoutParams(dp(c,94),dp(c,18)));
        }
        void update(String text,String lang,float level) {
            String s=text==null?"":text.trim();
            if(s.length()>78) { int start=s.indexOf(' ',s.length()-78); if(start>=0) s=s.substring(start+1); }
            String shown=s.isEmpty()?"Tinglayapti…":s;
            if(!shown.contentEquals(words.getText())) words.setText(shown);
            int color=s.isEmpty()?0xff83a3c1:0xff173755;
            if(words.getCurrentTextColor()!=color) words.setTextColor(color);
            if(!lang.contentEquals(language.getText())) language.setText(lang);
            meter.update(level);
        }
    }
    static final class Edge extends View {
        private final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
        private final Path body=new Path(),clip=new Path();
        private float depth,target,orbX,orbY;
        private boolean right;
        Edge(Context c) { super(c); setImportantForAccessibility(IMPORTANT_FOR_ACCESSIBILITY_NO); }
        void update(boolean side,float amount,float cx,float cy) {
            right=side; target=amount; orbX=cx; orbY=cy; invalidate();
        }
        @Override protected void onDraw(Canvas c) {
            depth+=(target-depth)*.26f;
            if(Math.abs(target-depth)<.15f) depth=target; else postInvalidateOnAnimation();
            float w=getWidth(),h=getHeight(),d=depth;
            c.save(); clip.reset(); clip.addCircle(orbX,orbY,dp(getContext(),25),Path.Direction.CW);
            c.clipOutPath(clip);
            if(!right) { c.translate(w,0); c.scale(-1,1); }
            body.reset(); body.moveTo(w,0);
            body.cubicTo(w,h*.21f,w-d,h*.24f,w-d,h*.5f);
            body.cubicTo(w-d,h*.76f,w,h*.79f,w,h);
            body.close();
            p.setStyle(Paint.Style.FILL);
            p.setShader(new LinearGradient(w-d,0,w,h,0xcfff8d98,0xf0ce304b,Shader.TileMode.CLAMP));
            c.drawPath(body,p); p.setShader(null); c.restore();
        }
    }
    static final class Handle extends View {
        private final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
        private final Path arrow=new Path();
        private final boolean right;
        private float downX,downY;
        Handle(Context c,boolean right) {
            super(c); this.right=right;
            setContentDescription("ST mikrofon tugmasini qaytarish");
            if(android.os.Build.VERSION.SDK_INT>=29) post(()->{
                if(getWidth()>0 && getHeight()>0)
                    setSystemGestureExclusionRects(java.util.Collections.singletonList(new Rect(0,0,getWidth(),getHeight())));
            });
        }
        @Override protected void onDraw(Canvas c) {
            float d=getResources().getDisplayMetrics().density,w=getWidth(),h=getHeight();
            c.save();
            if(!right) { c.translate(w,0); c.scale(-1,1); }
            p.setStyle(Paint.Style.FILL);
            p.setShader(new LinearGradient(w-15*d,0,w,h,0xff62c8ff,0xff2465dc,Shader.TileMode.CLAMP));
            c.drawRoundRect(w-14*d,4*d,w+12*d,h-4*d,12*d,12*d,p); p.setShader(null);
            p.setColor(0xffeaf7ff); p.setStyle(Paint.Style.STROKE);
            p.setStrokeWidth(1.8f*d); p.setStrokeCap(Paint.Cap.ROUND); p.setStrokeJoin(Paint.Join.ROUND);
            arrow.reset(); arrow.moveTo(w-6*d,h/2-5*d); arrow.lineTo(w-10*d,h/2); arrow.lineTo(w-6*d,h/2+5*d);
            c.drawPath(arrow,p); c.restore();
        }
        @Override public boolean onTouchEvent(MotionEvent e) {
            float d=getResources().getDisplayMetrics().density;
            if(e.getActionMasked()==MotionEvent.ACTION_DOWN) { downX=e.getRawX(); downY=e.getRawY(); return true; }
            if(e.getActionMasked()==MotionEvent.ACTION_UP) {
                float dx=e.getRawX()-downX,dy=e.getRawY()-downY;
                if(Math.hypot(dx,dy)<10*d || (right?-dx:dx)>12*d) performClick();
                return true;
            }
            return true;
        }
        @Override public boolean performClick() { super.performClick(); return true; }
    }
}
