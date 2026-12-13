---
layout: default
title: Redesign Proposal
---

# مقترح إعادة تصميم الواجهة — «Vault One»

> **الحالة:** مُطبَّق في الكود على نسخة الأندرويد، بانتظار التحقّق بصري على جهاز حقيقي — راجع «حالة التنفيذ» في القسم 10.
> **النطاق:** نسخة الأندرويد (بالأولوية)، مع إمكانية نقل الرموز (tokens) إلى سطح المكتب لاحقاً.
> **الهدف:** تحويل الواجهة من «لوحة تحكم Xbox 360» إلى تطبيق أندرويد عصري يبقى محتفظاً بهوية Xbox الخضراء.

---

## 1. تشخيص الوضع الحالي

التصميم الحالي («Blades») ليس سيئاً، لكنه **مستوحى من واجهة Xbox 360 سنة 2005** ومُطبَّق بصيغة AXAML دون رموز تصميم (design tokens). النتيجة: إحساس «قوائم وأزرار مسطّحة» لا يشبه تطبيقات أندرويد الحديثة.

| المشكلة | أين تظهر | الأثر |
|---|---|---|
| ألوان مكتوبة يدوياً (hex) داخل كل View | `#888`، `#999`، `#1A1A1A`، `White` في `MobileBrowseView.axaml` و`MobileDetailView.axaml` وغيرها | لا اتساق، وكل تعديل later = مسح يدوي لكل ملف |
| شريط علوي بتدرّج أخضر ونص داكن | `MobileTitleBar.axaml` (`TitleGradient` `#447F3E → #9ACA3C`) | يبدو قديماً ويجذب الانتباه أكثر من المحتوى |
| لا مؤشر للن التبويب النشط | `MobileMainWindow.axaml` — كل الأيقونات بنفس اللون | المستخدم لا يعرف أين هو |
| تنقّل سلس بالـ Carousel | `MobileMainWindow.axaml` (`TabCarousel`) | سحب جانبي غير متوقّع قد يفتح تبويباً بالخطأ |
| قائمة Browse = بطاقة واحدة كبيرة لكل صف | `MobileBrowseView.axaml` (صورة بعرض كامل + نص) | تمرير طويل جداً، كثافة معلومات ضعيفة |
| فلتر الفئات عبر `ComboBox` | `MobileBrowseView.axaml` | يبدو كمكوّن سطح مكتب على الهاتف |
| Oxanium لكل شيء | `BladesTheme.axaml` (`TitleFont`, `BodyFont`) | خط عرضي جميل لكن مُرهق لقراءة الوصف والسجلات |
| حوارات سطح مكتب مُصغَّرة | `MobileErrorDialogView.axaml` (121 سطراً) | لا تشبه حوارات أندرويد (Bottom sheet) |
| لا حركة ولا ظل ولا ارتفاعات | كل الـ Views | الواجهة مسطّحة تماماً |
| مسافات ومقاسات ثابتة (16/8/12) | كل الـ Views | لا إيقاع بصري (rhythm) |

**الخلاصة:** المشكلة ليست في الألوان بل في **غياب نظام تصميم** (نظام رموز + مكوّنات + حركة). إعادة الألوان وحدها ستُنتج واجهة «ملوّنة أكثر» لا «أحدث».

---

## 2. الاتجاه المقترح — «Vault One»

فكرة واحدة: **الواجهة كطبقة زجاجية معتمة فوق نظام Xbox** — الأسطح قريبة من الأسود مع تدرّجات رمادية مزرقّة خفيفة، الأخضر يبقى لوناً للهوية والتفاعل (لا لتلوين كل شيء)، والخط ينتقل من «ديكوري» إلى «وظيفي».

ثلاثة مبادئ:

1. **الضوء من الأعلى** — كل سطح تعلو عن الذي تحته بدرجة واحدة (Surface ramp)، مع ظل ناعم واحد. لا ألوان مسطّحة متساوية.
2. **الخضراء = تفاعل** — لون واحد للاختيار والحركة والتقدّم. لا يُستخدم كخلفية كبيرة.
3. **النص الوظيفي** — Oxanium للشعار فقط؛ بقية النصوص بخط UI حديث.

### 2.1 اتجاهان بصريان

| | **A — Midnight Vault** ⭐ | **B — Aurora Glass** |
|---|---|---|
| ![](redesign/direction-a-midnight-vault.jpg) | ![](redesign/direction-b-aurora-glass.jpg) |
| أسود فحمي `#08090C` + أخضر Xbox | أزرق رمادي `#0B0F17` + تدرّج تركوازي/بنفسجي |
| أسطح صلبة + شعيرات شعرية | أسطح زجاجية ضبابية + تدرّجات لونية |
| لون واحد للتفاعل | تدرّج للتفاعل + أخضر ثانوي |
| أقرب لهوية Xbox، أرخص تنفيذاً | أجمل وأكثر مرونة، لكنها تبتعد عن هوية Xbox |
| تباين أعلى، أداء أفضل على الأجهزة الضعيفة | Blur/tint على أندرويد = لون مسطّح فعلياً |

**توصيتي: الاتجاه A.** يحافظ على هوية Xbox (والمستخدم اعتاد الوصف الأخضر)، ويعمل بالكامل بأداء ممتاز على أندرويد — بينما الزجاج/الـ Acrylic لا يعمل على أندرويد في Avalonia (يجدّ color مسطّحاً)، فيتحوّل إلى «تصميم باهت».

> الصيغة المقترحة: **Basis of A** (الأسطح والتtokens) + **روح B** (الزوايا المستديرة 20–28dp، الشارات الزجاجية الصغيرة،إحساس أنعم وأفتح) — أفضل من الاثنين منفردين.

---

## 3. نظام الرموز (Design Tokens)

ملف جديد: `XBVault/Assets/Themes/VaultTheme.axaml` (يعمل مع `BladesTheme` لسطح المكتب، أو يحلّ محلّه بالكامل لاحقاً).

### 3.1 الألوان

```
Surfaces (تدرّج معتم، من الأعمق للأفتح)
  #08090C   surface-base      خلفية التطبيق
  #0E1014   surface-1        البطاقات، الشريط العلوي
  #14171D   surface-2        elementos مرفوعة (Chips, Sheets)
  #1B1F27   surface-3        Hover / pressed
  #242933   surface-4        أعلى درجات التفاعل

Accent (هوية Xbox محسّنة)
  #8FE04A   accent           اللون الأساسي (أفتح قليلاً من #9ACA3C للتباين على الأسود)
  #6FB92F   accent-strong    للأزرار المملوءة
  #B9F27C   accent-glow      التوهّج/التركيز
  #9ACA3C   accent-legacy    للتوافق مع أيقونات قديمة

Text
  #F2F4F7   text-primary
  #A9B0BC   text-secondary
  #6E7684   text-tertiary
  #FFFFFF   text-on-accent

Status
  #3DD68C success   #FFB020 warning   #FF5C5C danger   #58A6FF info
```

**نسبة التباين:** `text-secondary` على `surface-1` = ‎7.4:1 (ممتاز)، `accent` على `surface-base` = ‎11.8:1 — أي أعلى بكثير من الحد الأدنى 4.5:1.

### 3.2 الخطوط

| الدور | الخط | الحجم | الوزن |
|---|---|---|---|
| الكلمة/logo | Oxanium 700 | 20–36 | Bold, LetterSpacing 2–4 |
| عنوان الصفحة | Inter 600 | 22 | SemiBold |
| عنوان القسم | Inter 600 | 16 | SemiBold |
| عنوان البطاقة | Inter 500 | 15 | Medium |
| نص أساسي | Inter 400 | 14–15 | Regular, LineHeight 1.45 |
| نص ثانوي | Inter 400 | 13 | Regular |
| تسمية/legends | Inter 500 | 11–12 | Medium, LetterSpacing 0.4 |
| أرقام/سجلات | ProFont Nerd | 12–13 | Regular |

`Inter` متاح بالفعل في المشروع (`Avalonia.Fonts.Inter`)، والاسم المستعار `BodyFont` ينتقل من Oxanium إلى Inter — تغيير في **سطر واحد** في الثيم، لكن يجب مراجعة الشاشات التي اعتمدت على شكل Oxanium (الأرقام Roman في العناوين).

### 3.3 المسافات والحدود

```
Spacing scale: 4 · 8 · 12 · 16 · 20 · 24 · 32 · 40
Screen margin: 16 (كبير: 20)
Radius:  sm 8 · md 14 · lg 20 · xl 28 · full 999
Stroke:  1px @ 8% أبيض (hairline) — بدل الحدود الصلبة
Elevation:
  level-0  none
  level-1  0 1 2 rgba(0,0,0,.35)        (بطاقة)
  level-2  0 6 16 rgba(0,0,0,.45)       (قائمة منسدلة / FAB)
  level-3  0 12 32 rgba(0,0,0,.55)      (bottom sheet)
```

### 3.4 الحركة

| الحالة | المدة | المنحنى |
|---|---|---|
| ضغط زر/بطاقة | 90ms | `CubicEaseOut` + `Scale 0.97` |
| تبديل التبويب | 180ms | `CubicEaseInOut` + Fade 6px |
| فتح Bottom sheet | 260ms | `SplineEase` + SlideUp 24px |
| Skeleton shimmer | 1200ms | Linear loop |
| Circular reveal (progress) | 400ms | `CubicEaseOut` |
| تغيّر الحالة (Connected) | 220ms | Color + Scale |

> **ملاحظة تقنية:** على أندرويد لا نستخدم Acrylic/Mica (Avalonia يجدّها كخلفية مسطّحة هناك). نستخدم **`ImmutableBlurEffect`** خلف الشريط العائم فقط (ك_blur_ للمحتوى أسفله) إن كان الأداء مقبولاً، وإلا سطح شبه شفاف `surface-1 @ 92%` مع hairline.

---

## 4. إعادة تصميم الشاشات

### 4.1 الهيكل العام (Shell) — `MobileMainWindow.axaml`

```
┌────────────────────────────────────┐
│ ▣ XB VAULT      ● Connected  192.168  ⋮ │  ← شريط علوي مسطّح (surface-1 + hairline)
├────────────────────────────────────┤
│                                    │
│            المحتوى                  │
│                                    │
├────────────────────────────────────┤
│   ╭─────╮                           │
│   │ ◉   │  Browse  Installed  Files  │  ← Bottom nav بنمط M3
│   ╰─────╯  (pill نشط خلف الأيقونة)  │
└────────────────────────────────────┘
```

**التغييرات:**
- إزالة الـ `Carousel` → `TabControl` مع `TransitioningContentControl` (تبديل ناعم بلا سحب جانبي).
- الشريط العلوي: إزالة التدرّج الأخضر، Becomes `surface-1` + hairline سفلي، وارتفاع 56dp.
- **شارة حالة الاتصال** بدل أيقونة الاتصال فقط: نقطة خضراء + عنوان الجهاز، تتغير مباشرة إلى «Not connected» بلون رمادي. (تحسين وظيفي حقيقي: المستخدم يرى الحالة دون فتح صفحة.)
- Bottom nav: أيقونة 24dp + label 11dp، **مؤشر شكل حبة (pill)** خلف الأيقونة النشطة بلون `accent @ 14%` + أيقونة بلون `accent`، مع ظل `level-2` على الشريط وحدود شعرية علوية.
- زر `⋮` (هامبرغر) يبقى لكن كزر أيقونة دائري (40dp) بدل صورة 26dp داخل زر شفاف.

### 4.2 Browse — `MobileBrowseView.axaml`

**المشكلة:** تمرير طويل + ComboBox + بطاقة كبيرة لكل عنصر.

**التصميم الجديد:**
- رأس الصفحة: «Browse» (Inter 600/22) + سطر فرعي.
- **شريط بحث ثابت (sticky)** بارتفاع 48dp داخل حقل `surface-2` border radius 14، أيقونة بحث + زر مسح، وزر «Sideload» أيقوني داخله (لا نص).
- **شرائح الفئات (chips)**: استبدال `ComboBox` بشريط أفقي قابل للتمرير من `FilterChip` (chip غير مفعّل = surface-2 + نص ثانوي، مفعّل = accent @ 16% + نص accent + hairline).
- **شبكة عمودين** (`ItemsRepeater`/`WrapPanel`): بطاقة بغلاف 2:3 للغلاف + اسم (سطران) + chip الفئة + أيقونة «installed» صغيرة. بدل البطاقة العريضة.
- **Empty state**Illustration: صورة/Vector + «No apps match» + زر «Clear filters».
- **Skeleton shimmer** أثناء تحميل الكتالوج بدل spinner فقط.

### 4.3 Installed — `MobileInstalledView.axaml`

- **Segmented control** أعلى الصفحة: `All · Updates · Sideloaded` (Material 3 segmented buttons) — يحلّ مشكلة فلترة القائمة الطويلة.
- صف مضغوط: أيقونة 40dp + الاسم + الإصدار + نقطة حالة (● محدّث / ● تحديث متاح بلون warning) + زر إجراء أيقوني.
- Swipe-to-action اختياري (تحديث/إزالة) — أو زر overflow.

### 4.4 Detail — `MobileDetailView.axaml` (565 سطراً — أكبر شاشة)

- **Hero**: صورة الغلاف بملء العرض مع تدرّج أسود (scrim) من الأسفل، الاسم فوقه بـ 26/32، chip التوافق، وزر «Install» عائم ثابت أسفل الشاشة (FAB ممتد) فوق شريط آمن.
- بقية المعلومات في **أقسام بعناوين واضحة** (Overview / Details / Dependencies) بدل كتل نصية متتالية.
- الأرقام (الحجم، الإصدار) في صفّات (chips) أنيقة بدل `Label: value` نصّي.

### 4.5 Tools — `MobileToolsView.axaml`

- تحويل القائمة إلى **شبكة بلاطات (tiles)**: دائرة أيقونة 56dp بلون accent @ 12% + أيقونة، تحتها العنوان، 2–3 أعمدة.
- الأدوات الفريدة (Screenshot / System Info / Processes / Network / Performance) بنفس النمط.
- الحاسوبية (USB) تظهر tiles معطّلة مع «Windows only» كـ subtitle — أوضح من إخفائها.

### 4.6 File Explorer — `MobileFileExplorerView.axaml` (420 سطراً)

- **Breadcrumb** في الأعلى (قابل للسحب أفقياً) بدل مسار نصّي طويل.
- صف ملف: أيقونة النوع + الاسم + الحجم/التاريخ بخط ثانوي 12dp + زر overflow.
- **Pull-to-refresh** + FAB «Upload» دائري.
- شريط تقدم التنزيل: شريط رفيع + نسبة + اسم الملف + زر إلغاء.

### 4.7 الحوارات → Bottom Sheets

كل الحوارات (`MobileErrorDialogView`, `MobileConfirmDialogView`, `MobileInputDialogView`, `MobileInfoDialogView`) تتحول إلى **Bottom sheet**: زوايا علوية 28dp، مقبض سحب، خلفية `#00000066` مع blur خفيف، عناوين Inter 600/18، أزرار بعرض متساوٍ (54dp ارتفاع، radius 14) — الأساسي accent ممتلئ، الثانكي شفاف. (`MobileUiActions.ShowOverlay` يستقبل `SheetHost` جديد.)

### 4.8 Logs / Screenshot / Settings / About / Connection / Jobs

- **Logs**: بطاقة حالة (عدد السجلات، الحجم) + قائمة مسطّحة + شريط إجراءات سفلي ثابت.
- **Screenshot**: الصورة بحواف دائرية داخل إطار `surface-2` + شريط أدوات سفلي (حفظ/مشاركة).
- **Settings**: مجموعات بأيقونات + toggles بنمط M3 (Switch مخصّص) + عناوين واضحة.
- **Connection**: بطاقة حالة كبيرة (متصل/غير متصل) + حقول + QR.

### 4.9 Splash

- الحالي: صورة `android-splash-bg.jpg` + نص Oxanium + progress bar.
- الجديد: نفس الخلفية لكن مع **الشعار فيcentre + fade-in + shimmer خفيف**، وإخفاء progress bar (الـ spinner الدوّار `CdSpinner` أكمل من شريط التقدّم غير المحدّد).

---

## 5. المكوّنات المطلوبة (جديدة)

| المكوّن | النوع | الوصف |
|---|---|---|
| `VaultChip` | `ToggleButton` | شريحة فلترة/تصنيف |
| `VaultSegment` | `UserControl` | أزرار مقطعية M3 |
| `VaultCard` | `Border` | بطاقة بسطح + hairline + ظل + ضغط |
| `VaultSheet` | `UserControl` | Bottom sheet بمقبض + خلفية معتمة |
| `VaultEmptyState` | `UserControl` | أيقونة + عنوان + وصف + إجراء اختياري |
| `VaultSkeleton` | `Border` | هيكل تحميل مع shimmer |
| `VaultStatusDot` | `UserControl` | نقطة حالة + نص (متصل/تحديث) |
| `VaultIconButton` | `Button` | زر دائري 40dp بأيقونة 20dp |
| `VaultAppBar` | `UserControl` | شريط علوي موحّد (عنوان + شارات + إجراءات) |
| `VaultBottomNav` | `UserControl` | شريط تبويب سفلي بمؤشر pill |

**كلها** في `XBVault/Controls/` (مشتركة بين أندرويد وسطح المكتب) — تعمل على `PointerPressed` مع `RenderTransform` + `Transitions`.

---

## 6. إمكانية الوصول (Accessibility)

- كل هدف لمس ≥ 48dp (حالياً بعض الأيقونات 32dp داخل أزرار 48dp — مقبول، لكن لا تقل عن ذلك).
- نصوص قابلة للقراءة بـ TalkBack: `AutomationProperties.Name` على الأيقونات (اليوم نصوص إنجليزية فقط بلا تسميات).
- دعم تكبير الخط (حتى الآن `FontSize` ثابتة في كل مكان → لا يتكيّف).
- تباين ≥ 4.5:1 لكل النصوص (فحص آلي ممكن عبر `Avalonia.Diagnostics`? أو يدوي).

---

## 7. مراحل التنفيذ

| المرحلة | المحتوى | الحجم | المخاطرة |
|---|---|---|---|
| **A — الأساس** | `VaultTheme.axaml` (رموز) + طبقة Typography + استبدال كل hex في الـ Views | متوسط | منخفض (تغييرات بصرية فقط) |
| **B — التنقّل** | `VaultAppBar` + `VaultBottomNav` + شارة الاتصال + إزالة Carousel | صغير | منخفض |
| **C — التصفّح** | Grid + chips + skeletons + empty states | متوسط | منخفض |
| **D — التفاصيل والأدوات** | Detail hero + FAB + Tools tiles + Explorer | كبير | متوسط |
| **E — الحوارات** | `VaultSheet` + تحويل كل الحوارات | متوسط | متوسط (منطق الـ Overlay) |
| **F — الصقل** | الحركة + haptic + contrast + light theme skeleton | متوسط | منخفض |

**التوصية:** ابدأ بـ **A + B** (أكبر تحسّن مرئي مقابل أقل مخاطرة)، ثم قِس على جهاز حقيقي قبل المتابعة.

---

## 8. ما لن يتغيّر

- الـ ViewModels والخدمات (منطق العمل لا يمسّ).
- بنية `AppPaths` / `PlatformFilePicker` / الحفظ التلقائي في Downloads.
- مفتاح التوقيع الثابت (`signing/`) — **لا علاقة للت التصميم بالإصدار**.
- GPL-3.0: الشيفرة الأصلية تبقى متاحة بنفس الرخصة (تغييرات الواجهة تُوثَّق في `docs/android/10-port-notes.md`).

---

## 9. English summary

**Goal:** turn the current "Xbox 360 Blades" UI (2010-era flat lists, hard-coded
hex colours, gradient green title bar, a `ComboBox` filter, one huge card per
row) into a modern Android app while keeping the Xbox green identity.

**Two visual directions** (mock-ups in `docs/android/redesign/`):

* **A — Midnight Vault** (recommended): near-black surfaces, one lime accent,
  solid panels with hairline strokes — closest to the Xbox identity and the
  cheapest to render on Android.
* **B — Aurora Glass**: deep blue-grey, frosted panels, teal-violet gradient
  accent — prettier and airier, but the glass look degrades to a flat colour
  on Android and it drifts away from the Xbox brand.

**Recommendation:** take the *tokens and surfaces* of A plus the *rounding,
badges and airiness* of B.

**Approach — "Vault One":**

1. **Design tokens** (`VaultTheme.axaml`): a 5-step surface ramp
   (`#08090C → #242933`), one accent (`#8FE04A`) reserved for interaction,
   semantic text/status colours, a 4/8/12/16/24 spacing scale, radius
   (8/14/20/28), 3 elevation levels and a 6-entry motion table.
2. **Typography:** Oxanium only for the wordmark; **Inter** (already a project
   dependency) for every functional text at 11–22px with a 1.45 line height.
3. **Shell:** flat translucent app bar with a live **connection status pill**
   (`● Connected · 192.168.1.10`), and a Material-3 bottom navigation with a
   pill indicator behind the active icon. The `Carousel` is replaced by a
   `TabControl` (no accidental horizontal swipes).
4. **Browse:** sticky search, horizontal **filter chips** instead of a
   `ComboBox`, a **2-column poster grid** (instead of one full-width card per
   row), skeleton shimmer and illustrated empty states.
5. **Detail:** hero image with a scrim, floating extended FAB, spec chips.
6. **Tools / Explorer:** icon tiles, breadcrumbs, pull-to-refresh, FAB upload.
7. **Dialogs → bottom sheets** (28dp top corners, drag handle, equal-width
   buttons).
8. **New reusable controls** in `XBVault/Controls/`: `VaultChip`,
   `VaultSegment`, `VaultCard`, `VaultSheet`, `VaultEmptyState`,
   `VaultSkeleton`, `VaultStatusDot`, `VaultIconButton`, `VaultAppBar`,
   `VaultBottomNav`.

**Note:** acrylic/Mica is deliberately avoided — Avalonia falls back to a flat
colour on Android; a subtle hairline + shadow gives the depth instead.

**Phasing:** A tokens → B navigation → C browse → D detail/tools → E sheets →
F polish. Phases A+B deliver most of the perceived improvement at the lowest
risk.

---

## 10. حالة التنفيذ (Vault One)

التصميم مُطبَّق في الكود على هيكل الأندرويد الفعلي. **لم يُتحقَّق بعد من المطابقة بصرياً على نظام تشغيل حقيقي**: الصور أدناه رسوم مُولَّدة من قيم الـ XAML وليست لقطات من التطبيق، ولا تصلح دليلاً على المطابقة. التحقّق يجري عبر محاكي أندرويد حقيقي في `.github/workflows/android-screenshots.yml`، الذي يبني الـ APK ويلتقط لقطات فعلية من التطبيق.

### المرجع المُعتمد

المرجع هو التصميم «Vault One» المُسلَّم (لقطات 1080×2316 بكسل ≈ 411 DIP عرضاً). الهندسة والألوان في هذا المستند مأخوذة من قياس المرجع مباشرة:

| العنصر | القيمة المقيسة |
|---|---|
| عرض الشاشة | 411 DIP (1080 px @ ≈2.628 px/DIP) |
| الخلفية | `#0D1017` |
| سطح البطاقة | `#1A1D24` |
| زر/قائمة overflow | `#252831` |
| تعبئة الفلتر | `#7AA82E` |
| اللون المميّز | `#9AC93B` |
| شارة NEW | `#2DCC70` |
| خلفية التبويب النشط | `#2C3425` |
| نص العناوين | `#F0F0F0` |
| نص فرعي | `#8190A3` |
| نص معطّل | `#4F5861` |

### خط الواجهة

الخط **Oxanium** (رخصة SIL OFL 1.1) هو خط التطبيق في المرجع، وقد تم التحقّق منه بقياس عرض الحروف ونسبة سماكة الخطوط من لقطات المرجع:

| الدور | الوزن | الحجم (DIP) |
|---|---|---|
| شعار التطبيق | Oxanium 700 | 19.4 |
| عنوان الصفحة | Oxanium 700 | 19.4 |
| عنوان البطاقة | Oxanium 600 | 16.8 |
| نص أساسي | Oxanium 400 | 14–16 |
| نص ثانوي/فرعي | Oxanium 400 | 13.7 |
| تسميات التنقل السفلي | Oxanium 500 | 12.6 |

### ما تم تغييره

| الملف | التغيير |
|---|---|
| `XBVault/Views/MobileTitleBar.axaml` | شريط علوي Xbox أخضر متدرّج بارتفاع 56 DIP، شعار Xbox، والكلمة، مع مرساة الشعار. |
| `XBVault/Views/MobileMainWindow.axaml` | الشريط العلوي + قائمة overflow (284 DIP، Noto artwork) + شريط التنقل السفلي بأربع وجهات وكبسولة خضراء للوجهة النشطة. |
| `XBVault/Views/MobileMainWindow.axaml.cs` | زر الاتصال انتقل إلى القائمة (`Connect to Xbox` / `Disconnect`)، وبقيت أوامر الاتصال كما هي. |
| `XBVault/Views/MobileBrowseView.axaml` | عنوان الصفحة الكبير + العنوان الفرعي، صف البحث مع `Sideload`، فلتر الفئات ككبسولة خضراء، وبطاقات الكتالوج بأبعاد المرجع. |
| `XBVault/Views/MobileInstalledView.axaml` | نفس الترويسة، وصف البحث، وحالة «غير متصل» (رأس القابس + زر `Connect` بارز). |
| `XBVault/Views/MobileToolsView.axaml` | ترويسة `TOOLS` + حالة عدم الاتصال الجديدة. |
| `XBVault/Views/MobileFileExplorerView.axaml` | ترويسة `EXPLORER` + حالة عدم الاتصال الجديدة. |
| `XBVault/Assets/Themes/BladesTheme.axaml` | رموز التصميم الجديدة (`MobileFont`، `TitleGradient`، حدود الكبسولة الخضراء، لون سهم القائمة)، وموارد `avares:` لكل وزن من Oxanium (`MobileFont` … `MobileBrandFont`) — لا حاجة إلى تسجيل الخط يدويًا عبر `CustomizeAppBuilder`. |
| `XBVault/Assets/Fonts/Oxanium-*.ttf` | خط Oxanium مضمَّن بكل الأوزان مع نص رخصة OFL في `Assets/Fonts/OFL/`. |

### ما لم يتغيّر

- كل الـ ViewModels والخدمات والأوامر (بما فيها `ConnectCommand` / `DisconnectCommand` / `OpenCustomInstallCommand`).
- التنقل: نفس الـ `Carousel`، ونفس سجل التبويبات، ونفس طبقة الـ overlays، ونفس معالجة زر الرجوع ومناطق الأمان.
- سطح المكتب: لا يزال يستخدم خط **Oxanium** والواجهة القديمة — التغيير محصور في واجهات الأندرويد.

### English

The Vault One design is implemented in the mobile shell. The typography was
derived by measuring the supplied reference screenshots: Oxanium is the
interface face, the page headings are Oxanium 700 at 19.4 DIP, and the
muted body copy is Oxanium 400. The colours and the geometry come from the
same measurements.

The Oxanium weights are referenced directly as `avares:` resources in
`XBVault/Assets/Themes/BladesTheme.axaml` (`MobileFont`, `MobileFontLight`,
`MobileFontMedium`, `MobileFontSemiBold`, `MobileFontBold`,
`MobileFontExtraBold`, `MobileHeadingFont`, `MobileBrandFont`). Nothing has
to be registered by hand in `CustomizeAppBuilder` — the bundled
`Oxanium-*.ttf` files are loaded straight from the assembly.

Visual parity has **not** been verified on a running device yet. The images
that were previously shown here were generated from the XAML values and are
illustrations, not runtime evidence — they have been removed for that
reason. Runtime verification runs in
`.github/workflows/android-screenshots.yml`, which builds the APK, boots an
Android emulator and captures the real screens. The capture itself lives in
`tools/capture-android-screens.sh`; the workflow calls it with a single
line, because the emulator action executes every line of its `script` input
separately. The AVD is created with the geometry of the reference design
(1080x2316 at density 420, a 411 DIP wide viewport) by
`tools/configure-emulator-avd.sh`.
