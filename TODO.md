# NO_TOOLS – TODO

Pracovní plán. Postupujeme shora dolů, hotové položky se odškrtávají.
(`TODO.txt` je původní changelog upstreamu NOTT, ten neměníme.)

## 1. Úklid po zprovoznění
- [x] Vypnout `Debug Mode` v `NO_TOOLS.cfg`
- [x] Smazat sirotčí sekci `[MFD Color]` z `NO_TOOLS.cfg`
- [x] Smazat `NO_Tactitools-handoff.md` a `_dl\noap\` (NOAutopilot DLL už není potřeba)
- [ ] Push commitů na GitHub (`polachp/NO_Tools`)

## 2. Repo a build
- [ ] Přejmenovat lokální složku `NO_Tactitools` → `NO_Tools` (udělá uživatel mimo běžící session)
- [ ] Přejmenovat vnitřní projekt: složka, `.sln`, `.csproj` → `NO_Tools`
- [ ] Zjednodušit build: výchozí `GameDirectory` = standardní cesta Steamu, odstranit autorovy targety (zip přes 7-Zip, spuštění hry po buildu), aby stačilo `dotnet build -c Release`
- [ ] Build rovnou nasadí do `BepInEx\plugins\NO_TOOLS\` (dnes se kopíruje ručně z `bin/out`)
- [ ] Vlastní verzování: `0.7.2` → `1.0.0` (`BepInPlugin` + `<Version>` v csproj)

## 3. Dokumentace
- [ ] Přepsat `README.md` pro NO_TOOLS: co mod je, instalace, odkaz na `CONFIG.md`, bez odstraněných funkcí
- [ ] Changelog NO_TOOLS (co se změnilo oproti NOTT 0.7.2)

## 4. Ověření ve hře
Ověřeno: Countermeasures (držení), Fuel HUD, Target List, načtení bez chyb.
Zbývá vyzkoušet:
- [ ] Advanced Slot Selection
- [ ] CM & Weapon Display (+ přepínání MFD Nav Toggle Screens)
- [ ] Loadout Preview (MFD i HMD)
- [ ] Delivery Checker
- [ ] Ammo Conservation Indicator
- [ ] Boot Screen Animation
- [ ] Artificial Horizon
- [ ] Unit Marker Distance Indicator (+ zvuk)
- [ ] Camera Tweaks (reset FOV, pohled na letiště, padlock)

## 5. Odolnost vůči aktualizacím hry
- [ ] Hook na vstupy ovladače (`ControllerInputInterceptionPatch`) cílí na zamaskované jméno metody Rewired (`IABYVXCCfipGKoUulcRWScgoDgfh`), které se mění s aktualizacemi hry. Najít metodu podle signatury, nebo přejít na veřejné API Rewired.
- [ ] Při startu logovat jako varování každý patch nebo reflexní pole, které se nenašlo (dnes to ve hře tiše nefunguje)

## 6. Nové funkce
- [ ] Držení výšky (altitude hold), zapínané tlačítkem
- [ ] Držení kurzu (heading hold), zapínané tlačítkem
  - inspirace: https://github.com/qwerty1423/no-autopilot-mod (bez závislosti na jeho DLL)

## Mimo náš mod (jen poznámka)
- `WSOYappinator` padá na `Aircraft.add_OnRearm` (napsaný pro starší verzi hry)
- `com.hellcat92.fuelburnhud.cfg` v configu: ověřit, že se jiný fuel mod nepřekrývá s Fuel HUD
