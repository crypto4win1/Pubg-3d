# IRON FRONT 3D — Architecture

## 1. Design goals

| Goal | Decision |
|---|---|
| Runnable with zero external assets | Every mesh, material, sound and UI element is generated from code at runtime |
| Offline-first battle royale | 1 player + up to 49 bots; no server, no accounts |
| Mid-range phone at 30 FPS | URP Forward, SRP Batcher, cached palette materials, static-batched vegetation, staggered AI, chunked prop streaming |
| No fragile Inspector wiring | Scenes contain **one** bootstrap object; all services, prefabs and UI are constructed in dependency order at runtime |
| Honest multiplayer story | `INetworkTransport` abstraction; only `OfflineNetwork` exists in this build |

## 2. Scene flow

```
Bootstrap.unity            MainMenu.unity               Game.unity
┌──────────────┐   auto    ┌──────────────────┐  PLAY   ┌────────────────────┐
│ Bootstrap.cs │──────────▶│ MainMenuBootstrap│────────▶│ GameSceneBootstrap │
│ services:    │           │ Menu camera +    │         │ Map / Zone / Match │
│ GameManager  │           │ UIRoot(menu) +   │         │ UI / DayNight /    │
│ Save/Input/  │           │ MainMenuUI       │         │ ChunkManager       │
│ Audio/Quality│           └──────────────────┘         └────────────────────┘
│ Pools/Chapters│
└──────────────┘
```

Each scene is a ~5 KB YAML file with a single GameObject + one MonoBehaviour.
`IRON FRONT → Build All Scenes` regenerates them if they are ever lost.

## 3. Runtime service graph

```
Bootstrap.Awake()
 ├─ SaveSystem.Load()                       (JSON + .bak recovery)
 ├─ GameManager          (state machine, target 30 FPS, mode/stage)
 ├─ IronFrontInput       (Input System actions built in code)
 ├─ AudioManager         (procedural clips via AudioSynth)
 ├─ QualityManager       (Performance / Balanced / High + auto-downscale)
 ├─ PerformanceMonitor   (real FPS / frame-ms sampling)
 ├─ ProjectilePool / GrenadePool (ObjectPool<T>)
 ├─ ChapterManager       (3 × 20 = 60 stages)
 └─ OfflineNetwork       (INetworkTransport, IsOnline = false)

GameSceneBootstrap.Awake()
 ├─ MapBuilder           → 5 zones, roads, buildings+doors, vehicles,
 │                          vegetation scatter (exclusion zones), loot points,
 │                          runtime NavMesh bake
 ├─ Sun + DayNightCycle  → 10-minute day, starts 17:30 (night falls mid-match)
 ├─ SafeZone             → 7 phases, map-bounded centres, DPS outside
 ├─ ChunkManager         → 2 Hz prop culling + vehicle sleep
 ├─ MatchManager         → loot scatter, 50 fighters, plane+parachutes,
 │                          4 air drops, deaths, win/lose, results
 └─ UIRoot               → canvas, HUD, TouchControls, InventoryUI, MapUI,
                            PauseUI, ResultsUI
```

## 4. Match lifecycle

1. `MatchManager.Start()` reads `GameManager` (mode, fighter count, stage).
2. **Loot**: `LootSpawner.ScatterLoot(MapBuilder.LootPoints)` — 2–3 items per
   marker from `LootCatalog` (weapons carry real `WeaponData` via `WeaponHolder`).
3. **Spawn**: `CharacterAssembler.CreatePlayer()` + `CreateBot()` build the
   full rig in code (factory soldier, collider, health, inventory, weapons,
   animator, NavMeshAgent).
4. **Insertion**: transport plane crosses the map; fighters jump staggered,
   `Parachute` free-falls, canopy opens at 90 m, players steer with the
   joystick, bots drift to the zone centre, everyone lands on the NavMesh.
5. **Zone**: `SafeZone.Begin()` → 7 phases (wait → shrink → damage outside).
6. **Air drops**: 4 crates every 75 s, first at 35 s, inside the current zone;
   `AirDrop.Open()` spills rare loot handled by `PlayerInteraction`.
7. **Combat**: `WeaponSystem` (projectile or hitscan) → `PlayerHealth`
   (head/body/limb multipliers × armor) → `DeathEvent` on the bus.
8. **End**: last fighter standing or player death → `MatchEndEvent` →
   `ResultsUI` (XP, placement, kills, stage objective).

## 5. Script modules (`Assets/Scripts`)

| Module | Responsibility |
|---|---|
| `Core` | Bootstrap, GameManager, EventBus, GameRefs, MapBuilder, Mats (shader-safe materials), Input, Quality, Performance, ObjectPool |
| `Player` | Controller (move/stance/jump), Camera (3rd person + zoom toggle), Health, Interaction, ProceduralAnimator |
| `Combat` | WeaponData (SO), WeaponCatalog (runtime presets), WeaponSystem, Projectile, Grenade, CombatFX |
| `Weapons` | CharacterFactory, WeaponFactory, BuildingFactory, VehicleFactory, NatureScatter |
| `Inventory` / `Loot` | Backpack with capacity, LootItem SO, LootCatalog, LootPickup, LootSpawner |
| `Vehicles` | Arcade VehicleController (enter/exit/seats/damage/sleep) + VehicleCamera |
| `Interaction` | Doors with real hinges |
| `SafeZone` | 7-phase shrinking zone + wall mesh |
| `BattleRoyale` | MatchManager, CharacterAssembler, Parachute, AirDrop |
| `AI` | BotController state machine (Loot/Roam/Engage/Retreat) with staggered thinking |
| `Missions` | ChapterManager: 60 stages, objectives, XP rewards, unlock rules |
| `DayNight` | Sun cycle + NightVision tint |
| `Audio` | AudioSynth (procedural clips) + AudioManager |
| `Optimization` | ChunkManager streaming |
| `UI` | UIFactory/UITheme + HUD, TouchControls, MainMenu, Inventory, Map, Pause, Settings, Results, UIRoot |
| `Editor` | IronFrontSetup (URP/Android/scenes), IronFrontValidator, BuildAndroid (CI) |
| `Multiplayer` | INetworkTransport + OfflineNetwork (explicitly NOT online) |

## 6. Event bus events

`DamageEvent`, `DeathEvent`, `LootEvent`, `ZonePhaseEvent`, `MatchEndEvent`,
`HealthChangedEvent`, `AmmoChangedEvent`, `VehicleEvent` —
gameplay publishes, UI subscribes; no UI → gameplay references.

## 7. Data assets

- `Assets/ScriptableObjects/Weapons/*.asset` — 6 weapons (AR, SMG, Sniper,
  Shotgun, Pistol, LMG) with real falloff/fire-rate/recoil values.
- `Assets/ScriptableObjects/Items/*.asset` — 13 items (ammo, meds, armour,
  backpack, grenades).
- Runtime fallbacks (`WeaponCatalog`, `LootCatalog`) make the game playable
  even if these assets are never assigned to a component.

## 8. Materials

`Core/Mats.cs` resolves the correct shader at runtime: URP Lit when a URP
pipeline asset is active, otherwise Standard — so the project never renders
magenta, in the Editor *or* before `Setup Project` runs. Colours are cached in
a palette dictionary, which keeps SRP Batcher batches large.

## 9. Multiplayer boundary

```csharp
public interface INetworkTransport {
    bool IsOnline { get; }
    int LocalPlayerId { get; }
    void SendInput(int playerId, Vector2 move, Vector2 look, bool fire);
    void Disconnect();
}
```

Only `OfflineNetwork` (`IsOnline => false`) is implemented. Online play
requires a real transport (Netcode for GameObjects / Photon / FishNet), a
server build, and cross-device testing — none of which can be claimed here.

## 10. Determinism & saves

`SaveSystem` writes `ironfront_save.json` atomically (tmp → copy → swap) and
recovers from `.bak`. It stores level, XP, completed/unlocked stages,
achievements, stats and every player setting. `ResultsUI` awards XP and
completes a stage only when `ChapterManager.CheckObjective` passes.
