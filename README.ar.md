<div align="center">

<img src="docs/banner.png" alt="Stage Sidebar Banner" width="100%" />

# Stage Sidebar

**شريط جانبي أصلي لويندوز مستوحى من Stage Manager، بمعاينات حية ثلاثية الأبعاد، مساحات عمل، تحكم بالصوت لكل تطبيق، ودعم الشاشات المتعددة.**

[![Build](https://github.com/asgm-glitch/StageSidebar/actions/workflows/build.yml/badge.svg)](https://github.com/asgm-glitch/StageSidebar/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/asgm-glitch/StageSidebar?include_prereleases&style=flat-square&color=2DD4BF)](https://github.com/asgm-glitch/StageSidebar/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg?style=flat-square)](LICENSE)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6?style=flat-square&logo=windows)](https://www.microsoft.com/windows)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Dependencies](https://img.shields.io/badge/NuGet%20Deps-Zero-success?style=flat-square)](#الخصوصية)

[English](README.md) | **العربية**

</div>

---

## المميزات

- **كروت ثلاثية الأبعاد بفيزياء ناعمة:** معاينات نوافذ بمنظور 3D، زوايا دائرية، ظلال ناعمة، حواف زجاجية، وطبقات واضحة للمجموعات.
- **معاينة حية عند الوقوف بالماوس:** تكبير مباشر للنافذة عبر **Windows Graphics Capture (WGC)** مع أزرار سريعة للتصغير والإغلاق وكتم الصوت.
- **مساحات العمل (Workspaces):** احفظ النوافذ المفتوحة وأماكنها والملفات المرتبطة بيها (مثل: شغل / مذاكرة) وارجع ليها بضغطة واحدة.
- **سجل أشكال الشاشة:** يحفظ ترتيب النوافذ تلقائيًا ويعرض رسمة مصغرة لكل ترتيب عشان تقدر ترجعله في أي وقت.
- **تجميع ذكي وقواعد مخصصة:** تجميع نوافذ التطبيق الواحد، دمج نوافذ تطبيقات مختلفة يدويًا، تثبيت التطبيقات المهمة، استبعاد تطبيقات، أو عمل قواعد تلقائية.
- **مؤشر وكتم الصوت لكل تطبيق:** علامة صوت/كتم على كارت النافذة مع إمكانية كتم التطبيق مباشرة عبر Windows Core Audio.
- **إظهار وإخفاء ذكي:** إخفاء تلقائي مع تأخير قابل للتعديل، إظهار عند اقتراب الماوس، إخفاء عند تغطية الشريط، وإخفاء تلقائي داخل الألعاب بملء الشاشة.
- **دعم الشاشات المتعددة:** شريط لكل شاشة أو عرض كل النوافذ على جميع الشاشات.
- **سحب وإفلات:** ترتيب الكروت بالسحب، دمج نافذتين بإفلات كارت فوق آخر، وسحب الملفات على الكارت لإظهار النافذة.
- **تخصيص كامل:** مكان الشريط، حجم الكروت، زاوية الميل، الاستدارة، الألوان، أو استخراج لون التمييز تلقائيًا من خلفية سطح المكتب، مع تصدير واستيراد الإعدادات.

## التثبيت

### الطريقة الأولى: تحميل النسخة الجاهزة (الأسهل)
1. افتح صفحة [Releases](https://github.com/asgm-glitch/StageSidebar/releases).
2. حمّل المثبّت `StageSidebar-Setup-*.exe` (لا يحتاج صلاحيات مدير) أو النسخة المحمولة `StageSidebar-*-win-x64.zip` (لا تحتاج تثبيت .NET Runtime).

### الطريقة الثانية: التشغيل من المصدر
**المتطلبات:** ويندوز 10/11 و [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/asgm-glitch/StageSidebar.git
cd StageSidebar
dotnet run --project .\StageSidebar.csproj -c Release
```

### نشر نسخة مستقلة وإنشاء المثبّت
```powershell
# نسخة محمولة مستقلة داخل artifacts/publish/
.\scripts\publish.ps1

# مع إنشاء ملف التثبيت (يتطلب Inno Setup 6)
.\scripts\publish.ps1 -CreateInstaller
```

## الاختصارات والتحكم بالماوس

| الاختصار / الحركة | الوظيفة |
| --- | --- |
| `Ctrl+Alt+S` | تثبيت الشريط أو فكه |
| `Ctrl+Alt+Space` | البحث السريع عن نافذة |
| `Ctrl+Alt+1` إلى `Ctrl+Alt+9` | فتح نافذة حسب ترتيبها |
| كليك بعجلة الماوس على الكارت | إغلاق النافذة |
| لف عجلة الماوس على الشريط | التنقل بين النوافذ |
| سحب كارت فوق كارت | دمج النافذتين في مجموعة |

## الخصوصية

- يعمل التطبيق **محليًا بالكامل بدون أي اتصال بالإنترنت** وبدون أي خدمات تتبع أو حزم NuGet خارجية.
- يتم حفظ الإعدادات وسجل الأعطال في `%AppData%\StageSidebar`.
- راجع [SECURITY.md](SECURITY.md) للإبلاغ عن أي ثغرة أمنية بشكل خاص.

## خطة التطوير القادمة

- [ ] دعم الواجهة الإنجليزية بجانب العربية
- [ ] إمكانية تخصيص الاختصارات
- [ ] دعم Virtual Desktops في ويندوز
- [ ] إضافة حزمة Winget

## المساهمة والترخيص

نرحب بمساهماتكم بالعربية أو الإنجليزية — راجع [CONTRIBUTING.md](CONTRIBUTING.md).
لو المشروع عجبك وفادك، اديله ⭐ **Star** على GitHub عشان يوصل لناس أكتر!

المشروع مرخص تحت رخصة [MIT License](LICENSE).
