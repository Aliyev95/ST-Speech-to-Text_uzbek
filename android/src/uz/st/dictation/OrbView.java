package uz.st.dictation;

import android.content.Context;
import android.graphics.*;
import android.view.MotionEvent;
import android.view.View;

final class OrbView extends View {
    interface Gestures {
        void startLocked(); void lockPreview(float progress); void stopLocked();
        void moveStart(float x,float y); void moveTo(float x,float y); void moveEnd(boolean cancelled);
    }
    private final Gestures gestures;
    private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path path = new Path();
    private float level, downX, downY;
    private boolean recording, pressed, editing;
    private int gesture;
    private long origin;
    OrbView(Context c, Gestures g) {
        super(c); gestures=g; setContentDescription("ST mikrofon. Qulflash uchun yuqoriga suring.");
        setLayerType(View.LAYER_TYPE_SOFTWARE, null);
    }
    void update(boolean active, float audio) {
        recording=active; level=audio;
        describe();
        invalidate();
    }
    void setEditing(boolean value) { editing=value; describe(); invalidate(); }
    private void describe() {
        setContentDescription(editing ? "ST tugmasini sudrab joylashtiring" :
            recording ? "ST tinglayapti. Tugatish uchun bosing." : "ST mikrofon. Qulflash uchun yuqoriga suring.");
    }
    @Override protected void onDraw(Canvas c) {
        float x=getWidth()/2f, y=getHeight()/2f, r=Math.min(x,y)*.83f;
        if(origin==0) origin=android.os.SystemClock.uptimeMillis();
        float t=(android.os.SystemClock.uptimeMillis()-origin)/1000f;
        paint.setShader(null); paint.setColor(0x553776ff);
        c.drawCircle(x,y+r*.08f,r*1.07f,paint);
        path.reset(); path.addCircle(x,y,r,Path.Direction.CW);
        c.save(); c.clipPath(path);
        paint.setColor(Color.WHITE);
        paint.setShader(new RadialGradient(x-r*.40f,y-r*.48f,r*1.75f,
            new int[]{0xff85e4ff,0xff229dff,0xff174ddd,0xff0c248a},
            new float[]{0f,.30f,.68f,1f},Shader.TileMode.CLAMP));
        c.drawCircle(x,y,r,paint); paint.setShader(null);
        for(int j=0;j<3;j++) {
            path.reset(); float base=y-r*.48f+j*r*.43f;
            path.moveTo(x-r,base);
            for(int i=1;i<=32;i++) {
                float u=i/32f, wave=(float)Math.sin(u*5.7+t*(.65+j*.13)+j*1.7);
                path.lineTo(x-r+2*r*u,base+wave*r*(.17f+.13f*level));
            }
            path.lineTo(x+r,y+r);path.lineTo(x-r,y+r);path.close();
            paint.setColor(new int[]{0x4437e9ff,0x447dbbff,0x55215cff}[j]); c.drawPath(path,paint);
        }
        c.restore();
        paint.setStyle(Paint.Style.STROKE); paint.setStrokeWidth(Math.max(1,r*.035f));
        paint.setColor(0xaa93ddff); c.drawCircle(x,y,r*.98f,paint); paint.setStyle(Paint.Style.FILL);
        {
            paint.setColor(0xffe1f5ff);
            if(editing) {
                paint.setStyle(Paint.Style.STROKE); paint.setStrokeWidth(r*.09f);
                c.drawLine(x-r*.42f,y,x+r*.42f,y,paint);
                c.drawLine(x,y-r*.42f,x,y+r*.42f,paint);
                paint.setStyle(Paint.Style.FILL);
                return;
            }
            c.drawRoundRect(x-r*.17f,y-r*.42f,x+r*.17f,y+r*.09f,r*.16f,r*.16f,paint);
            paint.setStyle(Paint.Style.STROKE);paint.setStrokeWidth(r*.08f);paint.setStrokeCap(Paint.Cap.ROUND);
            c.drawArc(x-r*.34f,y-r*.23f,x+r*.34f,y+r*.30f,0,180,false,paint);
            c.drawLine(x,y+r*.3f,x,y+r*.44f,paint);paint.setStyle(Paint.Style.FILL);
        }
        if(recording) postInvalidateOnAnimation();
    }
    @Override public boolean onTouchEvent(MotionEvent e) {
        switch(e.getActionMasked()) {
            case MotionEvent.ACTION_DOWN:
                pressed=true; gesture=0; downX=e.getRawX(); downY=e.getRawY();
                if(editing) { gesture=2; gestures.moveStart(downX,downY); }
                else if(recording) { gesture=3; }
                else gestures.lockPreview(0);
                return true;
            case MotionEvent.ACTION_MOVE:
                if(pressed) track(e.getRawX(),e.getRawY());
                return true;
            case MotionEvent.ACTION_UP:
                if(pressed) {
                    track(e.getRawX(),e.getRawY()); pressed=false;
                    if(gesture==2) {
                        gestures.moveEnd(false);
                    }
                    else if(gesture==0 || gesture==1) gestures.lockPreview(-1);
                    else if(gesture==3 && Math.hypot(e.getRawX()-downX,e.getRawY()-downY)<12*getResources().getDisplayMetrics().density) performClick();
                } return true;
            case MotionEvent.ACTION_CANCEL:
                if(pressed) {
                    pressed=false;
                    if(gesture==2) gestures.moveEnd(true);
                    else if(gesture==0 || gesture==1) gestures.lockPreview(-1);
                } return true;
            default: return true;
        }
    }
    private void track(float x,float y) {
        float d=getResources().getDisplayMetrics().density;
        float dx=x-downX,dy=y-downY,up=-dy;
        if(gesture==0 && Math.hypot(dx,dy)>8*d) {
            if(up>0 && Math.abs(dx)<Math.max(8*d,up*.65f)) {
                gesture=1;
            } else { gestures.lockPreview(-1); gesture=2; gestures.moveStart(downX,downY); }
        }
        if(gesture==1) {
            if(Math.abs(dx)>Math.max(12*d,up*.9f) || dy>8*d) {
                gestures.lockPreview(-1); gesture=2; gestures.moveStart(downX,downY);
            } else {
                float threshold=Math.min(90*d,Math.max(32*d,downY-32*d));
                gestures.lockPreview(Math.min(1,up/threshold));
                if(up>=threshold) { gesture=4; gestures.startLocked(); }
            }
        }
        if(gesture==2) gestures.moveTo(x,y);
    }
    @Override protected void onDetachedFromWindow() {
        pressed=false; super.onDetachedFromWindow();
    }
    @Override public boolean performClick() {
        super.performClick();
        if(recording) gestures.stopLocked(); else gestures.startLocked();
        return true;
    }
}

final class LockView extends View {
    private final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path shackle=new Path();
    private float size=30,open;
    LockView(Context c) {
        super(c); setContentDescription("Diktovkani tugatish");
        setLayerType(View.LAYER_TYPE_SOFTWARE,null);
    }
    void pose(float diameter,float openness) {
        size=diameter; open=openness; invalidate();
    }
    @Override protected void onDraw(Canvas c) {
        float density=getResources().getDisplayMetrics().density;
        float x=getWidth()/2f,y=getHeight()/2f,r=size*density/2;
        c.save(); p.setStyle(Paint.Style.FILL); p.setColor(Color.WHITE);
        p.setShadowLayer(3*density,0,2*density,0x55345e88);
        p.setShader(new LinearGradient(x-r,y-r,x+r,y+r,0xfff8fcff,0xffdceafb,Shader.TileMode.CLAMP));
        c.drawCircle(x,y,r,p); p.setShader(null); p.clearShadowLayer();
        c.translate(x-r*.52f,y-r*.52f); c.scale(r*1.04f/24,r*1.04f/24);
        p.setColor(0xff426c97); p.setStyle(Paint.Style.STROKE);
        p.setStrokeWidth(2); p.setStrokeCap(Paint.Cap.ROUND); p.setStrokeJoin(Paint.Join.ROUND);
        shackle.reset(); shackle.moveTo(8,11); shackle.lineTo(8,7);
        shackle.cubicTo(8,1.7f,16,1.7f,16,7); shackle.lineTo(16,11);
        c.save(); c.rotate(-27*open,8,11); c.drawPath(shackle,p); c.restore();
        p.setStyle(Paint.Style.FILL); c.drawRoundRect(5.5f,10,18.5f,20.5f,3,3,p);
        p.setColor(Color.WHITE); c.drawCircle(12,15,1.3f,p); c.restore();
    }
}

final class LockGuideView extends View {
    private final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path path=new Path();
    private final long origin=android.os.SystemClock.uptimeMillis();
    LockGuideView(Context c) { super(c); setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO); }
    @Override protected void onDraw(Canvas c) {
        float d=getResources().getDisplayMetrics().density;
        float t=((android.os.SystemClock.uptimeMillis()-origin)%1000)/1000f;
        c.save(); c.scale(d,d);
        p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(2.6f);
        p.setStrokeCap(Paint.Cap.ROUND); p.setStrokeJoin(Paint.Join.ROUND);
        for(int i=0;i<2;i++) {
            float phase=(float)((Math.sin((t-i*.15)*Math.PI*2)+1)/2);
            float y=15+i*11-3*phase;
            p.setColor(0xff2c70dc); p.setAlpha((int)(125+110*phase));
            path.reset(); path.moveTo(6,y); path.lineTo(13,y-7); path.lineTo(20,y);
            c.drawPath(path,p);
        }
        c.restore(); postInvalidateOnAnimation();
    }
}
