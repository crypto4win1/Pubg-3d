# IRON FRONT 3D — دليل البناء عبر GitHub Actions (من الهاتف)

هذا الدليل يشرح كيف تحصل على **APK جاهز للتثبيت** على Redmi Note 8 Pro
**بدون حاسوب**: ترفع المشروع إلى GitHub مرة واحدة، وتترك GitHub يبني اللعبة
تلقائيًا عبر game-ci (Unity داخل Docker مجانًا)، ثم تُنزّل الـ APK من تبويب
Actions.

> ملاحظة صادقة: لم يُجرَّب هذا المشروع على Unity فعليًا بعد (لا يوجد Unity في
> بيئة إنشائه). أول تشغيل على GitHub Actions هو أول تجميع حقيقي للكود — إن
> ظهر خطأ فسيُسمّيه سجل Unity باسم الملف والسطر.

---

## 0. ملخص في 6 خطوات

1. أنشئ حساب Unity مجاني (إن لم يكن لديك) واضبط **كلمة مرور** للحساب.
2. أنشئ مستودعًا على GitHub وارفع ملفات المشروع.
3. أضف سرّين فقط: `UNITY_EMAIL` و `UNITY_PASSWORD`.
4. شغّل workflow: **Actions → Build Android APK → Run workflow**.
5. انتظر 30–90 دقيقة (أول بناء فقط، التالية أسرع من الكاش).
6. نزّل الـ APK من **Artifacts** وثبّته.

---

## 1. حساب Unity وكلمة المرور (خطوة حرجة)

رخص Unity Personal **لم تعد تُفعّل بملف** `Unity_lic.ulf`: Unity أوقفت
التفعيل اليدوي لرخصة Personal، والملف القديم مرتبط بالجهاز الذي أُنشئ عليه،
فيُرفض على خوادم CI برسالة:

```
Machine bindings don't match
```

لذلك التفعيل الصحيح الآن على Unity 6 هو **بحساب Unity نفسه** (بريد + كلمة
مرور) عبر `Unity.Licensing.Client --activate-all --include-personal`.

- أنشئ/افتح حسابك على <https://id.unity.com>.
- إن كنت تدخل بـ Google/Apple ولا تعرف كلمة مرور: اضبط كلمة مرور من
  "Forgot password" في صفحة حساب Unity (هذا لا يلغي ربط Google).
- **أوقف المصادقة الثنائية (2FA)** مؤقتًا أو استخدم حسابًا مخصصًا للـ CI،
  لأن البناء الآلي لا يستطيع إدخال رمز التحقق.
- استخدم كلمة مرور بحروف وأرقام فقط (بدون رموز خاصة) — مشكلة معروفة في game-ci.

> لا تضع بريدك أو كلمة مرورك في أي ملف داخل المشروع. مكانها الوحيد هو
> GitHub Secrets.

### هل أحتاج Unity Serial؟ لا.

الخطة المجانية (Unity Personal) **لا تحتاج** `UNITY_SERIAL` إطلاقًا، ولا
تحتاج ملف `.ulf`. Serial موجود فقط لرخص Plus/Pro المدفوعة. تم التحقق من
المنطق الفعلي داخل game-ci (نسخة cli v0.1.77) ويقرر هكذا:

| ما وضعته في Secrets | الطريقة المختارة |
|---|---|
| `UNITY_EMAIL` + `UNITY_PASSWORD` فقط | ✅ `personal` (ما تحتاجه) |
| خط `UNITY_LICENSE` موجود لكن فارغًا | ✅ يبقى `personal` (السطر الفارغ يُتجاهل) |
| `UNITY_LICENSE` فيه محتوى .ulf | `file` (ويفشل على Personal) |
| `UNITY_SERIAL` + البريد + كلمة السر | `serial` (للمدفوع فقط) |

سكربت البناء عندنا (`BuildAndroid.cs`) وسكربت التفعيل يطلبان فقط:
```
UNITY_EMAIL  = بريد حساب Unity
UNITY_PASSWORD = كلمة مرور الحساب (حروف/أرقام، بلا 2FA)
```

**وحسب رخصة Unity Personal:** كل بناء يستحوذ على "مقعد" ويُعاد تلقائيًا عند
نهاية المهمة، حتى لو فشلت — لهذا لا تشغّل نسختين في نفس الوقت.

---

## 2. إنشاء المستودع ورفع الملفات

1. في تطبيق GitHub على الهاتف: **+ → New repository**.
2. الاسم `iron-pubg-3d`، اجعله **Private** (مستحسن)، ولا تضف README.
3. نزّل `iron-pubg-3d.zip` من هذه المحادثة وفكّ ضغطه بـ ZArchiver.
4. ارفع **كل** محتويات المجلد (بما فيها `.github` و `ProjectSettings` وكل
   ملفات `.meta`) عبر: repo → **Add file → Upload files**.
   - تطبيق الهاتف قد يرفض المجلدات: استخدم Chrome بوضع **Desktop site**.
   - لا تدع الهاتف "ينظف" الملفات المخفية (`.github` ضروري).
5. Commit message: `Initial IRON FRONT 3D project` → **Commit**.

> `.git` غير مضمّن في الـ ZIP (مُنع عمدًا)؛ الرفع على GitHub ينشئ السجل من
> جديد وهذا طبيعي.

---

## 2.1 إن رفعت الـ ZIP كما هو (GitHub لا يفكّ الضغط تلقائيًا)

GitHub يخزّن أي ملف كما رفعته، ولا يفكّ ملفات ZIP. لذلك ترى `iron-pubg-3d.zip`
في المستودع ولن يجد البناء مشروعه. الحل الأسرع من الهاتف — مهمة فك ضغط لمرة
واحدة:

1. في المستودع: **Add file → Create new file**.
2. اسم الملف بالحرف (مع النقاط والشرطات): `.github/workflows/extract.yml`
3. الصق محتوى `Tools/extract-zip-workflow.yml` كاملًا → **Commit changes**.
4. **Actions → Extract project ZIP → Run workflow**.
5. انتظر ~30 ثانية؛ المهمة تفك الـ ZIP في جذر المستودع، تحذف الـ ZIP،
   وتحذف ملف المهمة نفسه، ثم ترفع كل شيء تلقائيًا.
6. حدّث تبويب **Code**: يجب أن ترى `Assets` و `ProjectSettings` و `.github`.

> هذا الملف مرفق داخل المشروع باسم `Tools/extract-zip-workflow.yml` — انسخ
> محتواه فقط، ولا تضعه ضمن `.github/workflows` في نسخة الـ ZIP (وإن وضعته
> فلن يضر: سيحذف نفسه بعد النجاح).

---

## 3. إضافة الأسرار (Secrets)

Repo → **Settings → Secrets and variables → Actions → New repository secret**

| السر | القيمة | مطلوب؟ |
|---|---|---|
| `UNITY_EMAIL` | بريد حساب Unity | ✅ لرخصة Personal |
| `UNITY_PASSWORD` | كلمة مرور الحساب (حروف/أرقام) | ✅ لرخصة Personal |
| `UNITY_SERIAL` | رقم تسلسلي من صفحة الاشتراك | فقط لـ Plus/Pro |

**لا تُضف** `UNITY_LICENSE` على Personal: متغير موجود بقيمة فارغة يجعل
game-ci يختار مسار الملف بدل مسار الحساب فيفشل التفعيل.

---

## 4. تشغيل البناء

1. Repo → **Actions** → **Build Android APK** → **Run workflow** (الفرع `main`).
2. راقب المهام. المدة المتوقعة:
   - أول بناء: **30–90 دقيقة** (تنزيل Unity + استيراد + IL2CPP + ARM64).
   - البناءات التالية: أقل بكثير بفضل كاش `Library` وكاش IL2CPP.
3. عند اللون الأخضر: افتح التشغيل → قسم **Artifacts** → نزّل
   `IRONFRONT3D-apk` (ملف مضغوط داخله `IRONFRONT3D.apk`).
4. فك الضغط على الهاتف، فعّل **تثبيت التطبيقات غير المعروفة** لمدير
   الملفات، ثم ثبّت.

> الـ APK لا يُرفع إلى المستودع أبدًا (`.gitignore` يمنع `*.apk`)، بل يتولد
> داخل Actions فقط. المخرجات محفوظة 30 يومًا.

---

## 5. ماذا يحدث داخل البناء بالضبط؟

```
Checkout → فحص وجود الأسرار (ثوانٍ) → استرجاع الكاش
   → game-ci/unity-builder@v6
        ├─ تفعيل الرخصة عبر حساب Unity (Personal)  ← يُعاد المقعد في النهاية
        ├─ فتح Unity 6000.0.23f1 في صورة Docker للأندرويد
        ├─ تنفيذ: -executeMethod IronFront.Editor.BuildAndroid.Build
        │     ├─ IRON FRONT → Setup Project (URP + إعدادات أندرويد)
        │     ├─ تطبيق وسائط CI (-customBuildPath، versionCode، targetSdk)
        │     ├─ IronFrontValidator (يفشل فورًا قبل 20 دقيقة ضائعة)
        │     ├─ BuildPipeline.BuildPlayer → build/Android/IRONFRONT3D.apk
        │     └─ طباعة "# Build results #" + "Build succeeded!" ثم Exit(0)
        └─ إعادة مقعد الرخصة
   → رفع الـ APK كـ Artifact
```

تفاصيل تقنية مهمة (مثبتة من كود game-ci):

- سكربت البناء **المخصص** لا يحصل تلقائيًا على العلامات التي تتحقق منها
  game-ci (`Build results` / `Build succeeded!`)، لذا نطبعها بأنفسنا وإلا
  يفشل الـ job رغم نجاح البناء.
- خيار `manualExit: true` يمنع تمرير `-quit`، لأن سكربتنا ينهي العملية
  بنفسه بعد الطباعة (`EditorApplication.Exit`).
- نقرأ `-customBuildPath` الذي تمرره game-ci، وإلا لخرج الـ APK خارج
  `build/` ولما وجده الـ upload.

---

## 6. عند فشل البناء: كيف تقرأ الخطأ

1. Actions → التشغيل الأحمر → المهمة `Unity 6 · IL2CPP · ARM64`.
2. ابحث في السجل عن أول `error CS...` (خطأ C#) أو `Build failed`.
3. نزّل Artifact باسم `unity-logs` إن وُجد.
4. أشهر الأسباب:

| العَرَض في السجل | السبب | الحل |
|---|---|---|
| `Missing Unity License File and no Serial` / `serial invalid` | متغير `UNITY_LICENSE` موجود فارغًا أو serial خاطئ | احذف `UNITY_LICENSE`، وأبقِ البريد/كلمة السر |
| `Machine bindings don't match` | محاولة استخدام ملف .ulf لرخصة Personal | احذف الملف؛ استخدم الحساب |
| `2FA` / `challenge` | المصادقة الثنائية مفعّلة | أوقفها أو استخدم حساب CI مخصص |
| `No free seats` | مقعد Personal عالق من تشغيل سابق | انتظر ~15 دقيقة أو شغّل مهمة الإرجاع |
| `error CS....` | خطأ تجميع في الكود | اسم الملف والسطر مذكوران؛ صحّحهما وأعد التشغيل |
| `Failed to resolve the latest game-ci CLI release: GitHub API returned 403` | خوادم GitHub تشترك في حد معدل API، فيفشل حلّ "latest" قبل بدء البناء | مثبَّت الآن `cliVersion: v0.1.77` في الـ workflow — لا حاجة لأي إجراء. لو ظهر مستقبلًا: حدّث الرقم إلى أحدث إصدار من github.com/game-ci/cli/releases |
| `Unity rejected the account credentials, or wants a second factor` | 2FA مفعّل على حساب Unity، أو كلمة المرور فيها رموز | أوقف 2FA من id.unity.com، واضبط كلمة مرور بحروف وأرقام فقط، وحدّث سر `UNITY_PASSWORD` |
| `ProjectSettings/ProjectVersion.txt not found` أو `projectPath` غير صحيح | رفعت مجلد `iron-pubg-3d` كاملًا داخل المستودع بدل محتوياته | إما انقل المحتويات إلى جذر المستودع، أو أضف في `build-android.yml` تحت `with:` السطر: `projectPath: iron-pubg-3d` |
| تبويب Actions لا يُظهر **Build Android APK** | مجلد `.github/workflows` لم يُرفع (الهاتف يتجاهل المجلدات المخفية) | أضف الملف يدويًا: **Add file → Create new file** واسمه `.github/workflows/build-android.yml` ثم الصق محتواه |
| `Exceeded the 240 minute timeout` | أول استيراد بطيء | أعد التشغيل — الكاش يجعل الثاني أسرع |

---

## 7. على حاسوب مع Unity (اختياري، نفس المشروع)

1. تثبيت Unity Hub → Unity **6000.0.23f1** + **Android Build Support**
   (SDK/NDK/OpenJDK).
2. فتح مجلد المشروع.
3. قائمة **IRON FRONT → Setup Project (First Run)**.
4. **IRON FRONT → Build All Scenes** (يعيد توليد المشاهد الثلاثة).
5. **IRON FRONT → Validate Project** → يجب `ALL CHECKS PASSED`.
6. **IRON FRONT → Build Android APK** → الناتج `Build/IRONFRONT3D.apk`.
   أو **File → Build Settings → Android → Build**.

قبل أول بناء محلي شغّل أيضًا:

```bash
python3 Tools/validate_project.py   # 31 فحصًا هيكليًا بدون Unity
```

---

## 8. أرقام متوقعة

| العنصر | القيمة |
|---|---|
| إصدار Unity | `6000.0.23f1` (مثبت في `ProjectSettings/ProjectVersion.txt`) |
| صورة game-ci | `unityci/editor:ubuntu-6000.0.23f1-android-4.0.0` |
| الحزمة | `com.ironfront.br3d` |
| الإصدار / versionCode | `1.0.0` / `1` |
| المعمارية | ARM64 فقط (يكفي Redmi Note 8 Pro) |
| minSdk / targetSdk | 24 / 34 |
| حجم APK متوقع | 60–120 MB (IL2CPP + URP) |
| حد Actions المجاني | 2000 دقيقة/شهر للـ Private — كل بناء ~1–2 ساعة، خذ ذلك في الحسبان |
| مدة الاحتفاظ بالـ Artifact | 30 يومًا |
