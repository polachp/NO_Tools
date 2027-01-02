// Checks when the tooltips of the F1 window appear, without Unity and the game. Exit code 1 = failed.
using System;
using NO_Tactitools.Controls;

int failed = 0;
void Check(bool ok, string what) {
    if (ok) return;
    failed++;
    Console.WriteLine("FAILED " + what);
}

F1TooltipLogic logic = new();
int frame = 1000;
// Draws frames of 1/64 s with the same text, returns the time until the tooltip appeared or -1.
float Rest(string text, float seconds, float delay = 0.7f) {
    float shown = -1f;
    for (int i = 0; i <= seconds * 64; i++, frame++) {
        bool show = logic.Show(text, delay, frame / 64f, frame);
        if (show && shown < 0f) shown = i / 64f;
        Check(show || shown < 0f, text + ": stays while the mouse rests");
    }
    return shown;
}
bool After(float shown, float delay) => shown >= delay && shown < delay + 0.02f;

Check(After(Rest("A", 2f), 0.7f), "appears after the delay");
Check(Rest("B", 0.5f) < 0f, "the next name waits again");
Check(Rest("C", 0.5f) < 0f, "passing over names shows nothing");
Rest("", 0f);
Check(After(Rest("C", 2f), 0.7f), "back on the same name waits again");
frame += 64;
Check(After(Rest("C", 2f), 0.7f), "after reopening the window the same name waits again");
Check(Rest("D", 1f, 0f) == 0f, "delay 0 shows at once");
frame += 64;
Check(Rest("D", 1f, 0f) == 0f, "delay 0 shows at once after reopening");

Console.WriteLine(failed == 0 ? "OK" : failed + " failed");
return failed == 0 ? 0 : 1;
