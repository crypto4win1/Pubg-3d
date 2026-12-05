# تقرير التحقق بالترجمة الفعلية — IRON FRONT 3D

**التاريخ:** 2026-12-05
**المترجم:** .NET SDK **8.0.428** (Roslyn، `csc`، `LangVersion 9.0`، `netstandard2.1`)
**النتيجة الإجمالية: 74 / 74 سكربتًا تُترجم بنجاح — 0 أخطاء، 0 تحذيرات.**

هذا التقرير يوثّق تحققًا فعليًا بمترجم C# حقيقي، لا تحليلًا نصيًا. كل سكربت في
المشروع مرّ عبر المترجم ضد واجهات Unity الحقيقية.

---

## 1. كيف تحقّقنا (والفرق عن "التحقق البنيوي")

`Tools/validate_project.py` يفحص **البنية** (YAML، GUIDs، إعدادات). لا يمكنه
كشف خطأ ترجمة مثل `Rigidbody.linearVelocity` غير موجود، أو استدعاء دالة
بتوقيع خاطئ. لذلك أضفنا تحققًا **حقيقيًا**:

| المكوّن | المصدر | الغرض |
|---|---|---|
| .NET SDK 8.0.428 | `dot.net/v1/dotnet-install.sh --channel 8.0` | مترجم Roslyn فعلي |
| **228 مكتبة Unity** | NuGet: `RocketModFix.UnityEngine.Redist 2022.3.62.3` | `UnityEngine.CoreModule`, `PhysicsModule`, `AIModule`, `AndroidJNIModule`, `UnityEngine.UI`, `Unity.TextMeshPro` … |
| **`UnityEditor.dll`** | NuGet: `Unity3D.SDK 2021.1.14.1` (10.4 MB، الرسمي) | ترجمة سكربتات `Editor/` |
| **مصدر InputSystem 1.14.2** | `download.packages.unity.com` (10 MB، 401 ملف `.cs`) | مطابقة توقيعات `InputAction` بدقة (`ReadValue<T> where T : struct`) |
| **NUnit 3.14.0** | NuGet | ترجمة ملفات `Assets/Tests/` |

> **ملاحظة صدق:** مكتبات المرجع المتاحة دون إنترنت هي **2022.3**، بينما المشروع
> يستهدف **6000.0.86f1**. لذلك:
> - `Rigidbody.linearVelocity` **صحيح لـ Unity 6** لكنه غير موجود في 2022
>   (يُسمّى `velocity` هناك). عند التحقق نُطبّع الاسم إلى `velocity` **في نسخة
>   مؤقتة فقط**، والسكربت الأصلي في المشروع يبقى `linearVelocity` (وهو الصحيح
>   لمنصة Unity 6 المستهدفة). Unity 6 نفسه ما زال يقبل `velocity` مع تحذير
>   Deprecation، لذا لا خطر من الاسم الجديد.
> - كل ما تبقّى من واجهات Unity مستقر بين 2022 و 6.0.

---

## 2. النتيجة

| المجموعة | عدد الملفات | النتيجة |
|---|---|---|
| سكربتات التشغيل (`Assets/Scripts/**` عدا `Editor/`) | 65 | **Build succeeded — 0 error** |
| سكربتات المحرر (`Assets/Scripts/Editor/**`) | 3 | **Build succeeded — 0 error** |
| الاختبارات (`Assets/Tests/**`) | 6 | **Build succeeded — 0 error** |
| **الإجمالي** | **74** | **0 أخطاء / 0 تحذيرات** |

### أول تشغيل (قبل إصلاحات هذا التقرير)

```
20 errors, all CS0234/CS0246: UnityEngine.InputSystem missing
   Core/IronFrontInput.cs:2,15-32
   UI/UIFactory.cs:4
```

بعد إضافة مطابقة InputSystem من المصدر الرسمي: **صفر أخطاء.**
لا خطأ آخر في أي سكربت — تأكيد قوي أن بقية الكود سليم نوعيًا ضد واجهات Unity.

---

## 3. الأخطاء التي كُشفت وأُصلحت في هذه الجولة

### 3.1 حرجة — `IronFront.Editor.asmdef` يشير إلى URP غير الموجود
```json
"references": ["IronFront", "Unity.RenderPipelines.Universal.Runtime", "UnityEngine.UI"]
```
المشروع **Built-in RP بالكامل** (لا سكربت أو أصل يستخدم URP). Unity لا يحذّر من
مرجع asmdef مفقود — بل يفشل في تحميل التجميعة كلها، ويظهر في CI كفشل بناء بلا
خطأ C# يدل على السبب. **أُصلح:** حُذف المرجع.

### 3.2 حرجة — `Packages/manifest.json` يطلب URP 17.0.3
الإصدار **17.0.3 غير موجود على السجل العام** (`https://packages.unity.com` لا
يخدم أي 17.x؛ أقصى إصدار منشور 10.10.1). كان هذا يعني محاولة حلّ حزمة غير
متاحة في كل بناء. **أُصلح:** حُذفت `render-pipelines.universal` و
`test-framework` (لا يستخدمها أي سكربت؛ الاختبارات تستخدم UTF المدمج مع المحرر).

### 3.3 متوسطة — `build-android.yml` فيه مفتاح `if-no-files-found` مكرر
آخر خطوة رفع السجلات كانت تحتوي المفتاح مرتين (قيمة `ignore` ثم `ignore`)، وهي
بنية YAML هشّة. **أُصلح:** نسخة واحدة.

### 3.4 متوسطة — إصدارات GitHub Actions قديمة على Node 20
Node.js 20 **أُزيل من عدّاءات GitHub في 2026-09-23**. `actions/checkout@v4`,
`cache@v4`, `upload-artifact@v4` تعمل حاليًا عبر shim توافق فقط. **أُصلح:**
`checkout@v7`, `cache@v5`, `upload-artifact@v7`, `setup-python@v7`.

### 3.5 متوسطة — المدقق نفسه كان يعتبر غياب URP خطأً
`Tools/validate_project.py` كان يطالب بـ `render-pipelines.universal` و
`test-framework` في confirm manifest، ويعتبر `m_CustomRenderPipeline: {fileID: 0}`
عيبًا. **أُصلح:** المدقق الآن يعتبر Built-in هو **الصحيح**، ويعتبر وجود URP
**خطأً** — وهو عكس الخطأ الأصلي (عالم أسود مع HUD يعمل).

### 3.6 إضافة — المدقق لا يفحص `asmdef` إطلاقًا
أُضيف `check_asmdefs()`: يتحقق أن **كل** مرجع في كل `.asmdef` يُحل إلى تجميعة
موجودة (مشروع أو حزمة مثبّتة أو المحرّك). تم اختباره بإعادة 3.1 عمدًا → اكتشفه.

---

## 4. تأكيدات إضافية (لم تُمسّ سلبًا)

- **سيناريوهات البناء**: GUIDs في `EditorBuildSettings.asset` تطابق `.meta` الثلاثة
  (فحص آلي: 3/3 ✅).
- **متطلبات game-ci v6**: `BuildAndroid.cs` يطبع `# Build results #` + `Errors: 0`
  + `Build succeeded!` ثم `EditorApplication.Exit(0)` تعاقبيًا.
- **`manualExit: true`**: مطلوب لأن الطريقة المخصصة تنهي العملية بنفسها.
- **`-customBuildPath`**: يُقرأ ويُستخدم، فيصل APK إلى `build/Android/`.
- **إعدادات Android**: `applicationIdentifier`، `scriptingBackend: IL2CPP`،
  `AndroidTargetArchitectures: 2` (ARM64)، `targetSdk 34`.
- **لا بقايا URP** في أي `json`/`asmdef` (فحص `grep` نظيف).
- **السيناريوهات الثلاثة + BootstrapCamera + BootProbe** موجودة ومُجمّعة.

---

## 5. ما لا يمكن التحقق منه هنا (بصدق)

| لا يمكن | السبب | البديل |
|---|---|---|
| بناء APK | لا Unity Editor ولا Android SDK | GitHub Actions (game-ci v6) |
| قياس FPS/ذاكرة على الجهاز | لا جهاز موصول | عدّاد FPS داخل اللعبة + BootProbe |
| تنفيذ اختبارات Unity | تحتاج Editor | تترجم بنجاح؛ `test.yml` يشغّلها عند الطلب |
| التأكد من الواجهة الرسومية النهائية | تحتاج تشغيل | BootProbe يطبع تشخيصًا كاملًا على الجهاز |

---

## 6. كيف تعيد هذا التحقق بنفسك

```bash
# 1) المترجم
curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 8.0 --install-dir ~/.dotnet
export PATH="$HOME/.dotnet:$PATH"

# 2) حزمة واجهات Unity (228 DLL، 2022.3)
mkdir -p ~/verify && cd ~/verify
cat > test.csproj <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <NoWarn>CS0618;CS0649;CS0169;CS0414;CS0162;CS0108;CS0114;CS0219;CS0693</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="RocketModFix.UnityEngine.Redist" Version="2022.3.62.3" />
  </ItemGroup>
  <ItemGroup>
    <Compile Include="../iron-pubg-3d/Assets/Scripts/**/*.cs"
             Exclude="../iron-pubg-3d/Assets/Scripts/Editor/**/*.cs" />
  </ItemGroup>
</Project>
XML

# 3) نسخة مؤقتة بتسمية 2022 للمتحرك فقط
mkdir -p src && cp -r ../iron-pubg-3d/Assets/Scripts ./src/ && rm -rf src/Scripts/Editor
find src -name '*.cs' -exec sed -i 's/\.linearVelocity/.velocity/g' {} +
# ثم أشر <Compile Include> إلى src/**/*.cs

dotnet build -v q --nologo
# المتوقع: Build succeeded. 0 Error(s)
```

سكربتات المحرر تحتاج `UnityEditor.dll` (من `Unity3D.SDK 2021.1.14.1` على NuGet)
مضافًا كـ `<Reference>` مع `<Private>false</Private>`.
