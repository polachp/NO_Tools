using NO_Tactitools.Core;
using UnityEngine;

namespace NO_Tactitools.UI.MFD;

// TacScreen.Update of the game returns at once until 0.05 s have passed, but a postfix on it runs in every frame.
// What we add to the display updates together with it, and at once after something the player did.
internal class DisplayRate {
    private (WeaponStation station, int ammo, int countermeasure, int flares)? _last;

    // lastUpdate: of the TacScreen.
    public static bool Updated(float lastUpdate) => lastUpdate == Time.timeSinceLevelLoad;

    public void Reset() => _last = null;

    public bool IsDue(float lastUpdate, bool withFlares = false) {
        Aircraft aircraft = GameBindings.Player.Aircraft.GetAircraft(silent: true);
        if (aircraft == null) return false;
        WeaponStation station = aircraft.weaponManager.currentWeaponStation;
        var now = (station, station?.Ammo ?? 0, (int)(aircraft.countermeasureManager.activeIndex ?? 255),
            withFlares ? GameBindings.Player.Aircraft.Countermeasures.GetIRFlareAmmo() : 0);
        if (_last is { } last && now.Equals(last) && !Updated(lastUpdate)) return false;
        _last = now;
        return true;
    }
}
