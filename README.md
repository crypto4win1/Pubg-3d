# IRON FRONT 3D — لعبة Battle Royale ثلاثية الأبعاد (Unity 6 URP)

لعبة Battle Royale احترافية بهوية بصرية أصلية، مستوحاة من **نمط اللعب** في ألعاب
الباتل رويال، وبلا أي أصول أو شعارات من PUBG أو غيرها.
الهدف: **Android — Redmi Note 8 Pro (Helio G90T / Mali-G76 / 6GB) — 30 FPS**.

> ⚠️ **حالة صادقة للمشروع:** الكود كامل (70 ملف C#، ~7,100 سطر) ومُتحقَّق منه
> بنيويًا (مشاهد YAML، GUIDs، إعدادات Android) عبر `Tools/validate_project.py`.
> **لم يُبنَ APK هنا** لأن بيئة العمل لا تحتوي Unity ولا مترجم C#، ولم يُجرَّب على
> جهاز. خطوات البناء من الموبايل عبر GitHub Actions موجودة في
> `Documentation/BUILD_GUIDE.md`. التفاصيل الكاملة في
> `Documentation/REPORT.md`.

---

## المحتويات السريعة

| ملف | الغرض |
|---|---|
| `Assets/Scenes/{Bootstrap,MainMenu,Game}.unity` | 3 مشاهد صغيرة، كل واحد يحتوي Component واحد يبني كل شيء وقت التشغيل |
| `Assets/Scripts/**` | 65 سكربت لعب/واجهة/محرر في 19 وحدة |
| `Assets/Tests/**` | 5 ملفات اختبار (EditMode + PlayMode) — لم تُنفَّذ بعد (تحتاج Unity) |
| `Assets/ScriptableObjects/**` | 19 أصل (6 أسلحة + 13 عنصر) بقيم حقيقية |
| `.github/workflows/build-android.yml` | بناء APK على GitHub Actions (Unity 6 + IL2CPP + ARM64) |
| `Tools/validate_project.py` | تحقق كامل بدون Unity — يعمل الآن بنتيجة PASS |
| `Prototype/index.html` | نموذج قواعد اللعبة في المتصفح (يعمل على الموبايل) لاختبار الأنظمة قبل الـAPK |
| `Documentation/*` | معمارية، بناء، تراخيص، أداء، تقرير اختبار، تقرير نهائي |

## ما تم تنفيذه فعليًا

- **خريطة 2400×1600م** بخمس مناطق (City / Military Base / Forest / Desert /
  Bridge) + 6 طرق + مبانٍ مجوّفة بأبواب حقيقية على مفصلات + أبراج مراقبة +
  كثبان صحراوية + نهر وجسر مسلّح + حدود خريطة.
- **50 مقاتلًا** (لاعب + 49 بوت) قابل للضبط 2–50، أوضاع **SOLO / DUO / SQUAD**
  (فرق بوتات أوفلاين)، هبوط بالمظلة من طائرة نقل، **4 صناديق إمداد جوية**.
- **منطقة آمنة بـ 7 مراحل** (انتظار → تقليص → ضرر خارجها) مُقيَّدة بحدود الخريطة.
- **أسلحة 6 أنواع** (AR/SMG/Sniper/Shotgun/Pistol/LMG) لقطة أو Hitscan، ارتداد
  وانتشار وتراجع ضرر بالمسافة، قنابل يدوية، وذخيرة.
- **غنائم ومخزون** بسعة حقيقية (200 وحدة)، خوذ ودروع بتخفيض ضرر، حقائب، علاج.
- **مركبات** (سيدان/شاحنة عسكرية/باغي) بجلوس/قيادة/خروج وكاميرا مطاردة.
- **بوتات بذكاء فعلي**: Loot → Roam → Engage → Retreat، رؤية/سمع، فرار من
  المنطقة الخطرة، تحديث متدرج (قريب 10Hz / بعيد 4Hz)، 3 مستويات صعوبة.
- **ليل/نهار** (دورة 10 دقائق تبدأ 17:30) + **رؤية ليلية** خضراء.
- **3 فصول × 20 مرحلة = 60 مرحلة** مع أهداف متغيّرة (قتل/بقاء/غنائم/ترتيب)
  ومكافآت XP وفكّ قفل تدريجي + حفظ JSON مع نسخة احتياطية.
- **واجهات كاملة تُبنى بالكود**: قائمة رئيسية (أوضاع + اختيار مرحلة + إعدادات)،
  HUD (صحة/ذخيرة/عدد أحياء/Feed/بوصلة/FPS)، تحكم لمسي كامل (عصا + تشغيل +
  تصويب Toggle)، خريطة، مخزون، إيقاف، نتائج.
- **أداء موجه للموبايل**: مواد بلوحة ألوان مشتركة (SRP Batcher)، نباتات مجمّعة
  تحت 3 جذور لمشاركة Static Batching، Streaming للأشياء البعيدة على 2Hz،
  Object Pooling، 3 مستويات جودة مع تخفيض تلقائي عند FPS < 24، هدف 30 FPS.

## ما لم يتم (بأسباب حقيقية)

| العنصر | السبب |
|---|---|
| **APK مبني** | لا يوجد Unity ولا Android SDK في بيئة العمل. يُبنى عبر GitHub Actions |
| **مستودع GitHub + رابط** | البيئة بلا صلاحية GitHub. خطوات الإنشاء من الموبايل في BUILD_GUIDE |
| **قياس FPS/ذاكرة على الجهاز** | لا يوجد جهاز موصول. يوجد عدّاد FPS داخل اللعبة للقياس عند أول تشغيل |
| **تشغيل اختبارات Unity** | تحتاج Unity Editor |
| **ملاعب أونلاين حقيقية** | يوجد `INetworkTransport` فقط، والمنفّذ `OfflineNetwork` (أوفلاين). لا يُدّعى غير ذلك |
| **أصول Asset Store** | لم تُستورد شيئًا؛ كل شيء أصلي/مولّد بالكود. البدائل المدفوعة الاختيارية موثّقة في `ASSET_LICENSES.md` |

## التشغيل السريع

### أ) بدون Unity — جرّب القواعد الآن
افتح `Prototype/index.html` في متصفح الموبايل. ستجد أنظمة المنطقة والغنائم
والأسلحة والمراحل تعمل بنفس قيم C#.

### ب) بناء APK من الموبايل (بدون PC)
1. أنشئ مستودع `iron-pubg-3d` على GitHub من تطبيق الموبايل.
2. ارفع المشروع مرة واحدة (ZIP مُستخرج → Upload files).
3. أضف سرّين فقط: `UNITY_EMAIL` + `UNITY_PASSWORD` في Settings → Secrets
   (رخصة Unity Personal تُفعّل بالحساب، لا بملف .ulf؛ التفصيل في BUILD_GUIDE).
4. Actions → **Build Android APK** → Run → نزّل الـArtifact → ثبّت اللعبة.

التفاصيل خطوة بخطوة: `Documentation/BUILD_GUIDE.md`.

### ج) في Unity (إن توفر جهاز لاحقًا)
1. Unity Hub → Unity **6000.0.23f1** (+ Android Build Support).
2. افتح المجلد → **IRON FRONT → Setup Project (First Run)**.
3. **IRON FRONT → Validate Project** ← المتوقع: ALL CHECKS PASSED.
4. **IRON FRONT → Build Android APK** أو File → Build Settings.

## بنية المشروع

```
Assets/
  Scenes/         Bootstrap / MainMenu / Game  (كل مشهد = Component واحد)
  Scripts/
    Core/         Bootstrap, GameManager, GameSceneBootstrap, MainMenuBootstrap,
                  EventBus, GameRefs, MapBuilder, Mats, IronFrontInput,
                  ObjectPool, PerformanceMonitor, QualityManager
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
  ScriptableObjects/  Weapons(6) / Items(13)
  Materials/     20 material presets (URP Lit)
  Tests/         EditMode(4 ملفات) + PlayMode(1)
  Settings/      يُنشأ URP asset هنا عند أول Setup
Packages/        manifest.json (URP 17.0.3، Input 1.12، TMP، Test Framework)
ProjectSettings/ إعدادات Android IL2CPP/ARM64/Vulkan، جودة، مشاهد البناء
Documentation/   ARCHITECTURE / BUILD_GUIDE / ASSET_LICENSES / PERFORMANCE /
                 TEST_REPORT / REPORT
.github/workflows/  build-android.yml + validate.yml
Tools/           validate_project.py
Prototype/       index.html (نموذج قواعد في المتصفح)
```

## الترخيص

الكود والأصول المولّدة أصلية. لا PUBG ولا أي محتوى محمي بحقوق ملكية.
راجع `Documentation/ASSET_LICENSES.md` لأي إضافة مستقبلية.
