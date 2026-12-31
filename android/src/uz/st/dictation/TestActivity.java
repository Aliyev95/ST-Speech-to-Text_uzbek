package uz.st.dictation;

import android.app.Activity;
import android.os.Bundle;
import android.view.inputmethod.InputMethodManager;
import android.widget.*;

public class TestActivity extends Activity {
    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        LinearLayout box = new LinearLayout(this); box.setOrientation(LinearLayout.VERTICAL);
        int p = Math.round(22 * getResources().getDisplayMetrics().density); box.setPadding(p,p,p,p);
        TextView title = new TextView(this); title.setText("ST sinov maydoni"); title.setTextSize(24); box.addView(title);
        TextView help = new TextView(this); help.setText("Maydonni bosing. Ko‘k tugmadan barmoqni yuqoriga surib diktovkani boshlang."); box.addView(help);
        EditText text = new EditText(this); text.setHint("Bu yerga yozing…"); text.setMinLines(5);
        text.setGravity(android.view.Gravity.TOP); text.setInputType(android.text.InputType.TYPE_CLASS_TEXT | android.text.InputType.TYPE_TEXT_FLAG_MULTI_LINE);
        box.addView(text); setContentView(box);
        text.requestFocus();
        text.post(() -> ((InputMethodManager)getSystemService(INPUT_METHOD_SERVICE)).showSoftInput(text, InputMethodManager.SHOW_IMPLICIT));
    }
}
