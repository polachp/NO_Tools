# Natural voices for SAPI 5 TTS in Nuclear Option (Windows)

Status: draft. The registry cleanup in part 1 was done on one PC and worked. The NaturalVoiceSAPIAdapter reinstall in part 2 is not verified yet, and neither is that the adapter's voices are used by Nuclear Option in-game. Update this file after testing.

## Background

Mods that use TTS in Nuclear Option appear to speak with the default Windows SAPI 5 voice (not confirmed from the game's code). Without extra software, Windows exposes only the classic desktop voices (for example David, Zira, Hazel). The "Natural" voices from Narrator and Edge are not visible to SAPI 5 apps.

[NaturalVoiceSAPIAdapter](https://github.com/gexgd0419/NaturalVoiceSAPIAdapter) registers those voices as SAPI 5 voices. Its author warns that Windows updates can break it.

## Part 1: Repair a broken SAPI after a failed adapter install

Symptoms: `New-Object -ComObject SAPI.SpVoice` works, but `$v.Voice` is null, `$v.GetVoices()` fails with `0x80045039`, and the default voice id points to `...TokenEnums\NaturalVoiceEnumerator\...`. A likely cause is that the adapter folder was deleted or moved after installation (a guess, not confirmed).

Back up first (admin PowerShell):

```powershell
reg export "HKLM\SOFTWARE\Microsoft\Speech\Voices" "$env:USERPROFILE\Desktop\zaloha-hlasy.reg" /y
reg export "HKCU\Software\Microsoft\Speech\Voices" "$env:USERPROFILE\Desktop\zaloha-hlasy-uzivatel.reg" /y
```

Remove the default voice choice and the adapter's enumerator keys:

```powershell
Remove-ItemProperty "HKCU:\Software\Microsoft\Speech\Voices" -Name DefaultTokenId -ErrorAction SilentlyContinue
Start-Process cmd -Verb RunAs -ArgumentList '/k reg delete "HKLM\SOFTWARE\Microsoft\Speech\Voices\TokenEnums\NaturalVoiceEnumerator" /f & reg delete "HKLM\SOFTWARE\WOW6432Node\Microsoft\Speech\Voices\TokenEnums\NaturalVoiceEnumerator" /f'
```

The black window should print "The operation completed successfully" twice. Then, in a new PowerShell window:

```powershell
$v = New-Object -ComObject SAPI.SpVoice
$v.GetVoices() | ForEach-Object { $_.GetDescription() }
$v.Speak("Missile launch detected")
```

Expected: David, Hazel and Zira are listed and the sentence is spoken. Restart the game afterwards.

## Part 2: Install the adapter again with a local voice

1. Check that TTS in the game works with the current voice first, so you can tell later what broke.
2. Download the release zip from the adapter's Releases page. Compare its SHA256 with the value on the release page.
3. Extract it to a permanent folder, for example `C:\Tools\NaturalVoiceSAPIAdapter`. Do not delete or move this folder afterwards.
4. Optional, before running the installer: in `HKCU\Software\NaturalVoiceSAPIAdapter\Enumerator` set DWORD `NoNarratorVoices=0`, `NoEdgeVoices=1`, `NoAzureVoices=1` (value names taken from the adapter's source, not tested). This keeps only the local Narrator voices and disables the online ones.
5. Run `Installer.exe`, install both the 32-bit and the 64-bit version (confirm UAC), keep only the Narrator voices enabled, close the window.
6. The voice you want must be installed in Windows: Settings > Accessibility > Narrator > Add natural voices.
7. List voices in 64-bit and 32-bit PowerShell (`C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe`).
8. Set the default voice and test:

```powershell
$v = New-Object -ComObject SAPI.SpVoice
$hlas = $v.GetVoices() | Where-Object { $_.GetDescription() -like "*Jenny*" } | Select-Object -First 1
if ($hlas) {
  Set-ItemProperty "HKCU:\Software\Microsoft\Speech\Voices" -Name DefaultTokenId -Value $hlas.Id
  (New-Object -ComObject SAPI.SpVoice).Speak("Missile launch detected")
} else { "Voice not listed" }
```

9. Restart the game and test in flight.

## Reverting

Run the adapter's `Installer.exe` and uninstall, then set `DefaultTokenId` to a classic voice (the same script as above with `*Zira*` or `*David*`), or delete the value. The `.reg` backups from part 1 describe the broken state, do not import them.

## Open points

- Does Nuclear Option really use the system default SAPI voice? Confirm in the mod or game code.
- Does a voice from the adapter work in-game after the reinstall?
- Does a Windows update break the adapter?
