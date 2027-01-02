namespace NO_Tactitools.Controls;

// When the tooltip of the F1 window may be shown. Asked once per drawn frame, times in seconds.
// No Unity or game types here: tests/F1TooltipCheck compiles this file on its own.
public class F1TooltipLogic {
    string _text;
    float _since;
    int _frame;

    public bool Show(string text, float delay, float time, int frame) {
        // A skipped frame: the window was closed or a dropdown was open.
        if (text != _text || frame > _frame + 1) _since = time;
        _text = text;
        _frame = frame;
        return time - _since >= delay;
    }
}
