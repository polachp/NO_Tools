using System.Linq;
using NO_Tactitools.Core;
using UnityEngine;

namespace NO_Tactitools.UI.HUD;

// The player's pilot breathes under high G. When and how is decided by PilotBreathLogic.
public static class PilotBreath {
    static readonly TraverseCache<GLOC, bool> _conscious = new("conscious");
    static AudioSource _source;
    static AudioClip[][] _clips; // by BreathKind
    static PilotBreathLogic _logic; // null = silent
    static Aircraft _aircraft;
    static float _volume;

    public static void Update() {
        if (!Plugin.pilotBreathEnabled.Value || !InCockpit(out Aircraft aircraft)) {
            if (_logic != null && _source != null) _source.Stop();
            _logic = null;
            return;
        }
        if (_source == null && !Setup()) return;
        _source.volume = _volume * Plugin.pilotBreathVolume.Value / 100f;
        if (Time.deltaTime == 0f) return; // paused, the game pauses the sound too
        if (_logic == null || aircraft != _aircraft) {
            _source.Stop();
            _aircraft = aircraft;
            _logic = new(new System.Random(), _clips.Select(kind => kind.Select(clip => clip.length).ToArray()).ToArray());
        }
        float g = Vector3.Dot(aircraft.pilots[0].GetAccel() + Vector3.up, aircraft.transform.up); // as GIndicators
        if (_logic.Step(Time.deltaTime, g, Plugin.pilotBreathMinG.Value) is not { } breath) return;
        _volume = breath.Volume;
        _source.clip = _clips[(int)breath.Kind][breath.Clip];
        _source.pitch = breath.Pitch;
        _source.volume = _volume * Plugin.pilotBreathVolume.Value / 100f;
        _source.Play();
    }

    // The cockpit view of the player's own aircraft with a living, conscious pilot in it.
    static bool InCockpit(out Aircraft aircraft) {
        if (!GameManager.GetLocalAircraft(out aircraft) || aircraft.disabled || aircraft.HasEjected()) return false;
        if (!InCockpitView(aircraft)) return false;
        Pilot pilot = aircraft.pilots[0];
        return pilot.category == Pilot.Category.Living && !pilot.dead && !pilot.ejected
            && pilot.TryGetComponent(out GLOC gloc) && _conscious.GetValue(gloc);
    }

    internal static bool InCockpitView(Aircraft aircraft) =>
        CameraStateManager.cameraMode == CameraMode.cockpit && SceneSingleton<CameraStateManager>.i.followingUnit == aircraft;

    static bool Setup() {
        if (_clips == null) {
            _clips = new[] { "inhale-fast", "inhale-slow", "exhale-fast", "exhale-slow" } // in the order of BreathKind
                .Select(kind => UIBindings.Sound.loadedClips.Where(c => c.Key.StartsWith(kind)).Select(c => c.Value).ToArray()).ToArray();
            if (_clips.Any(kind => kind.Length == 0)) Plugin.Logger.LogWarning("Pilot Breathing is silent, clips are missing in assets/sounds/breath");
        }
        if (_clips.Any(kind => kind.Length == 0)) return false;
        _source = Plugin.Instance.gameObject.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.spatialBlend = 0f;
        _source.priority = 255; // with too many sounds at once this one gives way
        _source.outputAudioMixerGroup = SoundManager.i.InterfaceMixer; // as the bingo voice
        return true;
    }
}
