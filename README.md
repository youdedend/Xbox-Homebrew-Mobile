# 🎮 XB Homebrew Vault — نسخة الأندرويد

<div dir="rtl">

**نسخة أندرويد كاملة وشاملة** من برنامج [XB Homebrew Vault](https://github.com/marcelofrau/xb-homebrew-vault) — أداة إدارة برامج Xbox في وضع المطوّر (Dev Mode) بدون كابل USB: تتصفّح الكتالوج، تثبّت الحزم، تدير الملفات، وتشخّص الجهاز من هاتفك.

| | |
|---|---|
| 📦 الحزمة | `io.github.marcelofrau.xbvault` |
| 📱 أقل إصدار مدعوم | Android 6.0 (API 23) |
| 🧱 التقنية | .NET 10 + Avalonia 12 + Android SDK 36 |
| 🔐 الخصوصية | بدون حسابات، بدون تتبّع، بدون سحابة |
| 📄 الترخيص | GPL-3.0 (انظر [الإسناد](ATTRIBUTION.md)) |

</div>

---

## 📑 المحتويات

- [✨ المميزات](#-المميزات)
- [🆕 ما الذي تضيفه نسخة الأندرويد](#-ما-الذي-تضيفه-نسخة-الأندرويد)
- [🧰 المتطلبات](#-المتطلبات)
- [🔨 البناء](#-البناء)
- [📲 التثبيت على الجهاز](#-التثبيت-على-الجهاز)
- [📥 الحفظ التلقائي في مجلد التنزيلات](#-الحفظ-التلقائي-في-مجلد-التنزيلات)
- [🎮 الاتصال بالـ Xbox](#-الاتصال-بـ-xbox)
- [🧭 دليل الاستخدام](#-دليل-الاستخدام)
- [🔗 الروابط العميقة ومشاركة الملفات](#-الروابط-العميقة-ومشاركة-الملفات)
- [🗂️ بنية المشروع](#-بنية-المشروع)
- [🆚 الفرق عن نسخة سطح المكتب](#-الفرق-عن-نسخة-سطح-المكتب)
- [🔒 الأمان والخصوصية](#-الأمان-والخصوصية)
- [🛠️ حل المشاكل](#-حل-المشاكل)
- [📄 الترخيص والإسناد](#-الترخيص-والإسناد)

---

## ✨ المميزات

<div dir="rtl">

| الميزة | الوصف |
|---|---|
| 🔍 **تصفّح الكتالوج** | كامل كتالوج Emulation Revival — محاكيات، تطبيقات، أدوات، مع البحث والتصفية حسب الفئة والتوافق |
| 📦 **تثبيت بضغطة** | تنزيل تلقائي، حلّ التبعيات، ورفع لاسلكي إلى الـ Xbox |
| ⬇️ **معالج التثبيت المخصّص** | تثبيت `.appx` / `.msix` / `.zip` من ملفات الجهاز أو من رابط — مع تحليل الحزمة وفحص التبعيات |
| 📁 **مستكشف الملفات** | تصفّح ملفات الـ Xbox عبر SSH/SFTP، رفع، تنزيل، حذف، وإنشاء مجلدات |
| 🛠️ **أدوات المطوّر** | لقطة شاشة، معلومات النظام، مدير العمليات، معلومات الشبكة، ومخطط حيّ لوحدة المعالج/الذاكرة |
| 🔗 **QR Connect** | مشاركة إعدادات الاتصال كـ QR واستقبالها من جهاز آخر |
| 🔬 **XRay / Inspector** | بثّ سجلات Xbox مباشرة مع REPL عبر TCP |
| 📋 **سجل النشاط** | سجل كامل داخل التطبيق مع نسخ ومشاركة |
| 🔔 **إشعارات النظام** | نتائج التثبيت والأخطاء تصل إلى شريط الإشعارات حتى والخلفية مفعّلة |
| 🚀 **خدمة أمامية** | التثبيتات الطويلة تستمر أثناء خروج التطبيق من الشاشة |
| 📤 **مشاركة الملفات** | افتح ملف `.appx` من مدير الملفات أو المتصفح وثبّته مباشرة |
| 🔗 **روابط عميقة** | `xbvault://connect?address=…&port=…` للاتصال السريع |
| 🌙 **واجهة Blades** | مظهر داكن مستوحى من Xbox 360 مع لمسات خضراء |
| 🔐 **بيانات آمنة** | كلمة المرور مشفّرة محليًا — لا حساب ولا تتبّع ولا سحابة |

</div>

---

## 🆕 ما الذي تضيفه نسخة الأندرويد

<div dir="rtl">

النسخة المبنية على المشروع الأصلي تضيف طبقة أندرويد أصلية كاملة:

| الإضافة | التفاصيل |
|---|---|
| **مسارات خاصة بالمنصة** (`AppPaths`) | كان الكود يعتمد على `Environment.SpecialFolder` الذي يُرجع نصًا فارغًا على أندرويد، فتتحوّل كل المسارات إلى مسارات نسبية وتُعطَّل الحفظ. الآن تُستخدم مجلدات التطبيق الخاصة (`files/` و`cache/`) للإعدادات والسجلات والذاكرة المؤقتة. |
| **منتقي ملفات SAF** | منتقي «فتح مستند» الأصلي من أندرويد — اختيار `.appx` من الهاتف فعليًا (المتصفح/المستكشف/التخزين السحابي)، مع نسخ الملف إلى ذاكرة التطبيق. |
| **حفظ تلقائي في Downloads** | كل ما يُحفظ — المُنزّلات من مستكشف الملفات، لقطات الشاشة، ونسخ السجلات — يُخزَّن تلقائيًا في `Downloads/XB Homebrew Vault/` بلا أي نافذة حوار. |
| **مفتاح توقيع ثابت** | مفتاح توقيع واحد مرفق بالمستودع (`signing/`) — كل نسخة تُحدَّث فوق النسخة السابقة بدون حذف وإعادة تثبيت. |
| **إشعارات النظام** | قناتان: *Installations* و*Notifications* — تصل نتائج التثبيت والأخطاء إلى شريط الإشعارات. |
| **خدمة أمامية (Foreground Service)** | يمنع أندرويد من قتل العملية أثناء تنزيل حزمة كبيرة أو رفع ملفات، ويعرض تقدّمًا حيًّا. |
| **مشاركة الملفات (Share Target)** | استقبال `.appx`/`.msix`/`.zip` من أي تطبيق ومتابعة التثبيت مباشرة. |
| **روابط عميقة** | `xbvault://connect?address=192.168.1.10&port=11443` يفتح شاشة الاتصال مع العنوان جاهزًا. |
| **الشاشة أثناء التثبيت** | إبقاء الشاشة مضاءة أثناء التثبيت/الرفع ومنع الدخول في وضع السكون. |
| **متابعة التقدّم** | ربط `BrowseViewModel` بخدمة النظام لعرض نسبة التقدّم لحظيًا. |

</div>

التفاصيل التقنية الكاملة في [`docs/android/10-port-notes.md`](docs/android/10-port-notes.md).

---

## 🧰 المتطلبات

<div dir="rtl">

لبناء الحزمة (APK):

| الأداة | الإصدار | ملاحظات |
|---|---|---|
| .NET SDK | **10.0.x** | مع حزمة العمل `android` (تأتي مع الـ SDK) |
| JDK | **21** | `JAVA_HOME` يجب أن يشير إليه |
| Android SDK | API **36** + Build-Tools **36.0.0** | `ANDROID_HOME` أو `ANDROID_SDK_ROOT` |
| Android NDK | *مطلوب فقط للبناء* | على لينكس قد يلزم `build-essential` |

> **ملاحظة:** لا تحتاج إلى أي حساب أو مفتاح توقيع خارجي لبناء نسخة تتصفّحها بنفسك — المشروع يتضمّن مفتاح توقيع ثابتًا في `signing/`، فيمكن تحديث أي نسخة مثبّتة فوقها مباشرة. التفاصيل في [`signing/README.md`](signing/README.md).

لتشغيل التطبيق على الجهاز: Android 6.0 أو أحدث، وجهاز Xbox في وضع المطوّر على نفس الشبكة.

</div>

---

## 🔨 البناء

<details open>
<summary><b>لينكس / macOS</b></summary>

```bash
git clone https://github.com/youdedend/Xbox-Homebrew-Mobile.git
cd Xbox-Homebrew-Mobile

export JAVA_HOME=/path/to/jdk-21
export ANDROID_HOME=$HOME/Android/Sdk

# بناء حزمة للأجهزة الحقيقية (arm64)
./build/build-android.sh --arch arm64 --config Release

# أو لل模拟ي (x64) أو للاثنين
./build/build-android.sh --arch both
```

الناتج في `build/dist/XBVault-Release-android-arm64.apk`.
</details>

<details>
<summary><b>ويندوز (PowerShell)</b></summary>

```powershell
git clone https://github.com/youdedend/Xbox-Homebrew-Mobile.git
cd Xbox-Homebrew-Mobile

# JDK 21 + Android SDK يجب أن يكونا مثبّتين (يتعرّف عليهما السكربت تلقائيًا)
.\build\build-android.ps1 -Arch arm64 -Config Release
```

الناتج في `build\dist\XBVault-Release-android-arm64.apk`.
</details>

<details>
<summary><b>توقيع الحزمة</b></summary>

تُوقَّع كل الحزم تلقائيًا بالمفتاح الثابت الموجود في المستودع:

```
signing/xbvault-release.p12   ← Keystore بصيغة PKCS#12 (الاسم المستعار: xbvault)
signing/keystore.properties   ← كلمة السر والاسم المستعار وبصمة الشهادة
```

يعني هذا أن الحزمة المبنيّة محليًا تُحدِّث النسخة المنشورة بدل أن تطلب حذفها وإعادة تثبيتها.
لاستخدام مفتاح آخر:

```bash
export XBVault_KEYSTORE=/path/to/release.keystore
export XBVault_KEYSTORE_PASSWORD=••••••
export XBVault_KEY_ALIAS=xbvault
export XBVault_KEY_PASSWORD=••••••

./build/build-android.sh --arch arm64 --config Release
```

> المفتاح داخل المستودع **ليس سرًّا**: هو يضمن هوية التطبيق (التحديث فوق نسخة مثبّتة)،
> لكنه لا يثبت مصدر الحزمة. التفاصيل في [`signing/README.md`](signing/README.md).
</details>

<details>
<summary><b>أوامر مفيدة</b></summary>

```bash
# بناء + تثبيت + تشغيل على جهاز متصل
./build/run-android.sh --arch arm64

# متابعة السجلات
adb logcat --regex=XBVault

# فحص صياغة كل ملفات C#
python3 tools/cs-syntax-check.py .
```
</details>

---

## 📲 التثبيت على الجهاز

<div dir="rtl">

1. **انسخ الـ APK** إلى هاتفك (أو ثبّته مباشرة عبر `adb install -r build/dist/*.apk`).
2. عند أول فتح، فعّل **«تثبيت التطبيقات غير المعروفة»** لتطبيق مدير الملفات.
3. افتح الـ APK وثبّته.
4. عند تشغيل التطبيق لأول مرة سيطلب إذن **الإشعارات** (Android 13+) — امنحه إن أردت متابعة التثبيت من شريط الإشعارات.

> **تحديث نسخة `v2.1.0`:** كانت النسخة الأولى موقَّعة بمفتاح مؤقّت، لذلك لا يستطيع أندرويد
> تثبيت `v2.2.0` فوقها. احذف النسخة القديمة مرة واحدة (`Settings → Apps → XB Homebrew Vault → Uninstall`)،
> ثم ثبّت الجديدة. بعد ذلك تُحدَّث كل النسخ فوق بعضها مباشرة لأن المفتاح صار ثابتًا.

</div>

---

## 📥 الحفظ التلقائي في مجلد التنزيلات

<div dir="rtl">

كل عملية حفظ في التطبيق تنتهي تلقائيًا داخل مجلد باسم البرنامج داخل **Downloads** —
بلا نافذة اختيار ولا تأكيد:

| ما تحفظه | أين يذهب |
|---|---|
| تنزيل ملف من مستكشف ملفات الـ Xbox | `Downloads/XB Homebrew Vault/<اسم الملف>` |
| تنزيل مجلد كامل (يُضغط في ملف `.zip`) | `Downloads/XB Homebrew Vault/<المجلد>.zip` |
| لقطة الشاشة | `Downloads/XB Homebrew Vault/screenshot_<التاريخ>.png` |
| تصدير السجلات | `Downloads/XB Homebrew Vault/xbvault-logs-<التاريخ>.zip` |

بعد الحفظ يظهر إشعار قصير داخل التطبيق باسم الملف، وتظهر الملفات في مدير الملفات
تحت **Download → XB Homebrew Vault**. إذا وُجد ملف بنفس الاسم يُضاف رقم تلقائي
(`package (1).appx`) حتى لا يُفقد شيء.

</div>

---

## 🎮 الاتصال بالـ Xbox

<div dir="rtl">

1. على الـ Xbox: **Settings → System → Developer options** (أو «Game Mode» حسب الإصدار) ثم **Dev Mode Homebrew**.
2. افتح **Device Portal** من متصفح الحاسب أو من تطبيق المتصفح على الهاتف، واقرأ عنوان الـ IP (مثال `192.168.1.10`).
3. في التطبيق افتح **معالج الإعداد** (يظهر تلقائيًا عند أول تشغيل) وأدخل:
   - **العنوان**: IP الجهاز
   - **المنفذ**: `11443` افتراضيًا
   - **اسم المستخدم**: كلمة المرور التي أرسلتها لك إدارة Xbox (كلمة مرور Device Portal)
4. اضغط **اتصال** — ستظهر سجلات الاتصال مباشرة على الشاشة.

> **نصيحة:** يمكنك تسريع ذلك عبر QR: افتح إعدادات الاتصال في التطبيق وشارك رمز QR مع هاتفك.

</div>

---

## 🧭 دليل الاستخدام

<div dir="rtl">

الشاشة الرئيسية مكوّنة من أربعة تبويبات:

| التبويب | المحتوى |
|---|---|
| **Browse** | كتالوج Emulation Revival مع بحث فوري، تصفية بالفئة، وبطاقات الأغلفة. اضغط البطاقة لعرض التفاصيل والنسخة والتوافق ثم **تثبيت**. |
| **Installed** | الحزم المثبتة على الـ Xbox: الإصدار، التوافق، تحديثات متاحة، وإجراءات (تحديث / إعادة تثبيت / إزالة). |
| **Tools** | لقطة الشاشة، معلومات النظام، العمليات، الشبكة، الأداء، أدوات USB (ويندوز فقط)، وLoopback. |
| **Files** | مستكشف ملفات الـ Xbox عبر SSH: تنقّل، رفع، تنزيل، حذف، مجلدات جديدة. |

أماكن أخرى في التطبيق:

- **≡ (الhamburger)** → الإعدادات، الإشعارات، الوظائف الخلفية، السجلات، عن التطبيق.
- **زر الرجوع** يقفل النافذة الحالية أو يرجعك للتبويب السابق.

</div>

---

## 🔗 الروابط العميقة ومشاركة الملفات

<div dir="rtl">

### رابط عميق للاتصال

```bash
adb shell am start -a android.intent.action.VIEW \
  -d "xbvault://connect?address=192.168.1.10&port=11443" \
  io.github.marcelofrau.xbvault
```

يفتح التطبيق ويملأ العنوان والمنفذ تلقائيًا ثم يبدأ الاتصال.

### مشاركة ملف تثبيت

من مدير الملفات أو المتصفح: افتح `.appx` → **«فتح بواسطة»** → **XB Homebrew Vault**، أو استخدم **مشاركة** من المتصفح مع ملف `.zip` من Emulation Revival. يُنسخ الملف إلى ذاكرة التطبيق ويُفتح معالج التثبيت المخصّص مباشرة.

</div>

---

## 🗂️ بنية المشروع

```text
Xbox-Homebrew-Mobile/
├── XBVault/                  # المشروع المشترك (Avalonia) — الواجهات والخدمات
│   ├── Views/                # واجهة سطح المكتب + واجهة الموبايل (Mobile*.axaml)
│   ├── ViewModels/           # CommunityToolkit.Mvvm
│   ├── Services/             # خدمات Xbox (HTTP/SSH) + AppPaths + PlatformFilePicker
│   ├── Models/  Helpers/  Controls/  Converters/
│   └── Assets/               # الأيقونات والخطوط والثيم
├── XBVault.Android/          # ↳ رأس تطبيق أندرويد (النشاط، SAF، إشعارات، خدمة أمامية)
├── XBVault.Desktop/          # ↳ رأس سطح المكتب (Windows/macOS/Linux)
├── tests/XBVault.Tests/      # ↳ اختبارات xUnit
├── build/                    # ↳ سكربتات البناء والتشغيل
├── docs/android/             # ↳ توثيق المنفذ
└── .github/workflows/        # ↳ CI: بناء APK + اختبارات + نشر
```

---

## 🆚 الفرق عن نسخة سطح المكتب

<div dir="rtl">

| الميزة | أندرويد | سطح المكتب |
|---|---|---|
| تصفح الكتالوج والتثبيت | ✅ | ✅ |
| مستكشف الملفات (SSH/SFTP) | ✅ | ✅ |
| الأدوات ومخطط الأداء | ✅ | ✅ |
| XRay / Inspector | ✅ | ✅ |
| صلاحيات USB (NTFS) | ❌ (ويندوز فقط) | ✅ |
| Loopback exemption | ❌ (يتطلب أوامر نظام) | ✅ |
| منتقي الملفات | SAF (نظام أندرويد) | منتقي سطح المكتب |
| الوضع الليلي/داكن | ✅ (Blades) | ✅ |

</div>

---

## 🔒 الأمان والخصوصية

<div dir="rtl">

- **لا حسابات، لا سحابة، لا تتبّع**: التطبيق لا يرسل أي بيانات عنك.
- **كل شيء محلي**: الإعدادات وملف السجلات في ذاكرة التطبيق الخاصة (`/data/data/<package>/`)، غير قابلة للقراءة من التطبيقات الأخرى.
- **كلمة المرور مشفّرة**: تُخزَّن عبر `CryptoService` (XOR + salt) داخل `settings.json`.
- **الاتصال فقط**: يتصل التطبيق بـ IP الـ Xbox مباشرة، وبلا عبر الإنترنت إلا لجلب الكتالوج.
- **بدون صلاحيات خطرة**: لا يطلب التطبيق الوصول إلى ملفاتك؛ منتقي SAF يعطيك التحكم في ما تختاره فقط.

</div>

---

## 🛠️ حل المشاكل

| العَرَض | الحل |
|---|---|
| `JAVA_HOME is not set` | ثبّت JDK 21 وصدّر `JAVA_HOME`. |
| `Android SDK not found` | صدّر `ANDROID_HOME` (مثال `~/Android/Sdk`) وثبّت `platforms;android-36` و`build-tools;36.0.0`. |
| `The workload android is not installed` | نفّذ `dotnet workload install android`. |
| الإعدادات لا تُحفظ | كان خطأ في النسخ القديمة؛ النسخة الحالية تستخدم `AppPaths` — احذف بيانات التطبيق وأعد التثبيت. |
| فشل الاتصال | تأكد أن الـ Xbox في وضع Dev Mode وأن الهاتف على نفس الشبكة، وأن المنفذ `11443` مفتوح. |
| لا تظهر الإشعارات | امنح إذن الإشعارات من إعدادات النظام (Android 13+). |
| فشل تثبيت APK | فعّل «تثبيت التطبيقات غير المعروفة» لهذا التطبيق. |

سجل التطبيق كامل متاح عبر:

```bash
adb logcat --regex=XBVault
```

أو من داخل التطبيق: **≡ → Logs → Export**.

---

## 📄 الترخيص والإسناد

<div dir="rtl">

هذا المشروع **منفذ (port)** لمشروع [XB Homebrew Vault](https://github.com/marcelofrau/xb-homebrew-vault) من [Marcelo Frau](https://github.com/marcelofrau)، وهو مرخّص بـ **GPL-3.0**.

بموجب GPL-3.0 نحتفظ بـ:
- بنص الترخيص الكامل ([LICENSE](LICENSE))
- بإشعارات حقوق النشر الأصلية ([ATTRIBUTION.md](ATTRIBUTION.md))
- بتوثيق التعديلات ([docs/android/10-port-notes.md](docs/android/10-port-notes.md))

> ⚠️ **غير مرتبط** بـ Microsoft أو Xbox أو Emulation Revival.
> الكتالوج من [Emulation Revival](https://emulationrevival.github.io) — شكرًا لفريقهم على البنية التحتية كاملة.

</div>

---

## 🇬🇧 English summary

**XB Homebrew Vault for Android** — a complete, standalone Android port of the
[XB Homebrew Vault](https://github.com/marcelofrau/xb-homebrew-vault) desktop
app (GPL-3.0, © Marcelo Frau). Browse and install homebrew from the Emulation
Revival catalog, manage installed packages, explore the console over SSH/SFTP,
run the dev tools, and install `.appx`/`.msix`/`.zip` packages — all wirelessly
from your phone.

Beyond the upstream Android shell, this port adds a native Android layer:

- `AppPaths` — app-private storage for settings, logs, cache and temp files
  (the `Environment.SpecialFolder` lookups return an empty string on Android and
  silently break persistence).
- Storage Access Framework pickers for opening files.
- Automatic saving: every download, screenshot and log export is stored in
  `Downloads/XB Homebrew Vault/` through the `MediaStore` — no dialog, and the
  name of a file that already exists is never overwritten.
- A fixed signing key in `signing/`, so every release updates the previously
  installed copy instead of asking for an uninstall.
- System notification channels + a foreground service so long installs keep
  running and show progress.
- Share target (open a `.appx` from any app) and `xbvault://connect` deep links.
- Screen kept awake during transfers.

**Build**

```bash
export JAVA_HOME=/path/to/jdk-21 ANDROID_HOME=$HOME/Android/Sdk
./build/build-android.sh --arch arm64 --config Release
```

**Run on a device**

```bash
./build/run-android.sh --arch arm64
```

See [`docs/android/`](docs/android/) for the full documentation and
[`ATTRIBUTION.md`](ATTRIBUTION.md) for licensing details.

---

<div align="center">
  <sub>⚠️ Not affiliated with Microsoft, Xbox, or Emulation Revival.</sub>
</div>
