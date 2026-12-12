# Lumora Learning Platform — Team Engineering & File Structure Guide
**دليل المعمارية وهيكلة الملفات لفريق العمل (Code Raiders — DEPI Round 5)**

---

## نظرة عامة على المعمارية (N-Tier Enterprise Architecture — .NET 10)
تم تقسيم المشروع إلى **4 مشاريع مستقلة (3 Class Libraries + ASP.NET Core MVC Web App)** داخل نفس الـ Solution لتطبيق مبدأ **فصل المسؤوليات (Separation of Concerns)**، وعزل التبعيات الخارجية، وتسهيل عمل الـ 6 أفراد في الفريق بدون تعارضات Git:

```text
Lumora project/
│
├── Lumora.sln                          # ملف الـ Solution الكلاسيكي (Visual Studio)
├── Lumora.slnx                         # ملف الـ Solution الحديث (.NET 10 / VS 2022 v17.10+)
├── model.sql                           # سكريبت مرجعي لهيكل الجداول في SQL Server
│
├── Lumora.Core/                        # [Layer 1] قلب النظام: الموديلز والـ DTOs والـ Interfaces (بدون تبعيات بنية تحتية)
│   ├── Common/
│   │   ├── Constants/                  # PlatformConstants.cs (الأدوار، العملات، الثوابت)
│   │   └── Exceptions/                 # BusinessExceptions.cs, DuplicatePurchaseException.cs
│   ├── DTOs/                           # كائنات نقل البيانات بين الطبقات:
│   │   ├── Admin/                      # AdminDashboardSummaryDto, PendingCourseReviewDto, AdminPageDtos...
│   │   ├── Ai/                         # AiChatResultDto, AskLessonDto, AskSupportDto
│   │   ├── Certificates/               # CertificateDtos
│   │   ├── Courses/                    # CourseBuilderDto, CourseDtos, LessonBuilderDto, SectionBuilderDto
│   │   ├── Dashboard/                  # DashboardDtos, InstructorDashboardDto, StudentDashboardDto
│   │   ├── Engagement/                 # EngagementDtos
│   │   ├── Home/                       # LandingPageDtos
│   │   ├── MediaQuizzes/               # MediaQuizDtos
│   │   ├── Orders/                     # OrderDtos
│   │   ├── Quizzes/                    # QuizDtos
│   │   └── Student/                    # StudentCourseDto, StudentCoursePlayerDto
│   ├── Models/                         # 32 كيان (Domain Entities: Course, Section, Lesson, Student, Instructor, Admin...)
│   │   └── Enums/                      # 11 Enum (CourseStatus, Difficulty, DiscountType, PaymentStatus, AccountStatus, QuestionType...)
│   ├── Repositories/
│   │   └── Interfaces/                 # IGenericRepository, IUnitOfWork + 10 واجهات متخصصة (ICourseRepository, IOrderRepository...)
│   ├── Services/
│   │   └── Interfaces/                 # 20 واجهة خدمات (ICourseCatalogService, ICheckoutService, IAiService, IEmailService...)
│   └── GlobalUsings.cs
│
├── Lumora.Data/                        # [Layer 2] طبقة البيانات والهوية (EF Core 10 + SQL Server + Identity)
│   ├── DependencyInjection.cs          # تسجيل AppDbContext والـ Repositories والـ UnitOfWork (AddDataLayer)
│   ├── Data/
│   │   ├── AppDbContext.cs             # يرث IdentityDbContext<ApplicationUser> ويحتوي على 32 DbSet
│   │   ├── DbSeeder.cs                 # تغذية الأدوار (SeedIdentityAsync) والبيانات المبدئية (SeedAsync)
│   │   └── Configurations/             # ضبط العلاقات والقيود عبر Fluent API لكل كيان
│   ├── Identity/
│   │   └── ApplicationUser.cs          # موديل الهوية المرتبط 1-to-1 مع Student / Instructor / Admin
│   ├── Migrations/                     # ملفات EF Core Migrations (تُطبَّق تلقائياً عند التشغيل)
│   ├── Repositories/
│   │   └── Implementations/            # GenericRepository, UnitOfWork + 10 Repositories متخصصة
│   └── GlobalUsings.cs
│
├── Lumora.Services/                    # [Layer 3] طبقة منطق الأعمال والخدمات الخارجية (BLL & Adapters)
│   ├── DependencyInjection.cs          # تسجيل خدمات البيزنس والـ Strategies والـ Observers والـ Infrastructure (AddServicesLayer)
│   ├── Infrastructure/                 # محولات الخدمات الخارجية:
│   │   ├── Email/                      # BrevoEmailService, EmailSettings (رسائل OTP واستعادة كلمة المرور والإشعارات)
│   │   ├── Payments/                   # StripePaymentGateway, IPaymentGateway (Test Mode)
│   │   ├── Pdf/                        # PdfCertificateGenerator, IPdfCertificateGenerator (شهادات iTextSharp)
│   │   └── Storage/                    # CloudinaryStorageService, ICloudStorageService, TranscriptClean (رفع وتشغيل وتنظيف النصوص)
│   ├── Services/
│   │   ├── Implementations/            # 18 خدمة (CourseCatalog, Checkout, CourseBuilder, MediaQuiz, Quiz, StudentLearning, AI, Admin*...)
│   │   ├── Strategies/                 # DiscountStrategies.cs (Strategy Pattern للخصومات والكوبونات)
│   │   └── Observers/                  # CourseCompletionObservers.cs (Observer Pattern لإصدار الشهادات عند 100%)
│   └── GlobalUsings.cs
│
└── Lumora.Web/                         # [Layer 4] طبقة العرض والـ MVC (Presentation Layer — .NET 10)
    ├── Program.cs                      # إعداد الـ Middleware Pipeline وتطبيق الـ Migrations والـ Seeding تلقائياً
    ├── Extensions/                     # WebServiceExtensions (DI + Identity + RateLimiter + HttpClients),
    │                                   # ClaimsPrincipalExtensions, CartSessionExtensions, PaymentOtpSessionExtensions
    ├── Identity/
    │   └── LumoraClaimsPrincipalFactory.cs # حقن FullName داخل كوكي الهوية Lumora.Auth
    ├── Controllers/                    # Home, Account, Catalog, Verification, Checkout, Dashboard,
    │                                   # Student, Instructor, Admin, AdminCourseApprovals, AdminDashboard,
    │                                   # AdminTaxonomyAndCoupons, AdminUsersManagement, AiChatLesson, AiSupport
    ├── ViewModels/                     # AuthViewModels, CourseBuilderViewModel, EngagementQnaViewModel,
    │                                   # MediaAndQuizBuilderViewModel, StudentEngagementViewModel, Admin/, Student/
    ├── Views/                          # صفحات Razor (.cshtml):
    │   ├── Account/                    # Login, Register, ForgotPassword, ResetPassword, ChangePassword, AccessDenied
    │   ├── Admin/                      # Dashboard, CourseApprovals, UsersManagement, TaxonomyAndCoupons
    │   ├── Catalog/                    # Index, Details
    │   ├── Checkout/                   # Index, Confirmation
    │   ├── Home/                       # Index, HonorCode, Privacy, Security, Terms, Error
    │   ├── Instructor/                 # Dashboard, CourseBuilder, MediaAndQuizBuilder, EngagementQna
    │   ├── Student/                    # Dashboard, MyCourses, CoursePlayer, MyQuizzes, TakeQuiz, QuizResult, QuizHistory, MyCertificates, CertificateDetails
    │   ├── Verification/               # Index (التحقق العام من صحة الشهادات)
    │   ├── Shared/                     # _Layout, _AuthLayout, _StudentLayout, _InstructorLayout, _AdminLayout, _SupportChatWidget, _ValidationScriptsPartial
    │   ├── _ViewImports.cshtml
    │   └── _ViewStart.cshtml
    ├── wwwroot/                        # الملفات الثابتة:
    │   ├── css/                        # lumora-theme.css, public.css, dashboard.css, ai-assistants.css
    │   ├── js/                         # main.js, student-player.js, student-quiz.js, charts-init.js, ai-chat.js
    │   ├── images/                     # شعار وهوية Lumora
    │   └── favicon.ico
    ├── appsettings.json                # قالب إعدادات نظيف (بدون أي أسرار أو كلمات مرور)
    ├── appsettings.Development.json    # [Git-Ignored] إعدادات الجهاز المحلي ومفاتيح التطوير
    └── GlobalUsings.cs
```

---

## مهام الفريق وتوزيع الملفات (Team Domain Ownership)

| اسم الزميل | الدور والمسؤولية | الملفات والمشاريع التي يعمل بها |
| :--- | :--- | :--- |
| **محمد مصطفى** *(Team Leader)* | **Public Website, Auth, Checkout OTP & Integration** | • `AccountController`, `HomeController`, `CatalogController`, `VerificationController`, `CheckoutController`<br>• `Extensions/` (`WebServiceExtensions`, `PaymentOtpSessionExtensions`, `ClaimsPrincipalExtensions`), `LumoraClaimsPrincipalFactory`<br>• إدارة المعمارية والتكامل و`Program.cs` |
| **أحمد محمد** | **Database & Data Access Layer** | • **مشروع `Lumora.Data` بالكامل** (`AppDbContext`, `Configurations/`, `Migrations/`, `Repositories/Implementations/`, `ApplicationUser`)<br>• الكيانات في `Lumora.Core/Models/` |
| **أحمد هاني** | **Admin Layer & Governance** | • `AdminController`, `AdminCourseApprovalsController`, `AdminTaxonomyAndCouponsController`, `AdminUsersManagementController`<br>• `Views/Admin/` وخدمات الإدارة في `Lumora.Services/` |
| **حبيبة خالد** | **Instructor Studio, Media & Quizzes** | • `InstructorController`, `Views/Instructor/`<br>• خدمات بناء الكورسات (`CourseBuilderService`) ورفع الفيديوهات على `Cloudinary` وبنك الأسئلة و`EngagementService` |
| **مريم بدوي** | **Student Layer, Player & Certificates** | • `StudentController`, `Views/Student/`<br>• تشغيل `Video.js` بالروابط الموقّعة، التقدم، الملاحظات، الكويزات (`QuizService`)، التقييمات، والشهادات (`CourseCompletionObservers`) |
| **أسامة ممدوح** | **Dashboards, AI UI & Frontend Polish** | • الـ 3 Dashboards (`AdminDashboardController`, `DashboardService`, `Views/*/Dashboard.cshtml`)<br>• تنسيقات `wwwroot/css/` وسكربتات `wwwroot/js/` ومخططات `Chart.js` |

---

## القواعد الذهبية للعمل على المشروع (Engineering Guidelines)

### 1. إدارة الإعدادات والمفاتيح السرية (Secrets Hygiene)
- **ممنوع نهائياً** وضع Connection Strings أو API Keys حقيقية داخل `appsettings.json` أو كود C#.
- `appsettings.json` يظل قالباً نظيفاً بقيم فارغة، وتُوضع المفاتيح الحقيقية (`ConnectionStrings:DefaultConnection`, `Cloudinary`, `EmailSettings`, `OpenRouter`) في `Lumora.Web/appsettings.Development.json` (مستثنى تلقائياً في `.gitignore`) أو عبر `.NET User Secrets`:
  ```json
  "ConnectionStrings": {
    "DefaultConnection": "Server=.;Database=LumoraDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
  }
  ```

### 2. إدارة المايجريشنز (Database Migrations)
- **أحمد محمد** هو المسؤول الأساسي عن إصدار وتنسيق المايجريشنز (`Add-Migration`) لتجنب تعارض التواريخ والـ Snapshot.
- عند تشغيل التطبيق، ينفذ `Program.cs` تلقائياً `MigrateAsync()` و`SeedIdentityAsync()` و`SeedAsync()`.

### 3. إضافة خدمات أو Repositories جديدة (Modular DI)
- عرّف الـ Interface داخل `Lumora.Core/Services/Interfaces/` أو `Lumora.Core/Repositories/Interfaces/`.
- اكتب الـ Implementation داخل `Lumora.Services/` أو `Lumora.Data/`.
- سجّل الخدمة في الطبقة الخاصة بها (`Lumora.Data/DependencyInjection.cs` أو `Lumora.Services/DependencyInjection.cs` أو `Lumora.Web/Extensions/WebServiceExtensions.cs`) بدلاً من تكديس `Program.cs`.

### 4. معايير الأمان والتحقق في الـ Controllers
- احمِ جميع الـ Controllers المحمية بـ `[Authorize(Roles = ...)]` وجميع الـ POST Actions بـ `[ValidateAntiForgeryToken]`.
- لا تقبل `studentId` أو `instructorId` أو `adminId` من Query String أو Form Input — استخرج الهوية دائماً من السيرفر عبر `User.GetUserId()`.

### 5. التعامل مع الـ Git
- قبل بدء أي تعديل: `git pull origin main`.
- اشتغل على Feature Branch واضح (مثل `feature/...` أو `fix/...`)، وتأكد قبل الدمج من نجاح البناء:
  ```powershell
  dotnet build "Lumora project/Lumora.sln"
  ```

---

## كيفية تشغيل المشروع محلياً (How to Run)
1. تأكد من تشغيل SQL Server وضبط `appsettings.Development.json`.
2. افتح [Lumora.sln](file:///D:/Lumora%20%E2%80%94%20Learn%20Beyond%20Limits/Lumora%20project/Lumora.sln) واجعل **`Lumora.Web`** هو الـ Startup Project، أو نفّذ في Terminal:
   ```powershell
   dotnet run --project "Lumora project/Lumora.Web/Lumora.Web.csproj"
   ```
3. افتح المتصفح على: **`http://localhost:5000`**

---
*Lumora Learning Platform — Learn Beyond Limits*  
*DEPI Round 5 | Digital Egypt Pioneers Initiative | Team Code Raiders*
