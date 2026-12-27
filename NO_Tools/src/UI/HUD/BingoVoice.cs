using NO_Tactitools.Core;
using NO_Tactitools.UI.MFD;
using UnityEngine;

namespace NO_Tactitools.UI.HUD;

// Says "Bingo, Bingo" when the fuel of the player's aircraft falls to the limit, also in aircraft without a display.
public static class BingoVoice {
    private static Aircraft _aircraft;
    private static int? _previous; // percent at the last reading of this aircraft

    public static void Update() {
        if (!GameManager.GetLocalAircraft(out Aircraft aircraft) || aircraft.disabled) return;
        if (aircraft != _aircraft) (_aircraft, _previous) = (aircraft, null);
        int percent = Mathf.RoundToInt(aircraft.GetFuelLevel() * 100f); // as Fuel HUD
        if (CockpitRwrLogic.BingoNow(_previous, percent, Plugin.bingoFuel.Value)) UIBindings.Sound.PlaySound("bingo");
        _previous = percent;
    }
}
