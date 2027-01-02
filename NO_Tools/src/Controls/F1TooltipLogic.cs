using System;

namespace NO_Tactitools.Controls;

// Which description is shown beside the F1 window. A click on a name shows it, a second one hides it.
// No Unity or game types here: tests/F1TooltipCheck compiles this file on its own.
public class F1TooltipLogic {
    object _setting;
    string _search;
    int _frame;

    public string Text { get; private set; } // null = none
    public float Row { get; private set; } // top of the clicked name, from the top of the window

    public bool IsShown(object setting) => Text != null && setting == _setting;

    public void Hide() => Text = null;

    public void Click(object setting, string text, float row, string search) {
        bool again = IsShown(setting);
        Hide();
        if (again || string.IsNullOrEmpty(text)) return;
        (_setting, Text, Row, _search) = (setting, text, row, search);
    }

    // The name was drawn. At another place than at the click: the list has moved.
    public void Drawn(object setting, float row, int frame) {
        if (!IsShown(setting)) return;
        _frame = frame;
        if (Math.Abs(row - Row) > 1f) Hide();
    }

    // The whole window was drawn. The clicked name was not among the others: it is closed, filtered out or far away.
    public void WindowDrawn(int frame) {
        if (_frame != frame) Hide();
    }

    public void Searched(string search) {
        if (search != _search) Hide();
    }
}
