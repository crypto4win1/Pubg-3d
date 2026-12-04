# IRON FRONT 3D — Performance Plan (Redmi Note 8 Pro)

Target device: **Redmi Note 8 Pro** — Helio G90T, Mali-G76 MC4, 6 GB RAM,
1080×2340 (game runs landscape), Android 10+.

## 1. Measured vs planned (honesty first)

| Metric | Status |
|---|---|
| FPS on device | **Not measured** — no physical device or Unity build is available in this environment |
| Memory on device | **Not measured** — same reason |
| Editor FPS | **Not measured** — no Unity Editor here |
| Static budgets below | Targets derived from the code's density settings; verify with the built-in FPS counter |

The game shows a live FPS readout (top-right) and the pause menu shows
`FPS · frame-ms · GC MB`, so the first device run produces real numbers to
compare against this plan.

## 2. Rendering budget targets

| Budget | Target | How the code gets there |
|---|---|---|
| Frame rate | 30 FPS locked (`Application.targetFrameRate = 30`) | GameManager |
| Draw calls | < 300 | Palette materials (`Mats.Cached`) + SRP Batcher; vegetation grouped under 3 shared-material roots for static batching |
| Triangles | 150–250 k visible | Primitives only; trees are 2 cubes; LOD levels drop in Performance tier |
| Shadows | 1 cascade, 45 m | QualitySettings + `QualityManager` |
| Pixel lights | 1 (Balanced) | `QualityManager.Apply` |
| MSAA | Off | URP asset + quality tiers |
| HDR | Off | URP asset mobile preset |
| Texture memory | < 80 MB | No textures — flat materials |
| Audio voices | 64 real | AudioManager |
| Particles | Cheap mesh spheres with auto-destroy | CombatFX |

## 3. CPU budget (per frame @30 FPS = 33.3 ms)

| System | Cost control |
|---|---|
| Bots (49) | Staggered thinking: near = 10 Hz, far = 4 Hz; bursts are coroutines; NavMeshAgent avoidance = LowQuality |
| Safe zone damage | 2 Hz sweep over `PlayerHealth` |
| Chunk streaming | 2 Hz prop toggle + vehicle sleep |
| Loot search (bots) | Radius 90 m, `FindObjectsByType` at think-time only |
| UI | No per-frame `ToString` on hot paths except FPS (once per frame, small); text updates only on events |
| Projectiles | Pooled (64 warm), linecast per step, auto-release at range |
| GC | No allocations in combat loops except rare logs; pooling for bullets/grenades |

## 4. Quality tiers

| Tier | Shadows | Pixel lights | LOD bias | Max LOD level | Resolution |
|---|---|---|---|---|---|
| Performance | Off, 25 m | 0 | 0.7 | 1 | half |
| Balanced (default) | 1 cascade, 45 m | 1 | 1.0 | 0 | native |
| High | 1 cascade, 70 m | 2 | 1.4 | 0 | native |

`QualityManager` auto-downgrades once when average FPS < 24 for 4 s
(never upgrades behind the player's back, maximum 2 downgrades).

## 5. Recommended device settings

1. Settings → Graphics → **Balanced** (default) or **Performance** if the
   first match averages < 28 FPS.
2. Keep `Application.targetFrameRate = 30`; raising it on a G90T trades heat
   for stutter.
3. Close background apps; the game requests no internet permissions.

## 6. How to capture real numbers (after first APK)

1. Install the APK from the Actions artifact.
2. Play one full match; read the top-right FPS and the pause-menu line.
3. For detailed capture (optional, needs a PC):
   `adb shell dumpsys gfxinfo com.ironfront.br3d framestats`.
4. Send the numbers and they can be set into this document verbatim.

## 7. Known risks on this device class

- 49 NavMesh agents with path recalculation: if frame time spikes, lower
  `GameManager.totalFighters` to 35–40 (Inspector field, no code change).
- First match includes NavMesh bake + loot scatter: a 0.5–1.5 s hitch is
  expected on load, not during play.
- Emissive/unlit zone wall is cheap but transparent — one draw call.
