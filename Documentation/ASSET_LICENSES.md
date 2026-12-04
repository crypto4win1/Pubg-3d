# IRON FRONT 3D — Asset & License Status

## 1. What is actually inside the repository

| Content | Origin | License |
|---|---|---|
| All C# code (`Assets/Scripts/**`) | Written for this project | Original work — use freely in your project |
| Characters, weapons, buildings, vehicles, trees | Generated at runtime from Unity primitives (`CharacterFactory`, `WeaponFactory`, `BuildingFactory`, `VehicleFactory`, `NatureScatter`) | Original — no third-party geometry |
| Materials | Generated at runtime (`Core/Mats.cs`) + 20 `.mat` presets in `Assets/Materials` (URP Lit, plain colours) | Original |
| Sound effects | Synthesised at runtime by `AudioSynth` (gunshot, explosion, door, click, engine) | Original |
| UI (menus, HUD, icons) | Built from code (`Assets/Scripts/UI/**`), no image files | Original |
| Textures | **None** — the game uses flat colours only | — |
| Fonts | Unity built-in `LegacyRuntime.ttf` | Ships with Unity (Unity Companion License) |
| Unity packages (URP, Input System, Test Framework, TMP) | Unity Package Manager, `Packages/manifest.json` | Unity Companion License |

> **No Asset Store content was downloaded or imported.** Nothing here is
> copied from PUBG, Fortnite or any other game — the name, map, weapons and
> characters are original.

## 2. Why code-generated art

- The project must open and build without network access or store purchases.
- Procedural props keep the APK small, materials batched and the art 100 %
  license-clean.
- Every visual can later be replaced by a purchased pack without touching
  gameplay code (factories return `GameObject`s).

## 3. Optional upgrades (NOT included, NOT purchased)

If you later decide to buy assets, these *categories* fit the code with
minimal work. **Prices and links change — check the Asset Store from your
phone before buying. Nothing in this repo requires them.**

| Need | Asset Store search | Notes |
|---|---|---|
| Character models with rigs | "low poly soldier", "mobile characters" | Replace `CharacterFactory.CreateSoldier` return; keep the `Hips/Torso/ArmL/ArmR/LegL/LegR` hierarchy for `ProceduralAnimator` or add an Animator Controller |
| Weapons | "low poly weapons pack", "FPS weapons mobile" | Plug the prefab into `WeaponData.viewModelPrefab`; keep a child named `Muzzle` |
| Environment / buildings | "low poly city", "military base pack" | Swap `BuildingFactory`; keep `LootSpawnPoint` children and a `Door` hinge |
| Vehicles | "low poly vehicles" | Set on `VehicleFactory`; must expose `VehicleController` seats |
| Sounds / music | "mobile sfx pack" | Assign clips to `AudioManager` / `WeaponData.fireSound` |
| Skybox / HDRI | "mobile skybox" | Assign `RenderSettings.skybox` |

**License rule:** record each purchase (name, store, date, license type) in
the table below before importing. Do not redistribute paid raw assets in a
public repo.

### Purchased third-party assets

| Asset | Store / Author | License | Date |
|---|---|---|---|
| _(none imported)_ | — | — | — |

## 4. Third-party trademarks

"PUBG", "PUBG Mobile" and "Fortnite" are trademarks of their owners. This
project is **inspired by the battle-royale genre** but contains no PUBG
content, logos, map names, weapon names or audio. Use the name
**IRON FRONT 3D** for any release.

## 5. Fonts / emoji usage

The HUD uses ASCII text plus a skull glyph in the kill feed. If a font lacks a
glyph, Unity falls back silently — cosmetic only.
