# Lumora — Learn Beyond Limits

> **Enterprise Interactive E-Learning Platform with Verifiable Credentials, Protected Cloud Video Streaming, and AI Learning Assistants.**  
> **DEPI Round 5 — Full-Stack .NET Web Development (`AST · CAI5_SWD5_S6`) | Team Code Raiders**  
> **Live Deployment:** http://lumora-lbl.runasp.net/  
> **Documentation & Deliverables Repo:** https://github.com/Mohamedmostafa110/lumora-learning-platform

---

## Architecture Overview

The solution follows a strict **4-Project N-Tier Layered Architecture** (`.NET 10`) enforcing Separation of Concerns (SoC), Dependency Inversion, and enterprise design patterns:

```text
[ Presentation Tier ]   Lumora.Web       ──▶ Controllers, ViewModels, Razor Views, Identity RBAC, wwwroot
        │
        ▼
[ Business Logic Tier ] Lumora.Services  ──▶ Domain Services, Strategy & Observer Patterns, Cloud/AI/Email/PDF Adapters
        │
        ▼
[ Data Access Tier ]    Lumora.Data      ──▶ AppDbContext (IdentityDbContext), Fluent API, Migrations, Repositories, Unit of Work
        │
        ▼
[ Core Domain Tier ]    Lumora.Core      ──▶ 32 Domain Entities, Enums, DTOs, Constants, Exceptions, Interfaces (Zero Infra Dependencies)
        │
        ▼
[ Database Tier ]       SQL Server       ──▶ Entity Framework Core 10 (LumoraDb)
```

### Implemented Design Patterns
- **Repository Pattern:** `IGenericRepository<T>` + 11 specialized domain repositories (`ICourseRepository`, `IOrderRepository`, `IEnrollmentRepository`, `ICertificateRepository`, etc.)
- **Unit of Work Pattern:** `IUnitOfWork` coordinating atomic multi-table commits and transactions across checkout, enrollment, and assessment workflows
- **Dependency Injection (IoC):** Modular registration via `AddDataLayer()`, `AddServicesLayer()`, and `AddWebLayer()`
- **Strategy Pattern:** `DiscountStrategies` (`Percentage` & `FixedAmount` coupon discounts)
- **Observer Pattern:** `CourseCompletionObservers` triggering automated `iTextSharp` PDF certificate issuance and email notification at 100% completion + passed quizzes

---

## Solution Structure (`Lumora project/Lumora.sln`)

```text
Lumora project/
├── Lumora.sln / Lumora.slnx
├── Lumora.Core/                     # Domain Entities, Enums, DTOs, Interfaces, Common
│   ├── Common/                      # PlatformConstants, BusinessExceptions, DuplicatePurchaseException
│   ├── DTOs/                        # Admin, Ai, Certificates, Courses, Dashboard, Engagement, Home, MediaQuizzes, Orders, Quizzes, Student
│   ├── Models/                      # 32 Domain Entities + 11 Enums (CourseStatus, DiscountType, QuestionType, etc.)
│   ├── Repositories/Interfaces/     # IGenericRepository, IUnitOfWork + 10 specialized repository contracts
│   └── Services/Interfaces/         # 20 service interfaces (Catalog, Checkout, CourseBuilder, AI, Admin, Student, Email...)
│
├── Lumora.Data/                     # Data Access Layer (EF Core 10 + SQL Server)
│   ├── DependencyInjection.cs       # AddDataLayer() registration
│   ├── Data/                        # AppDbContext (32 DbSets), DbSeeder, Configurations/ (Fluent API)
│   ├── Identity/                    # ApplicationUser (linked 1-to-1 with Student, Instructor, Admin profiles)
│   ├── Migrations/                  # EF Core schema migrations (auto-applied on startup)
│   └── Repositories/Implementations/# GenericRepository, UnitOfWork + specialized repositories
│
├── Lumora.Services/                 # Business Logic Layer & External Integrations
│   ├── DependencyInjection.cs       # AddServicesLayer() registration
│   ├── Infrastructure/
│   │   ├── Email/                   # BrevoEmailService (Brevo v3 transactional email API)
│   │   ├── Payments/                # StripePaymentGateway (Test Mode)
│   │   ├── Pdf/                     # PdfCertificateGenerator (iTextSharp A4 certificates)
│   │   └── Storage/                 # CloudinaryStorageService (chunked upload & signed URLs) + TranscriptClean
│   └── Services/
│       ├── Implementations/         # CourseCatalog, Checkout, CourseBuilder, MediaQuiz, Quiz, StudentLearning, AI & Admin services
│       ├── Strategies/              # DiscountStrategies (Strategy Pattern)
│       └── Observers/               # CourseCompletionObservers (Observer Pattern)
│
└── Lumora.Web/                      # Presentation Layer (ASP.NET Core MVC — .NET 10)
    ├── Program.cs                   # Middleware pipeline, auto-migration & seeding
    ├── Extensions/                  # WebServiceExtensions, ClaimsPrincipalExtensions, CartSessionExtensions, PaymentOtpSessionExtensions
    ├── Identity/                    # LumoraClaimsPrincipalFactory
    ├── Controllers/                 # Home, Account, Catalog, Verification, Checkout, Dashboard, Student, Instructor, Admin* (4), Ai* (2)
    ├── ViewModels/                  # Strongly-typed UI ViewModels (Auth, CourseBuilder, Admin/, Student/, etc.)
    ├── Views/                       # Razor Views (.cshtml) with Bootstrap 5.3 & role-specific layouts
    └── wwwroot/                     # CSS (lumora-theme, public, dashboard, ai-assistants), JS (main, student-player, student-quiz, charts-init, ai-chat), images
```

> For a detailed team engineering guide and full file inventory, see [FILE_STRUCTURE.md](FILE_STRUCTURE.md).

---

## Key Capabilities & Security

- **Guest & Anti-Fraud Verification:** Live landing metrics, multi-facet catalog search/filtering, syllabus & signed preview playback, and public certificate authenticity verification (`LUM-YYYY-XXXXXXXX`) at `/Verification`.
- **Authentication & RBAC:** ASP.NET Core Identity (`Student`, `Instructor`, `Admin` roles), `HttpOnly` `Lumora.Auth` cookies (`SameSite=Lax`), 5-attempt account lockout (15 min), strict server-side user resolution via `User.GetUserId()` (IDOR protection), and `@Html.AntiForgeryToken()` on all state-changing forms.
- **Commerce & Email OTP Checkout:** Duplicate-purchase prevention, Strategy-pattern coupon evaluation, deterministic cart-signature integrity check, and SHA-256 salted 6-digit Email OTP verification (`Brevo` v3 API) with atomic `UnitOfWork` commits.
- **Media, Assessments & Certification:** Chunked MP4 uploads (up to 100 MB) to `Cloudinary`, time-limited signed streaming inside a responsive 16:9 `Video.js` player, notes, timestamp bookmarks, 4-type auto-graded quizzes (`SingleChoice`, `MultipleChoice`, `TrueFalse`, `ShortAnswer`), and sub-3-second `iTextSharp` PDF certificate generation (`257 ms` verified).
- **AI Learning Assistants:**
  - **Lesson AI Assistant (`/AiChatLesson`):** Grounded strictly in cleaned lesson transcripts (`TranscriptClean`), gated by active enrollment and 500-char prompt limits.
  - **Platform Support AI (`/AiSupport`):** Public catalog & promotion Q&A backed by a 3-minute `IMemoryCache` and HTTP `429` rate limiting.
- **Instructor & Admin Governance:** Draft → `PendingApproval` → `Published` / `Rejected` workflow with `APPROVAL_EVENT` audit logs, user suspension via Identity Lockout, taxonomy/coupon management, and `Chart.js` KPI dashboards.

---

## Getting Started (Local Development)

### 1. Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/)
- [Microsoft SQL Server](https://www.microsoft.com/sql-server) (LocalDB, MSSQLSERVER, or SQLEXPRESS)
- Visual Studio 2022/2026 or VS Code

### 2. Configure Local Settings (Secrets Excluded from Git)
`Lumora.Web/appsettings.json` is kept as a clean template with empty secret placeholders.  
Create `Lumora project/Lumora.Web/appsettings.Development.json` (ignored by `.gitignore`) or configure `.NET User Secrets` with:
- `ConnectionStrings:DefaultConnection` (your local SQL Server instance)
- `Cloudinary` (`CloudName`, `ApiKey`, `ApiSecret`)
- `EmailSettings` (`ApiKey`, `FromEmail`, `FromName` for Brevo)
- `OpenRouter` (`ApiKey`, `Model`)

### 3. Build & Run
```powershell
dotnet build "Lumora project/Lumora.sln"
dotnet run --project "Lumora project/Lumora.Web/Lumora.Web.csproj"
```
On startup, `Program.cs` automatically runs `Database.MigrateAsync()` and `DbSeeder.SeedIdentityAsync()` + `DbSeeder.SeedAsync()` to prepare the schema, roles, and baseline data, then launches at **`http://localhost:5000`**.

### Default QA Seed Accounts
| Role | Email | Password |
| :--- | :--- | :--- |
| **Admin** | `ahmedhany@gmail.com` | `Lumora@1` |
| **Instructor** | `habibakhaled@gmail.com` | `Lumora@2` |
| **Student** | `mariembadawy@gmail.com` | `Lumora@3` |

---

## Version Control & Quality Assurance

- **Branching Workflow:** Feature Branching (`feature/*`, `improvement/*`, `fix/*`, and role-specific branches) integrated into `main` with descriptive commit history.
- **QA & Verification Results:**
  - `36 / 36` End-to-End functional & security test scenarios passed (`100%`)
  - `47 / 47` Automated `xUnit` + `Moq` tests passed (`1.96s`)
  - `8 / 8` Tracked defects resolved (`0` open bugs)

---

## Team Members (Code Raiders)

| Member | ID | Role & Domain |
| :--- | :---: | :--- |
| **Mohamed Mostafa Sileem Ibrahim** | `21161803` | **Team Leader** — Public Website, Identity & RBAC, Checkout OTP, Architecture & Integration |
| **Ahmed Mohammed Abdelfattah Mohammed** | `21147537` | Database & EF Core (`AppDbContext`, Migrations, Seeding, Repositories & Unit of Work) |
| **Ahmed Hany Mohamed Allam** | `21060002` | Admin Governance (Course Approvals, Audit Logs, User Management, Taxonomy & Coupons) |
| **Habiba Khaled Fathallah Ebrahim** | `21132559` | Instructor Studio (Course Builder, Cloudinary Uploads, Quizzes & Q&A) |
| **Mariem Badwey Abdelsatar Ali** | `21171234` | Student Layer (Video.js Player, Progress, Notes, Bookmarks, Quizzes, Reviews & Certificates) |
| **Osama Mamdouh Saber Abdelnaeem** | `21039424` | Analytics & UI (Student, Instructor & Admin Dashboards with `Chart.js` & Responsive UX) |

---
&copy; 2026 Lumora Team (Code Raiders — DEPI Round 5). All Rights Reserved.
