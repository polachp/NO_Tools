// Checks the place of the descriptions beside the F1 window, without Unity and the game. Exit code 1 = failed.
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

Check(F1TooltipLayout.Y(500, 100, 1080) is > 480 and < 500, "starts at the height of the mouse");
for (int mouse = 0; mouse <= 1080; mouse++)
    Check(F1TooltipLayout.Y(mouse, 300, 1080) is >= 0 and <= 780, $"mouse at {mouse}: whole on the screen");
Check(F1TooltipLayout.Y(500, 2000, 1080) == 0, "higher than the screen: from its top");

Console.WriteLine(failed == 0 ? "OK" : failed + " failed");
return failed == 0 ? 0 : 1;
