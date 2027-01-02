// Checks when the descriptions appear and hide and their place beside the F1 window, without Unity and the game. Exit code 1 = failed.
using System;
using NO_Tactitools.Controls;

int failed = 0;
void Check(bool ok, string what) {
    if (ok) return;
    failed++;
    Console.WriteLine("FAILED " + what);
}

// The window is 650 px wide and opens in the middle of the screen.
Check(F1TooltipLayout.X(635, 1285, 1920) == 1295, "1920 px: to the right of the window");
Check(F1TooltipLayout.X(1200, 1850, 1920) == 870, "window dragged right: to the left of it");
Check(F1TooltipLayout.X(-300, 350, 1920) == 360, "window dragged over the left edge: to the right of it");
Check(F1TooltipLayout.X(187, 837, 1024) == null, "1024 px: no room");

foreach (int screen in new[] { 1024, 1280, 1366, 1920, 2560, 3840 })
    for (int left = -600; left < screen; left++)
        if (F1TooltipLayout.X(left, left + 650, screen) is { } x) {
            Check(x >= 0 && x + F1TooltipLayout.Width <= screen, $"{screen} px, window at {left}: whole on the screen");
            Check(x >= left + 650 || x + F1TooltipLayout.Width <= left, $"{screen} px, window at {left}: does not cover the window");
        }
        else Check(left + 650 + 330 > screen && left < 330, $"{screen} px, window at {left}: there was room");

Check(F1TooltipLayout.Y(500, 100, 1080) is > 480 and < 500, "starts at the height of the name");
for (int row = 0; row <= 1080; row++) {
    Check(F1TooltipLayout.Y(row, 300, 1080) is >= 0 and <= 780, $"name at {row}: whole on the screen");
    float top = F1TooltipLayout.YInside(row, 100, 980);
    Check(top >= row + 20 || top + 100 <= row || row < 100, $"name at {row}: in the window it does not cover the name");
    Check(top >= 0 && (top + 100 <= 980 || row > 980), $"name at {row}: whole in the window");
}
Check(F1TooltipLayout.Y(500, 2000, 1080) == 0, "higher than the screen: from its top");

// When it appears and hides.
F1TooltipLogic logic = new();
object a = new(), b = new();
int frame = 0;
// Draws one frame with both names, a at the given row.
void Draw(float rowA = 100) {
    frame++;
    logic.Drawn(a, rowA, frame);
    logic.Drawn(b, rowA + 25, frame);
    logic.WindowDrawn(frame);
}
void ClickA() {
    logic.Hide();
    logic.Click(a, "text", 100, "");
    Check(logic.Text == "text" && logic.Row == 100, "a click on a name shows its description");
}
Draw();
Check(logic.Text == null, "nothing without a click");
ClickA();
for (int i = 0; i < 100; i++) Draw();
Check(logic.Text == "text", "stays until the next click");
logic.Click(b, "text", 125, "");
Draw();
Check(logic.Text == "text" && logic.Row == 125, "another name with the same description shows that one");
logic.Click(b, "text", 125, "");
Check(logic.Text == null, "a second click on the name hides it");
logic.Click(b, "text", 125, "");
Check(logic.Text == "text", "a third one shows it again");
logic.Click(a, null, 100, "");
Check(logic.Text == null, "a name without a description hides the old one");
ClickA();
logic.Searched("");
Check(logic.Text == "text", "the same search text leaves it");
logic.Searched("x");
Check(logic.Text == null, "another search text hides it");
ClickA();
Draw(80);
Check(logic.Text == null, "scrolling hides it");
ClickA();
frame++;
logic.Drawn(b, 125, frame);
logic.WindowDrawn(frame);
Check(logic.Text == null, "hides when its name is no longer in the list");

Console.WriteLine(failed == 0 ? "OK" : failed + " failed");
return failed == 0 ? 0 : 1;
