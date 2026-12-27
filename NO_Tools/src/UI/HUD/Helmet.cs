using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NO_Tactitools.Core;
using UnityEngine;

namespace NO_Tactitools.UI.HUD;

// The engines and the airflow of the player's own aircraft are quieter in the cockpit view, and optionally without high tones.
// The game writes the volume of such a sound again and again, and sometimes computes it from the last one. Its writes and
// reads go through SetVolume and GetVolume, so the game always works with its own value and the factor is applied once.
public static class Helmet {
    const float MuffledCutoff = 1500f; // Hz

    static readonly Dictionary<AudioSource, float> _volumes = []; // damped sounds of _aircraft, with the game's volume
    static readonly HashSet<AudioSource> _others = []; // the same sounds of other aircraft
    static readonly Dictionary<AudioSource, bool> _bypass = []; // the game's bypassEffects of the sounds touched by Muffle
    static readonly List<AudioLowPassFilter> _filters = [];
    static readonly List<AudioSource> _onObject = [];
    static Aircraft _aircraft; // the player's own
    static float _factor = 1f;

    // Called at the end of every frame, so a change of the view, the aircraft or the settings is heard at once.
    public static void Update() {
        GameManager.GetLocalAircraft(out Aircraft aircraft);
        bool cockpit = aircraft != null && PilotBreath.InCockpitView(aircraft);
        bool changed = aircraft != _aircraft;
        float factor = cockpit && !changed ? Plugin.helmetVolume.Value / 100f : 1f;
        if (factor != _factor) {
            _factor = factor;
            foreach (KeyValuePair<AudioSource, float> sound in _volumes)
                if (sound.Key != null) sound.Key.volume = sound.Value * _factor;
        }
        if (cockpit && !changed && Plugin.helmetMuffled.Value) Muffle();
        else Unmuffle();
        if (!changed) return;
        _volumes.Clear();
        _others.Clear();
        _aircraft = aircraft;
    }

    static void SetVolume(AudioSource source, float volume) {
        if (IsOwn(source)) {
            _volumes[source] = Mathf.Clamp01(volume); // as Unity stores it
            volume = _volumes[source] * _factor;
        }
        source.volume = volume;
    }

    static float GetVolume(AudioSource source) => _volumes.TryGetValue(source, out float volume) ? volume : source.volume;

    static bool IsOwn(AudioSource source) {
        if (_aircraft == null || _others.Contains(source)) return false;
        if (_volumes.ContainsKey(source)) return true;
        if (source == SceneSingleton<CameraStateManager>.i.windNoiseExternal) return true; // in the cockpit view the wind of the own aircraft
        // In flight the parts are not children of the aircraft.
        UnitPart part = source.GetComponentInParent<UnitPart>(true);
        if (part != null && part.parentUnit == _aircraft) return true;
        _others.Add(source);
        return false;
    }

    // A filter works on every sound of its object, and some of the damped sounds share it with warnings or doors:
    // those bypass it. Repeated every frame, because the game adds sounds during the flight.
    static void Muffle() {
        SeparateWind(SceneSingleton<CameraStateManager>.i);
        foreach (AudioSource damped in _volumes.Keys) {
            if (damped == null) continue;
            damped.GetComponents(_onObject);
            foreach (AudioSource source in _onObject) {
                if (!_bypass.ContainsKey(source)) _bypass[source] = source.bypassEffects;
                source.bypassEffects = !_volumes.ContainsKey(source);
            }
            if (damped.TryGetComponent(out AudioLowPassFilter _)) continue;
            AudioLowPassFilter filter = damped.gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = MuffledCutoff;
            _filters.Add(filter);
        }
    }

    // The wind plays on the object of the AudioListener, where a filter works on everything that is heard.
    // The same sound on an object of its own takes its place, until the camera is gone.
    static void SeparateWind(CameraStateManager camera) {
        AudioSource old = camera.windNoiseExternal;
        if (old.gameObject != camera.gameObject) return;
        GameObject holder = new("Wind");
        holder.transform.SetParent(camera.transform, false);
        AudioSource wind = holder.AddComponent<AudioSource>();
        wind.clip = old.clip;
        wind.outputAudioMixerGroup = old.outputAudioMixerGroup;
        wind.loop = old.loop;
        wind.priority = old.priority;
        wind.spatialBlend = old.spatialBlend;
        wind.dopplerLevel = old.dopplerLevel;
        wind.pitch = old.pitch;
        wind.volume = old.volume;
        wind.Play();
        camera.windNoiseExternal = wind;
        _volumes[wind] = GetVolume(old);
        _volumes.Remove(old);
        UnityEngine.Object.Destroy(old);
    }

    static void Unmuffle() {
        foreach (AudioLowPassFilter filter in _filters)
            if (filter != null) UnityEngine.Object.Destroy(filter);
        foreach (KeyValuePair<AudioSource, bool> sound in _bypass)
            if (sound.Key != null) sound.Key.bypassEffects = sound.Value;
        _filters.Clear();
        _bypass.Clear();
    }

    // Every method of the game that sets the volume of an engine or airflow sound. The same classes also play other sounds
    // (rotor strike, nozzle drive, scraping, cockpit rattle), so the methods are listed one by one.
    [HarmonyPatch]
    public static class VolumePatch {
        static readonly MethodInfo _set = AccessTools.PropertySetter(typeof(AudioSource), nameof(AudioSource.volume));
        static readonly MethodInfo _get = AccessTools.PropertyGetter(typeof(AudioSource), nameof(AudioSource.volume));

        static IEnumerable<MethodBase> TargetMethods() {
            Type afterburner = AccessTools.Inner(typeof(JetNozzle), "Afterburner");
            return [
                AccessTools.DeclaredMethod(typeof(Aircraft), "UpdateAudio"),
                AccessTools.DeclaredMethod(typeof(Turbojet), "Animate"),
                AccessTools.DeclaredMethod(typeof(Turbofan), "Animate"),
                AccessTools.DeclaredMethod(afterburner, "Run"),
                AccessTools.DeclaredMethod(afterburner, "Audio"),
                AccessTools.DeclaredMethod(afterburner, "SetCockpitSounds"),
                AccessTools.DeclaredMethod(typeof(TurbineEngine), "Animate"),
                AccessTools.DeclaredMethod(typeof(ConstantSpeedProp), "PropAnimate"),
                AccessTools.DeclaredMethod(typeof(PropFan), "FixedUpdate"),
                AccessTools.DeclaredMethod(typeof(DuctedFan), "Animate"),
                AccessTools.DeclaredMethod(typeof(RotorShaft), "AnimateRotor"),
                AccessTools.DeclaredMethod(AccessTools.Inner(typeof(DuctedThrustSystem), "IntakeDoor"), "Animate"),
                AccessTools.DeclaredMethod(AccessTools.Inner(typeof(SwivelDuctSystem), "LiftFan"), "Update"),
                // Airflow
                AccessTools.DeclaredMethod(typeof(AoAFeedback), nameof(AoAFeedback.RunAoAFeedback)),
                AccessTools.DeclaredMethod(typeof(Airbrake), "Update"),
                AccessTools.DeclaredMethod(typeof(ControlSurface), nameof(ControlSurface.Aero)),
                AccessTools.DeclaredMethod(typeof(CameraStateManager), "Update"),
                AccessTools.DeclaredMethod(typeof(CameraFreeState), nameof(CameraFreeState.UpdateState)),
                AccessTools.DeclaredMethod(typeof(CameraRelativeState), nameof(CameraRelativeState.UpdateState))
            ];
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) => instructions
            .MethodReplacer(_set, AccessTools.Method(typeof(Helmet), nameof(SetVolume)))
            .MethodReplacer(_get, AccessTools.Method(typeof(Helmet), nameof(GetVolume)));
    }

    // The game never sets the volume of the start of a turbine, it only plays it.
    [HarmonyPatch(typeof(TurbineEngine), "Update")]
    public static class StartupPatch {
        static void Postfix(AudioSource ___startupAudio) {
            if (___startupAudio != null) SetVolume(___startupAudio, GetVolume(___startupAudio));
        }
    }
}
