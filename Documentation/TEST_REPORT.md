# IRON FRONT 3D — Test & Validation Report

> **Honesty statement:** this project was authored in a cloud workspace that has
> **no Unity Editor, no .NET/Mono compiler and no Android device**. Nothing in
> this document claims that the game was compiled, that an APK was built, or
> that frame rates were measured on hardware — those steps require your
> environment (GitHub Actions + phone). Everything below is what *could* be
> verified here, plus the exact tests that will run once opened in Unity.

## 1. What was actually executed here

`python3 Tools/validate_project.py` — structural validation without Unity:

| Check | Result |
|---|---|
| Every asset & folder has a `.meta` | ✅ PASS |
| Unique asset GUIDs | ✅ PASS (156 GUIDs, 0 duplicates) |
| Scenes exist and parse as YAML | ✅ PASS (3 scenes) |
| Scene → script GUID references resolve | ✅ PASS (Bootstrap / MainMenuBootstrap / GameSceneBootstrap) |
| `EditorBuildSettings` lists the 3 scenes in order | ✅ PASS |
| C# brace/paren balance (string-aware) | ✅ PASS (70 files, ~7,100 lines) |
| File/class name consistency for components | ⚠️ 1 warning (`NetworkAbstraction.cs` holds two types — legal C#, Unity imports it fine) |
| Android backend = IL2CPP, ARM64 | ✅ PASS |
| Active input handling = Both (legacy touch + Input System) | ✅ PASS |
| Quality tiers Performance/Balanced/High | ✅ PASS |
| No secret patterns committed | ✅ PASS |
| Documentation present | ✅ (after this file) |
| APK not committed | ✅ PASS |

Reproduce with:

```bash
python3 Tools/validate_project.py
```

## 2. Automated Unity tests included (not yet executed — need Unity)

### EditMode (`Assets/Tests/EditMode`)

| Test | Asserts |
|---|---|
| `InventoryTests.BackpackRejectsItemsThatDoNotFit` | capacity 10, add 6, reject 8 → 6 used |
| `InventoryTests.RemovingItemFreesSpace` | remove returns space to 0 |
| `WeaponDataTests.DamageIsFullInsideFalloffStart` | full damage ≤ falloffStart |
| `WeaponDataTests.DamageFallsOffWithDistance` | mid-range < full, ≥ min factor, floor at long range |
| `WeaponDataTests.DamageNeverGoesNegative` | clamping |
| `SafeZoneTests.CenterIsInsideZone` | inside/outside math |
| `SafeZoneTests.ZoneHasSevenPhases` | `PhaseCount == 7` |
| `ChapterTests.SixtyStagesAcrossThreeChapters` | 3 chapters × 20 = 60 |
| `ChapterTests.FirstStageIsUnlocked` | progression rule |
| `SaveDataTests.SaveDataRoundTripsThroughJson` | key/value arrays survive JsonUtility |
| `SaveDataTests.XpCurveStartsAtOneHundred` | 100 / 150 / 200 XP curve |

### PlayMode (`Assets/Tests/PlayMode`)

| Test | Asserts |
|---|---|
| `MatchFlowTests.BootstrapSceneLoads` | Bootstrap scene loads, GameManager + Input exist |
| `MatchFlowTests.GameSceneSpawnsFighters` | Game scene builds map/match, `AliveCount > 0` |

Run in Unity: **Window → General → Test Runner → EditMode / PlayMode → Run All**.

CI: the `validate` workflow runs the Python validator on every push; the
Unity tests can be added to `build-android.yml` with `game-ci/unity-test-runner`
once the license secrets exist.

## 3. Code-review checklist performed manually

| Area | Verified |
|---|---|
| All 65 gameplay scripts + 6 test files compile-level: braces, namespaces, no duplicate type names | ✅ |
| No `Camera.main` fallback that can hijack the player camera (view-model attaches to the player camera) | ✅ |
| No `tag = "Prop"` writes (TagManager has no such tag; `PropMarker` component used instead) | ✅ |
| Materials use a shader that always exists (Standard first, URP Lit only as fallback) | ✅ |
| Safe-zone centre clamped inside map bounds | ✅ |
| NavMesh bake failure falls back to direct steering (bots never freeze) | ✅ |
| Parachute landing snaps to NavMesh with `SamplePosition` | ✅ |
| Scene YAML: 3 scenes, one bootstrap component each, valid GUID chain | ✅ |
| Android manifest-free permissions (no INTERNET) | ✅ (ForceInternetPermission: 0) |

## 4. Known unverified items (must be tested on device/build)

1. Unity compile of 70 scripts (CI log will show any warning/error).
2. IL2CPP + ARM64 build success and APK install on MIUI.
3. Actual FPS / memory on Redmi Note 8 Pro (HUD shows live FPS).
4. Touch feel: joystick radius, fire button ergonomics, look sensitivity.
5. NavMesh bake duration on device (expected ~0.5–1.5 s once at match start).
6. Balance pass on bot difficulty / weapon damage.

## 5. Status summary

| Item | Status |
|---|---|
| Project structure & YAML/serialization integrity | ✅ validated |
| Gameplay logic implemented | ✅ code-complete, not yet compiled |
| Unity Test Framework suite | ✅ written, not yet executed |
| APK built | ❌ not built here — use GitHub Actions (see BUILD_GUIDE) |
| Device-tested | ❌ no device available in this environment |

## 6. Round 2 validation (after the final code fixes)

Re-ran after these fixes landed:

- **Namespace hygiene:** added missing `using IronFront.Core;` to
  `UI/HUD.cs` (GameRefs) and `using IronFront.AI;` to
  `BattleRoyale/CharacterAssembler.cs`.
- **No duplicate type names:** renamed `VehicleCamera` →
  `VehicleChaseCamera` so the file/class names match 1:1.
- **Bot spawning:** `NavMeshAgent` is created disabled, then
  `BotController.EnableAgent()` warps it onto the baked NavMesh; if no mesh
  exists it falls back to direct steering instead of freezing.
- **Materials:** `Mats` prefers the always-present Standard shader, so the world
  is never magenta — even before `Setup Project` creates the URP asset.
- **Quality:** tier indices clamped with
  `Mathf.Min(index, QualitySettings.count - 1)` for fresh projects.
- **Bots' view models:** `WeaponSystem.RefreshViewModel` returns unless the
  owner is the player, so bot guns never attach to the player camera.
- **Animator:** flinch decay moved after pose composition (it previously only
  decayed), bots animate from `NavMeshAgent.velocity`, crouch/prone lower the
  hips.
- **AirDrop.** open state, canopy detach and loot spill verified by inspection.
- **Scenes:** re-verified — each scene has exactly 1 `m_Script` reference, all
  internal fileIDs resolve (the only "external" ids are the built-in resources
  `10001` spot cookie and `11500000` MonoScript), 3 scenes in
  EditorBuildSettings.

Validator result after these fixes:

```
PASSED  (29)
WARNINGS (2)
  ! NetworkAbstraction.cs holds two types (legal C#; imports fine)
  ! URP asset is created on Setup Project / first CI run (by design)
VALIDATION PASSED with warnings
```

## 7. Round 3 (final): serialization, asmdefs, input & lighting

- **SaveData:** `Dictionary` fields replaced with serializable `IntPair[]` /
  `StringPair[]` arrays (JsonUtility cannot serialize dictionaries); added
  `Migrate()` to null-guard old saves, `GetStat/SetAchievement/…` helpers,
  and a JsonUtility round-trip EditMode test (`SaveDataTests`).
  > Note: previous saves that stored dictionaries deserialize with empty
  > arrays — stats reset once, everything else (level/xp/settings) is kept.
- **Assembly definitions:** added `IronFront` (runtime), `IronFront.Editor`
  (Editor-only, references URP), `IronFront.EditModeTests`,
  `IronFront.PlayModeTests`. Runtime asmdef references only InputSystem +
  uGUI, so the URP package is free to upgrade without touching game code.
- **Input:** removed the stale claim that an `.inputactions` asset exists —
  actions are built in code (`IronFrontInput`), touch handled by UI.
- **Lighting:** `NightVision` no longer writes ambient light (it fought
  `DayNightCycle` every frame). DayNight owns ambient, uses a moonlit
  minimum (0.16,0.18,0.24) so night stays readable on a phone screen, and
  doubles ambient/intensity while `NightVision.Active`.
- **Quality:** native resolution captured once in `Awake`; Performance tier
  halves it, Balanced/High restore full resolution (previously a downgrade
  could not be undone at runtime).
- **Project version:** revision hash corrected to the real
  `6000.0.23f1 (1c4764c07fb4)` so Unity Hub links and CI version matching
  agree.
- **Packages:** `com.unity.textmeshpro` removed (does not exist for Unity 6
  as a standalone package); `com.unity.ugui 2.0.0` added — it contains uGUI
  + TextMeshPro for Unity 6.
- **Validation:** 29/29 checks still pass after every change above.

Final validator output:

```
PASSED  (29)   ·   WARNINGS (2)
VALIDATION PASSED with warnings
```

## 8. Round 4 — GitHub Actions contract (game-ci v6 + Unity Personal)

Reviewed the actual game-ci sources (unity-builder v4/v6, cli v0.1.77) before
touching the workflow. Findings that changed the project:

| Finding (from game-ci source) | Consequence for this repo |
|---|---|
| `unity-builder@v4` throws `Missing Unity License File and no Serial` when `UNITY_SERIAL` is empty — it only knows the `.ulf` route | Switched to **`@v6`** (game-ci CLI wrapper) |
| Unity removed offline/Personal `.ulf` activation; a Hub-made `.ulf` is machine-bound → `Machine bindings don't match` | Docs now instruct `UNITY_EMAIL` + `UNITY_PASSWORD` only; `UNITY_LICENSE` must stay unset |
| An empty `UNITY_LICENSE` env var makes the CLI resolve the `file` strategy instead of `personal` | Workflow no longer forwards `UNITY_LICENSE` at all |
| Strategy order is `file → serial → floating → personal`; a `.ulf` also needs email+password | Never supply both a `.ulf` and account credentials |
| `validateBuild()` fails the job unless the log has `Build succeeded!` or a `# Build results #` block with `Errors: 0` | `BuildAndroid.Build` now prints both verbatim |
| `-quit` would exit Unity before/around a custom build method that exits itself | Workflow sets `manualExit: true`; method calls `EditorApplication.Exit` in try/catch/finally paths |
| CI passes `-customBuildPath`, `-buildVersion`, `-androidVersionCode`, `-androidTargetSdkVersion` | The build method now parses all four; `SetupProject()` runs **before** them so its Auto reset can't win |
| `versioning: Semantic` fails on a dirty tree and needs git tags (fresh upload has none) | `versioning: Custom` + `version: '1.0.0'` |
| `androidTargetSdkVersion` is parsed as a number and must be one of `AndroidApiLevelXX` | Workflow passes `'34'` (Unity 6 default); C# guards with `Enum.IsDefined` |
| Personal seat is held until returned; two parallel jobs take two seats | `concurrency` with `cancel-in-progress: false`; CLI returns the seat on exit |

Validator additions (now 35 checks):

```
✓ CI calls the project build method
✓ workflow sets manualExit
✓ build method prints the game-ci success marker
```

Negative tests proved each guard fires: deleting `manualExit: true` produced
`✗ build method exits by itself but the workflow does not set manualExit`,
and removing `using IronFront.Core;` from `Projectile.cs` produced
`✗ type 'ObjectPool' from IronFront.Core used without 'using IronFront.Core;'`.
