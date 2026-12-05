# IRON FRONT 3D — لعبة Battle Royale ثلاثية الأبعاد (Unity 6 · Built-in RP)

لعبة Battle Royale احترافية بهوية بصرية أصلية، مستوحاة من **نمط اللعب** في ألعاب
الباتل رويال، وبلا أي أصول أو شعارات من PUBG أو غيرها.
الهدف: **Android — Redmi Note 8 Pro (Helio G90T / Mali-G76 / 6GB) — 30 FPS**.

**Unity 6000.0.86f1** (آخر إصدار في فرع 6.0 LTS، أكتوبر 2026) — Built-in RP
— IL2CPP — ARM64 — GLES3 — **targetSdk 36** (إلزامي على Google Play منذ 2026-08-31).

> ⚠️ **حالة صادقة للمشروع**
> - **الكود**: 74 ملف C# (~7,400 سطر) — **مُترجَم فعليًا بمترجم C# حقيقي**، 0 أخطاء.
>   تم التحقق بمترجم .NET 8 SDK ضد **228 مكتبة Unity مرجعية حقيقية**
>   (`RocketModFix.UnityEngine.Redist 2022.3.62.3`) + `UnityEditor.dll` الرسمي
>   + **مصدر حزمة InputSystem 1.12.0 الرسمية** المُنزَّل من
>   `download.packages.unity.com`. تفاصيل في `Documentation/COMPILE_VERIFICATION.md`.
> - **لم يُبنَ APK هنا** لأن هذه البيئة لا تحتوي Unity Editor ولا Android SDK،
>   ولم يُجرَّب على جهاز. خطوات البناء من الموبايل عبر GitHub Actions في
>   `Documentation/BUILD_GUIDE.md`.
> - **لم تُنفَّذ اختبارات Unity** (تحتاج Editor) لكنها **تترجم بنجاح**.

---

## المحتويات السريعة

| ملف | الغرض |
|---|---|
| `Assets/Scenes/{Bootstrap,MainMenu,Game}.unity` | 3 مشاهد صغيرة، كل واحد يحتوي Component واحد يبني كل شيء وقت التشغيل |
| `Assets/Scripts/**` | 65 سكربت لعب/واجهة في 19 وحدة + 3 سكربتات محرر |
| `Assets/Tests/**` | 6 ملفات اختبار (EditMode + PlayMode) — تترجم، لم تُنفَّذ |
| `Assets/ScriptableObjects/**` | أسلحة وعناصر بقيم حقيقية |
| `.github/workflows/build-android.yml` | بناء APK على GitHub Actions (Unity 6000.0.86f1 + IL2CPP + ARM64 + API 36) |
| `Tools/validate_project.py` | تحقق بنيوي بدون Unity (مشاهد YAML، GUIDs، إعدادات) |

## ما تم تنفيذه فعليًا

- **خريطة 900×900م** بخمس مناطق (City / Military Base / Forest / Desert /
  Bridge) + طرق + مبانٍ مجوّفة بأبواب على مفاصل + أبراج مراقبة + كثبان صحراوية +
  نهر وجسر + حدود خريطة. **NavMesh يُبنى في الإطار التالي** (لا تعليق للإطار الأول).
- **50 مقاتلًا** (لاعب + بوتات) قابل للضبط، أوضاع **SOLO / DUO / SQUAD**
  (فرق بوتات أوفلاين)، هبوط بالمظلة من طائرة نقل، **صناديق إمداد جوية**.
- **منطقة آمنة بـ 7 مراحل** (انتظار → تقليص → ضرر خارجها) مُقيَّدة بحدود الخريطة.
- **أسلحة 6 أنواع** (AR/SMG/Sniper/Shotgun/Pistol/LMG) لقطة أو Hitscan، ارتداد
  وانتشار وتراجع ضرر بالمسافة، قنابل يدوية، وذخيرة.
- **غنائم ومخزون** بسعة حقيقية، خوذ ودروع بتخفيض ضرر، حقائب، علاج.
- **مركبات** (سيدان/شاحنة عسكرية/باغي) بجلوس/قيادة/خروج وكاميرا مطاردة.
- **بوتات بذكاء فعلي**: Loot → Roam → Engage → Retreat، رؤية/سمع، فرار من
  المنطقة الخطرة، تحديث متدرج (قريب 10Hz / بعيد 4Hz)، 3 مستويات صعوبة.
- **ليل/نهار** (دورة 10 دقائق) + **رؤية ليلية** خضراء.
- **3 فصول × 20 مرحلة = 60 مرحلة** مع أهداف متغيّرة ومكافآت XP وفكّ قفل تدريجي
  + حفظ JSON مع نسخة احتياطية.
- **واجهات كاملة تُبنى بالكود**: قائمة رئيسية احترافية (أوضاع + اختيار مرحلة +
  إعدادات)، HUD (صحة/ذخيرة/أحياء/Feed/بوصلة/FPS)، تحكم لمسي كامل (عصا + تشغيل +
  تصويب Toggle)، خريطة، مخزون، إيقاف، نتائج.
- **أداء موجه للموبايل**: مواد بلوحة ألوان مشتركة، نباتات مجمّعة تحت جذور
  لمشاركة Static Batching، Streaming للأشياء البعيدة، Object Pooling، 3 مستويات
  جودة مع تخفيض تلقائي عند FPS < 24، **هدف 30 FPS مثبّت**.
- **كاميرا إقلاع مضمونة**: `GameSceneBootstrap` ينشئ `BootstrapCamera` في
  `Awake` — العالم يُرسم حتى قبل ولادة اللاعب، و`BootProbe` يطبع تشخيصًا كاملًا
  (كاميرات؟ مُفعّلة؟ Pipeline؟ Shader؟ عدد Renderers المرئية؟).

## ما لم يتم (بأسباب حقيقية)

| العنصر | السبب |
|---|---|
| **APK مبني** | لا يوجد Unity ولا Android SDK في بيئة العمل. يُبنى عبر GitHub Actions |
| **قياس FPS/ذاكرة على الجهاز** | لا يوجد جهاز موصول. يوجد عدّاد FPS داخل اللعبة |
| **تشغيل اختبارات Unity** | تحتاج Unity Editor (لكنها تترجم بنجاح) |
| **ملاعب أونلاين حقيقية** | المنفّذ `OfflineNetwork` (أوفلاين). لا يُدّعى غير ذلك |
| **أصول Asset Store** | لم تُستورد شيئًا؛ كل شيء أصلي/مولّد بالكود |

## التشغيل السريع

### بناء APK من الموبايل (بدون PC)
1. المستودع: `crypto4win1/Pubg-3d` (فرع `main`، عام).
2. Settings → Secrets and variables → Actions → أضف سرّين فقط:
   `UNITY_EMAIL` + `UNITY_PASSWORD` (رخصة Unity Personal تُفعّل بالحساب لا بملف .ulf).
3. Actions → **Build Android APK** → Run workflow.
4. بعد النجاح نزّل الـArtifact `IRONFRONT3D-apk` → ثبّت اللعبة.

التفاصيل خطوة بخطوة: `Documentation/BUILD_GUIDE.md`.

### في Unity (إن توفر جهاز لاحقًا)
1. Unity Hub → Unity **6000.0.86f1** (+ Android Build Support).
2. افتح المجلد → **IRON FRONT → Setup Project (First Run)**.
3. **IRON FRONT → Validate Project** ← المتوقع: ALL CHECKS PASSED.
4. **IRON FRONT → Build Android APK**.

## بنية المشروع

```
Assets/
  Scenes/         Bootstrap / MainMenu / Game  (كل مشهد = Component واحد)
  Scripts/
    Core/         Bootstrap, GameManager, GameSceneBootstrap, BootProbe,
                  BootstrapCameraFollow, MainMenuBootstrap, EventBus, GameRefs,
                  MapBuilder, Mats, IronFrontInput, ObjectPool,
                  PerformanceMonitor, QualityManager
    Player/       Controller, Camera, Health, Interaction, ProceduralAnimator
    Combat/       WeaponData, WeaponCatalog, WeaponSystem, Projectile, Grenade, FX
    Weapons/      CharacterFactory, WeaponFactory, BuildingFactory, VehicleFactory,
                  NatureScatter
    Inventory/    Inventory, LootItem, Equipment
    Loot/         LootCatalog, LootPickup, LootSpawner
    Vehicles/     VehicleController, VehicleChaseCamera
    Interaction/  Door
    SafeZone/     SafeZone
    BattleRoyale/ MatchManager, CharacterAssembler, Parachute, AirDrop
    AI/           BotController
    Missions/     ChapterManager (60 مرحلة)
    DayNight/     DayNightCycle, NightVision
    Audio/        AudioManager, AudioSynth
    Optimization/ ChunkManager
    UI/           UIFactory, UITheme, UIRoot + 8 شاشات
    Editor/       IronFrontSetup, IronFrontValidator, BuildAndroid
    Multiplayer/  NetworkAbstraction (أوفلاين فقط)
  ScriptableObjects/  أسلحة وعناصر
  Materials/     material presets (Built-in)
  Shaders/       IronFrontVertexLit.shader (نسخة واحدة، Lambert)
  Tests/         EditMode + PlayMode
Packages/        manifest.json (InputSystem 1.14.2 + وحدات Unity فقط — **بلا URP**)
ProjectSettings/ إعدادات Android IL2CPP/ARM64/GLES3، جودة، مشاهد البناء
Documentation/   ARCHITECTURE / BUILD_GUIDE / PERFORMANCE / TEST_REPORT / REPORT
.github/workflows/  build-android.yml
Tools/           validate_project.py
```

## ملاحظات تقنية مهمة (لماذا القرارات الحالية)

| القرار | السبب |
|---|---|
| **Built-in RP، بلا URP** | كل المواد تُبنى وقت التشغيل بشيدرات مدمجة. تحت URP تُتجاهل بصمت → **عالم أسود مع HUD يعمل** (الخطأ الأصلي). URP غير مستخدم في أي سكربت أو أصل، وحذفه يُقلّل زمن تحلّي الحزم في CI. |
| **GLES3 فقط** | Vulkan على Mali-G76 مع IL2CPP يسبب تجمّدًا على بعض الأجهزة. GLES3 أضمن لـ Redmi Note 8 Pro. |
| **targetSdk 36** | Google Play يرفض التطبيقات/التحديثات الجديدة التي تستهدف أقل من API 36 منذ 2026-08-31. Unity 6000.0.46f1+ يدعم 36، و6000.0.38f1+ يدعم صفحات 16 KB الإلزامية. |
| **IL2CPP + ARM64 + OptimizeSize** | Mono + ARM64 يبني armv7 فقط بصمت → `INSTALL_FAILED_NO_MATCHING_ABIS`. OptimizeSize يقلّل زمن البناء وذاكرة APK. |
| **بلا shader pinning** | إضافة shader إلى `m_AlwaysIncludedShaders` تفكّه إلى كل التنويعات (Standard ≈ 10,000) → تجمّد ساعات على عدّاء CI بـ 2 نوى (حدث فعلًا في #26/#30). |
| **كاميرا في `Awake`** | سابقًا كانت الكاميرا تُنشأ داخل coroutine بعد ~0.75 ثانية — شاشة سوداء في أول إطار. الآن `BootstrapCamera` تُنشأ فورًا. |
| **NavMesh في الإطار التالي** | البناء داخل `Awake` كان يسبب تجمّدًا لعدة ثوانٍ. |

## الترخيص

الكود والأصول المولّدة أصلية. لا PUBG ولا أي محتوى محمي بحقوق ملكية.
