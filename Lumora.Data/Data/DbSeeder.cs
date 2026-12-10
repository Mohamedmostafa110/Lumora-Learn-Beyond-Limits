using Lumora.Common.Constants;
using Lumora.Data.Identity;
using Lumora.Models;
using Lumora.Models.Enums;
using Lumora.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Lumora.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(IUnitOfWork uow)
        {
            if (await uow.Courses.CountAsync() > 0)
                return;

            var now = DateTime.UtcNow;

            // ══════════════════════════════════════
            // 1. CATEGORIES (8)
            // ══════════════════════════════════════
            var catDev      = new Category { Name = "Web Development" };
            var catCloud    = new Category { Name = "Cloud & DevOps" };
            var catData     = new Category { Name = "Data Science & AI" };
            var catMobile   = new Category { Name = "Mobile Development" };
            var catDesign   = new Category { Name = "UI/UX Design" };
            var catSecurity = new Category { Name = "Cybersecurity" };
            var catDb       = new Category { Name = "Database & SQL" };
            var catBusiness = new Category { Name = "Business & Management" };

            // ══════════════════════════════════════
            // 2. TAGS (15)
            // ══════════════════════════════════════
            var tagDotNet   = new Tag { Name = ".NET 10" };
            var tagArch     = new Tag { Name = "Clean Architecture" };
            var tagDocker   = new Tag { Name = "Docker" };
            var tagAzure    = new Tag { Name = "Azure" };
            var tagReact    = new Tag { Name = "React" };
            var tagPython   = new Tag { Name = "Python" };
            var tagML       = new Tag { Name = "Machine Learning" };
            var tagSql      = new Tag { Name = "SQL Server" };
            var tagK8s      = new Tag { Name = "Kubernetes" };
            var tagFigma    = new Tag { Name = "Figma" };
            var tagFlutter  = new Tag { Name = "Flutter" };
            var tagTs       = new Tag { Name = "TypeScript" };
            var tagNode     = new Tag { Name = "Node.js" };
            var tagSec      = new Tag { Name = "Ethical Hacking" };
            var tagNext     = new Tag { Name = "Next.js" };

            // ══════════════════════════════════════
            // 3. USERS (2 Admins · 6 Instructors · 15 Students)
            // ══════════════════════════════════════
            var admin = new Admin
            {
                FullName        = "Lumora System Administrator",
                Email           = "admin@lumora.com",
                AccountStatus   = AccountStatus.Active,
                EmailVerifiedAt = now.AddDays(-90)
            };
            var admin2 = new Admin
            {
                FullName        = "Salma Mansour",
                Email           = "s.mansour@lumora.com",
                AccountStatus   = AccountStatus.Active,
                EmailVerifiedAt = now.AddDays(-75)
            };

            var instructor1 = new Instructor { FullName = "Eng. Mohamed Adel",  Email = "m.adel@lumora.com",    AccountStatus = AccountStatus.Active, EmailVerifiedAt = now.AddDays(-85) };
            var instructor2 = new Instructor { FullName = "Dr. Sara Khaled",    Email = "s.khaled@lumora.com",  AccountStatus = AccountStatus.Active, EmailVerifiedAt = now.AddDays(-70) };
            var instructor3 = new Instructor { FullName = "Omar Fathy",         Email = "o.fathy@lumora.com",   AccountStatus = AccountStatus.Active, EmailVerifiedAt = now.AddDays(-60) };
            var instructor4 = new Instructor { FullName = "Youssef Nabil",      Email = "y.nabil@lumora.com",   AccountStatus = AccountStatus.Active, EmailVerifiedAt = now.AddDays(-55) };
            var instructor5 = new Instructor { FullName = "Laila Ibrahim",      Email = "l.ibrahim@lumora.com", AccountStatus = AccountStatus.Active, EmailVerifiedAt = now.AddDays(-50) };
            var instructor6 = new Instructor { FullName = "Tarek El-Masry",     Email = "t.masry@lumora.com",   AccountStatus = AccountStatus.Active, EmailVerifiedAt = now.AddDays(-40) };

            var student1  = new Student { StudentId = "1", FullName = "Ahmed Hassan",    Email = "ahmed.hassan@example.com",  AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-85), CreatedAt = now.AddDays(-85) };
            var student2  = new Student { StudentId = "2", FullName = "Nour El-Din",     Email = "nour.eldin@example.com",    AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-70), CreatedAt = now.AddDays(-70) };
            var student3  = new Student { StudentId = "3", FullName = "Rania Mostafa",   Email = "rania.m@example.com",       AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-60), CreatedAt = now.AddDays(-60) };
            var student4  = new Student { StudentId = "4", FullName = "Kareem Salah",    Email = "kareem.salah@example.com",  AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-55), CreatedAt = now.AddDays(-55) };
            var student5  = new Student { FullName = "Mona Abdelrahman", Email = "mona.abdelrahman@example.com", AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-50), CreatedAt = now.AddDays(-50) };
            var student6  = new Student { FullName = "Hossam El-Sayed",  Email = "hossam.elsayed@example.com",   AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-45), CreatedAt = now.AddDays(-45) };
            var student7  = new Student { FullName = "Yasmine Tarek",    Email = "yasmine.tarek@example.com",    AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-42), CreatedAt = now.AddDays(-42) };
            var student8  = new Student { FullName = "Ziad Mahmoud",     Email = "ziad.mahmoud@example.com",     AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-38), CreatedAt = now.AddDays(-38) };
            var student9  = new Student { FullName = "Farah Gamal",      Email = "farah.gamal@example.com",      AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-33), CreatedAt = now.AddDays(-33) };
            var student10 = new Student { FullName = "Mostafa Reda",     Email = "mostafa.reda@example.com",     AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-28), CreatedAt = now.AddDays(-28) };
            var student11 = new Student { FullName = "Dina Samir",       Email = "dina.samir@example.com",       AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-24), CreatedAt = now.AddDays(-24) };
            var student12 = new Student { FullName = "Ali Magdy",        Email = "ali.magdy@example.com",        AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-19), CreatedAt = now.AddDays(-19) };
            var student13 = new Student { FullName = "Nada Ashraf",      Email = "nada.ashraf@example.com",      AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-14), CreatedAt = now.AddDays(-14) };
            var student14 = new Student { FullName = "Bassem Adel",      Email = "bassem.adel@example.com",      AccountStatus = AccountStatus.Active,    EmailVerifiedAt = now.AddDays(-9),  CreatedAt = now.AddDays(-9)  };
            var student15 = new Student { FullName = "Heba Fouad",       Email = "heba.fouad@example.com",       AccountStatus = AccountStatus.Suspended, EmailVerifiedAt = now.AddDays(-30), CreatedAt = now.AddDays(-30) };

            // ══════════════════════════════════════
            // 4. COUPONS (6)
            // ══════════════════════════════════════
            var coupon1 = new Coupon { Code = "LUMORA20",  DiscountType = DiscountType.Percentage,  DiscountValue = 20m,  ValidFrom = now.AddDays(-60), ValidTo = now.AddDays(60),  Status = CouponStatus.Active };
            var coupon2 = new Coupon { Code = "FLAT100",   DiscountType = DiscountType.FixedAmount, DiscountValue = 100m, ValidFrom = now.AddDays(-45), ValidTo = now.AddDays(365), Status = CouponStatus.Active };
            var coupon3 = new Coupon { Code = "WELCOME50", DiscountType = DiscountType.Percentage,  DiscountValue = 50m,  ValidFrom = now.AddDays(-20), ValidTo = now.AddDays(45),  Status = CouponStatus.Active };
            var coupon4 = new Coupon { Code = "DEV150",    DiscountType = DiscountType.FixedAmount, DiscountValue = 150m, ValidFrom = now.AddDays(-15), ValidTo = now.AddDays(25),  Status = CouponStatus.Active };
            var coupon5 = new Coupon { Code = "SUMMER25",  DiscountType = DiscountType.Percentage,  DiscountValue = 25m,  ValidFrom = now.AddDays(-90), ValidTo = now.AddDays(-10), Status = CouponStatus.Expired };
            var coupon6 = new Coupon { Code = "VIP90",     DiscountType = DiscountType.Percentage,  DiscountValue = 90m,  ValidFrom = now.AddDays(-30), ValidTo = now.AddDays(30),  Status = CouponStatus.Disabled };
            var coupon7 = new Coupon { Code = "LUMORA100", DiscountType = DiscountType.Percentage,  DiscountValue = 80m,  ValidFrom = now.AddDays(-1),  ValidTo = now.AddDays(21),  Status = CouponStatus.Active };

            // ══════════════════════════════════════
            // 5. COURSES (12) + SECTIONS & LESSONS
            // ══════════════════════════════════════

            // --- COURSE 1: .NET Microservices (Published, Advanced, 1200 EGP - 200 discount) ---
            var course1 = new Course
            {
                Title       = "Mastering .NET 10 & Microservices Architecture",
                Description = "A complete guide to enterprise backend with .NET 10, Docker, and Azure.",
                Difficulty  = Difficulty.Advanced,
                Price       = 1200.00m,
                Discount    = 200.00m,
                Status      = CourseStatus.Published,
                CreatedAt   = now.AddDays(-80),
                PublishedAt = now.AddDays(-75),
                Instructor  = instructor1,
                CourseCategories = new List<CourseCategory> { new() { Category = catDev }, new() { Category = catCloud } },
                CourseTags       = new List<CourseTag> { new() { Tag = tagDotNet }, new() { Tag = tagArch }, new() { Tag = tagDocker }, new() { Tag = tagAzure } },
                ApprovalEvents   = new List<ApprovalEvent>
                {
                    new() { Admin = admin, Decision = ApprovalDecision.Approved, ReviewedAt = now.AddDays(-75) }
                },
                Announcements = new List<Announcement>
                {
                    new() { Title = "Welcome to the Course!", Body = "Hi everyone, excited to have you on board. We start with architecture fundamentals.", PublishedAt = now.AddDays(-75), Instructor = instructor1 },
                    new() { Title = "New Section Added: Azure Deployment", Body = "We just added a brand-new section on deploying microservices to Azure Kubernetes Service.", PublishedAt = now.AddDays(-12), Instructor = instructor1 }
                }
            };
            var c1s1 = MakeSection(course1, "Module 1: Architecture & Project Setup", 1, out var c1s1Lessons,
                "Welcome & Course Overview", "N-Tier vs Clean Architecture", "Domain-Driven Design Basics");
            var c1s2 = MakeSection(course1, "Module 2: Advanced EF Core 10", 2, out var c1s2Lessons,
                "Fluent API & Value Conversions", "Unit of Work & Repository Pattern", "Migrations & Seed Strategies", "Query Optimization & Interceptors");
            var c1s3 = MakeSection(course1, "Module 3: Docker & Container Orchestration", 3, out var c1s3Lessons,
                "Introduction to Docker", "Docker Compose for .NET Apps", "Health Checks & Logging");
            course1.Sections = new List<Section> { c1s1, c1s2, c1s3 };

            var q1 = MakeQuiz(course1, c1s2, "Module 2 Assessment: EF Core", 80m,
                ("What is the recommended pattern to coordinate multiple repositories in a single transaction?", QuestionType.SingleChoice, "Unit of Work ensures all repositories share the same DbContext transaction.", 1, null, new[] { ("Unit of Work", true), ("Singleton", false), ("Factory Method", false), ("Observer", false) }),
                ("Which EF Core method maps an enum property to a string column?", QuestionType.SingleChoice, "HasConversion<string>() stores enum names instead of integers.", 2, null, new[] { ("HasConversion<string>()", true), ("ToTable()", false), ("HasMaxLength()", false), ("IsRequired()", false) }),
                ("AsNoTracking() improves read query performance when entities are not updated.", QuestionType.TrueFalse, "Change tracking is skipped for read-only queries.", 3, null, new[] { ("True", true), ("False", false) }),
                ("List two benefits of separating read and write models.", QuestionType.ShortAnswer, "Independent scaling and tailored query projections.", 4, "Independent scaling and tailored query projections", Array.Empty<(string, bool)>()));
            var q2 = MakeQuiz(course1, c1s3, "Module 3 Assessment: Docker", 75m,
                ("Which file defines multi-container Docker applications?", QuestionType.SingleChoice, "docker-compose.yml orchestrates multiple services.", 1, null, new[] { ("docker-compose.yml", true), ("Dockerfile", false), ("package.json", false), (".dockerignore", false) }),
                ("Multi-stage builds reduce final container image size.", QuestionType.TrueFalse, "Build SDK layers are discarded from the runtime image.", 2, null, new[] { ("True", true), ("False", false) }),
                ("Select valid Docker networking drivers.", QuestionType.MultipleChoice, "bridge, host, and overlay are built-in Docker network drivers.", 3, null, new[] { ("bridge", true), ("host", true), ("overlay", true), ("tunnel-x", false) }),
                ("Why should you run containers as a non-root user?", QuestionType.ShortAnswer, "Minimizes privilege escalation risk in production.", 4, "Minimizes privilege escalation risk in production", Array.Empty<(string, bool)>()));
            course1.Quizzes = new List<Quiz> { q1, q2 };

            // --- COURSE 2: Python & ML (Published, Intermediate, 900 EGP) ---
            var course2 = new Course
            {
                Title       = "Python for Machine Learning A-Z",
                Description = "From Python basics to production-ready ML models using scikit-learn and TensorFlow.",
                Difficulty  = Difficulty.Intermediate,
                Price       = 900.00m,
                Discount    = 0m,
                Status      = CourseStatus.Published,
                CreatedAt   = now.AddDays(-70),
                PublishedAt = now.AddDays(-65),
                Instructor  = instructor2,
                CourseCategories = new List<CourseCategory> { new() { Category = catData } },
                CourseTags       = new List<CourseTag> { new() { Tag = tagPython }, new() { Tag = tagML } },
                ApprovalEvents   = new List<ApprovalEvent>
                {
                    new() { Admin = admin,  Decision = ApprovalDecision.Rejected, ReviewedAt = now.AddDays(-68) },
                    new() { Admin = admin2, Decision = ApprovalDecision.Approved, ReviewedAt = now.AddDays(-65) }
                },
                Announcements = new List<Announcement>
                {
                    new() { Title = "Dataset Repository Updated", Body = "All CSV datasets for Module 2 and 3 are now available in the course resources.", PublishedAt = now.AddDays(-30), Instructor = instructor2 }
                }
            };
            var c2s1 = MakeSection(course2, "Part 1: Python Foundations", 1, out var c2s1Lessons,
                "Python Setup & Virtual Environments", "Data Types, Lists & Dictionaries", "List Comprehensions & Lambdas");
            var c2s2 = MakeSection(course2, "Part 2: Data Wrangling with Pandas", 2, out var c2s2Lessons,
                "DataFrames & Series", "Handling Missing Values", "GroupBy & Merging Datasets");
            var c2s3 = MakeSection(course2, "Part 3: Supervised Learning", 3, out var c2s3Lessons,
                "Linear Regression Deep Dive", "Decision Trees & Random Forests", "Model Evaluation & Cross-Validation");
            course2.Sections = new List<Section> { c2s1, c2s2, c2s3 };

            var q3 = MakeQuiz(course2, c2s3, "Supervised Learning Quiz", 70m,
                ("Which metric is best suited for imbalanced binary classification?", QuestionType.SingleChoice, "F1-score or PR-AUC handles class imbalance better than raw accuracy.", 1, null, new[] { ("F1-score", true), ("Raw Accuracy", false), ("Mean Squared Error", false), ("R-Squared", false) }),
                ("Random Forest reduces overfitting compared to a single Decision Tree.", QuestionType.TrueFalse, "Bagging across multiple trees reduces variance.", 2, null, new[] { ("True", true), ("False", false) }),
                ("Select techniques used to prevent overfitting.", QuestionType.MultipleChoice, "Cross-validation, regularization, and early stopping help prevent overfitting.", 3, null, new[] { ("Cross-validation", true), ("Regularization", true), ("Early stopping", true), ("Removing training data", false) }),
                ("Explain the bias-variance tradeoff in one sentence.", QuestionType.ShortAnswer, "Balancing underfitting (high bias) against overfitting (high variance).", 4, "Balancing underfitting against overfitting", Array.Empty<(string, bool)>()));
            course2.Quizzes = new List<Quiz> { q3 };

            // --- COURSE 3: React & Next.js (PendingApproval, Intermediate, 850 EGP - 50 discount) ---
            var course3 = new Course
            {
                Title       = "React 19 & Next.js 15: Full-Stack Mastery",
                Description = "Build blazing-fast full-stack apps with React Server Components and Next.js 15.",
                Difficulty  = Difficulty.Intermediate,
                Price       = 850.00m,
                Discount    = 50.00m,
                Status      = CourseStatus.PendingApproval,
                CreatedAt   = now.AddDays(-5),
                Instructor  = instructor3,
                CourseCategories = new List<CourseCategory> { new() { Category = catDev }, new() { Category = catMobile } },
                CourseTags       = new List<CourseTag> { new() { Tag = tagReact }, new() { Tag = tagNext }, new() { Tag = tagTs } },
                ApprovalEvents   = new List<ApprovalEvent>()
            };
            var c3s1 = MakeSection(course3, "Chapter 1: React Fundamentals Revisited", 1, out _,
                "JSX, Components & Hooks Refresher", "React Server Components Explained");
            var c3s2 = MakeSection(course3, "Chapter 2: Next.js App Router", 2, out _,
                "File-Based Routing & Layouts", "Server Actions & Data Mutations");
            course3.Sections = new List<Section> { c3s1, c3s2 };

            // --- COURSE 4: Git & GitHub (Published, Beginner, FREE) ---
            var course4 = new Course
            {
                Title       = "Git & GitHub Essentials for Beginners",
                Description = "Master version control, branching, pull requests, and team collaboration for free.",
                Difficulty  = Difficulty.Beginner,
                Price       = 0m,
                Discount    = 0m,
                Status      = CourseStatus.Published,
                CreatedAt   = now.AddDays(-65),
                PublishedAt = now.AddDays(-62),
                Instructor  = instructor1,
                CourseCategories = new List<CourseCategory> { new() { Category = catDev }, new() { Category = catCloud } },
                CourseTags       = new List<CourseTag> { new() { Tag = tagArch } },
                ApprovalEvents   = new List<ApprovalEvent>
                {
                    new() { Admin = admin, Decision = ApprovalDecision.Approved, ReviewedAt = now.AddDays(-62) }
                },
                Announcements = new List<Announcement>
                {
                    new() { Title = "Live Q&A This Friday", Body = "Join us for a 45-minute live session on resolving merge conflicts cleanly.", PublishedAt = now.AddDays(-18), Instructor = instructor1 }
                }
            };
            var c4s1 = MakeSection(course4, "Getting Started with Git", 1, out var c4s1Lessons,
                "Installing Git & Configuring Identity", "Init, Stage & Commit Workflow");
            var c4s2 = MakeSection(course4, "Branching & Merging", 2, out var c4s2Lessons,
                "Creating & Switching Branches", "Resolving Merge Conflicts");
            var c4s3 = MakeSection(course4, "Collaborating on GitHub", 3, out var c4s3Lessons,
                "Pull Requests & Code Reviews", "Forking & Open Source Workflows");
            course4.Sections = new List<Section> { c4s1, c4s2, c4s3 };

            var q4 = MakeQuiz(course4, c4s2, "Git Branching Checkpoint", 70m,
                ("Which command creates and switches to a new branch in one step?", QuestionType.SingleChoice, "git checkout -b <name> or git switch -c <name> creates and switches.", 1, null, new[] { ("git switch -c", true), ("git branch -d", false), ("git merge", false), ("git status", false) }),
                ("git rebase rewrites commit history.", QuestionType.TrueFalse, "Rebasing replays commits onto a new base commit.", 2, null, new[] { ("True", true), ("False", false) }),
                ("What is the difference between git fetch and git pull?", QuestionType.ShortAnswer, "fetch downloads changes without merging; pull fetches and merges/rebases.", 3, "fetch downloads without merging; pull fetches and merges", Array.Empty<(string, bool)>()));
            course4.Quizzes = new List<Quiz> { q4 };

            // --- COURSE 5: Flutter & Dart (Published, Intermediate, 750 EGP - 100 discount) ---
            var course5 = new Course
            {
                Title       = "Flutter & Dart: Cross-Platform Mobile Apps",
                Description = "Build native iOS and Android apps from a single codebase using Flutter and BLoC.",
                Difficulty  = Difficulty.Intermediate,
                Price       = 750.00m,
                Discount    = 100.00m,
                Status      = CourseStatus.Published,
                CreatedAt   = now.AddDays(-58),
                PublishedAt = now.AddDays(-54),
                Instructor  = instructor4,
                CourseCategories = new List<CourseCategory> { new() { Category = catMobile } },
                CourseTags       = new List<CourseTag> { new() { Tag = tagFlutter } },
                ApprovalEvents   = new List<ApprovalEvent>
                {
                    new() { Admin = admin2, Decision = ApprovalDecision.Approved, ReviewedAt = now.AddDays(-54) }
                },
                Announcements = new List<Announcement>
                {
                    new() { Title = "Flutter 3.27 Compatibility", Body = "All starter templates have been upgraded to the latest stable Flutter SDK.", PublishedAt = now.AddDays(-20), Instructor = instructor4 }
                }
            };
            var c5s1 = MakeSection(course5, "Dart Language Essentials", 1, out var c5s1Lessons,
                "Null Safety & Type System", "Async/Await & Streams in Dart");
            var c5s2 = MakeSection(course5, "Flutter Widgets & Layouts", 2, out var c5s2Lessons,
                "Stateless vs Stateful Widgets", "Responsive UI with Flex & MediaQuery", "Navigation 2.0 & GoRouter");
            var c5s3 = MakeSection(course5, "State Management with BLoC", 3, out var c5s3Lessons,
                "Events, States & Cubits", "Testing BLoC Components");
            course5.Sections = new List<Section> { c5s1, c5s2, c5s3 };

            var q5 = MakeQuiz(course5, c5s2, "Flutter Widgets Quiz", 75m,
                ("Which widget is immutable once built?", QuestionType.SingleChoice, "StatelessWidget cannot mutate internal state after build.", 1, null, new[] { ("StatelessWidget", true), ("StatefulWidget", false), ("InheritedNotifier", false), ("StreamBuilder", false) }),
                ("Keys help Flutter preserve widget state when reordering lists.", QuestionType.TrueFalse, "Keys identify widgets across rebuilds in the element tree.", 2, null, new[] { ("True", true), ("False", false) }),
                ("Select valid layout widgets in Flutter.", QuestionType.MultipleChoice, "Row, Column, and Stack are core layout widgets.", 3, null, new[] { ("Row", true), ("Column", true), ("Stack", true), ("HttpClient", false) }),
                ("When would you choose Cubit over full BLoC?", QuestionType.ShortAnswer, "When simple method-driven state transitions suffice without explicit event classes.", 4, "Simpler state transitions without explicit event classes", Array.Empty<(string, bool)>()));
            course5.Quizzes = new List<Quiz> { q5 };

            // --- COURSE 6: UI/UX Design with Figma (Published, Beginner, 600 EGP) ---
            var course6 = new Course
            {
                Title       = "UI/UX Design Fundamentals with Figma",
                Description = "Learn user research, wireframing, design systems, and interactive prototyping in Figma.",
                Difficulty  = Difficulty.Beginner,
                Price       = 600.00m,
                Discount    = 0m,
                Status      = CourseStatus.Published,
                CreatedAt   = now.AddDays(-50),
                PublishedAt = now.AddDays(-47),
                Instructor  = instructor5,
                CourseCategories = new List<CourseCategory> { new() { Category = catDesign }, new() { Category = catBusiness } },
                CourseTags       = new List<CourseTag> { new() { Tag = tagFigma } },
                ApprovalEvents   = new List<ApprovalEvent>
                {
                    new() { Admin = admin, Decision = ApprovalDecision.Approved, ReviewedAt = now.AddDays(-47) }
                },
                Announcements = new List<Announcement>
                {
                    new() { Title = "Free Design System Kit Included", Body = "Download the Lumora Figma UI Kit from Lesson 1 resources.", PublishedAt = now.AddDays(-40), Instructor = instructor5 }
                }
            };
            var c6s1 = MakeSection(course6, "UX Research & Wireframing", 1, out var c6s1Lessons,
                "User Personas & Journey Maps", "Low-Fidelity Wireframes");
            var c6s2 = MakeSection(course6, "Visual Design & Typography", 2, out var c6s2Lessons,
                "Color Theory & Contrast Accessibility", "Grid Systems & Auto Layout");
            var c6s3 = MakeSection(course6, "Components & Prototyping", 3, out var c6s3Lessons,
                "Building Reusable Variants", "Interactive Flows & Handoff");
            course6.Sections = new List<Section> { c6s1, c6s2, c6s3 };

            var q6 = MakeQuiz(course6, c6s2, "Visual Design & Accessibility", 70m,
                ("What is the minimum WCAG AA contrast ratio for normal body text?", QuestionType.SingleChoice, "WCAG AA requires at least 4.5:1 contrast for normal text.", 1, null, new[] { ("4.5:1", true), ("2.0:1", false), ("3.0:1", false), ("1.5:1", false) }),
                ("Auto Layout in Figma adapts frames dynamically when content changes.", QuestionType.TrueFalse, "Auto Layout behaves like CSS Flexbox for responsive components.", 2, null, new[] { ("True", true), ("False", false) }),
                ("Name two benefits of using design tokens.", QuestionType.ShortAnswer, "Consistent theming and easier developer handoff.", 3, "Consistency and faster developer handoff", Array.Empty<(string, bool)>()));
            course6.Quizzes = new List<Quiz> { q6 };

            // --- COURSE 7: Kubernetes & Cloud Native DevOps (Published, Advanced, 1500 EGP - 300 discount) ---
            var course7 = new Course
            {
                Title       = "Kubernetes & Cloud Native DevOps",
                Description = "Production Kubernetes clusters, Helm charts, CI/CD pipelines, and observability.",
                Difficulty  = Difficulty.Advanced,
                Price       = 1500.00m,
                Discount    = 300.00m,
                Status      = CourseStatus.Published,
                CreatedAt   = now.AddDays(-45),
                PublishedAt = now.AddDays(-42),
                Instructor  = instructor1,
                CourseCategories = new List<CourseCategory> { new() { Category = catCloud } },
                CourseTags       = new List<CourseTag> { new() { Tag = tagK8s }, new() { Tag = tagDocker }, new() { Tag = tagAzure } },
                ApprovalEvents   = new List<ApprovalEvent>
                {
                    new() { Admin = admin2, Decision = ApprovalDecision.Approved, ReviewedAt = now.AddDays(-42) }
                },
                Announcements = new List<Announcement>
                {
                    new() { Title = "Helm v3 Lab Guide Added", Body = "Check out the updated Helm deployment manifests in Module 3.", PublishedAt = now.AddDays(-15), Instructor = instructor1 }
                }
            };
            var c7s1 = MakeSection(course7, "Kubernetes Core Architecture", 1, out var c7s1Lessons,
                "Pods, ReplicaSets & Deployments", "Services, Ingress & DNS");
            var c7s2 = MakeSection(course7, "Config, Secrets & Storage", 2, out var c7s2Lessons,
                "ConfigMaps & Secrets Management", "PersistentVolumes & StatefulSets");
            var c7s3 = MakeSection(course7, "Helm & Observability", 3, out var c7s3Lessons,
                "Packaging Apps with Helm", "Prometheus & Grafana Dashboards");
            course7.Sections = new List<Section> { c7s1, c7s2, c7s3 };

            var q7 = MakeQuiz(course7, c7s1, "Kubernetes Core Quiz", 80m,
                ("Which Kubernetes object ensures a specified number of pod replicas are running?", QuestionType.SingleChoice, "ReplicaSet (typically managed by a Deployment) maintains desired pod count.", 1, null, new[] { ("ReplicaSet", true), ("ConfigMap", false), ("Secret", false), ("Ingress", false) }),
                ("A ClusterIP Service exposes a workload directly to the external internet.", QuestionType.TrueFalse, "ClusterIP is internal-only; LoadBalancer or Ingress exposes externally.", 2, null, new[] { ("True", false), ("False", true) }),
                ("Select valid Kubernetes probe types.", QuestionType.MultipleChoice, "livenessProbe, readinessProbe, and startupProbe are supported.", 3, null, new[] { ("livenessProbe", true), ("readinessProbe", true), ("startupProbe", true), ("networkProbe", false) }),
                ("What is the difference between a Deployment and a StatefulSet?", QuestionType.ShortAnswer, "StatefulSets provide stable network identities and persistent storage per pod.", 4, "Stable network identity and persistent storage per pod", Array.Empty<(string, bool)>()));
            course7.Quizzes = new List<Quiz> { q7 };

            // --- COURSE 8: SQL Server Performance Tuning (Published, Intermediate, 800 EGP) ---
            var course8 = new Course
            {
                Title       = "SQL Server Performance Tuning & T-SQL",
                Description = "Execution plans, indexing strategies, partitioning, and high-throughput T-SQL queries.",
                Difficulty  = Difficulty.Intermediate,
                Price       = 800.00m,
                Discount    = 0m,
                Status      = CourseStatus.Published,
                CreatedAt   = now.AddDays(-40),
                PublishedAt = now.AddDays(-36),
                Instructor  = instructor6,
                CourseCategories = new List<CourseCategory> { new() { Category = catDb }, new() { Category = catDev } },
                CourseTags       = new List<CourseTag> { new() { Tag = tagSql } },
                ApprovalEvents   = new List<ApprovalEvent>
                {
                    new() { Admin = admin, Decision = ApprovalDecision.Approved, ReviewedAt = now.AddDays(-36) }
                },
                Announcements = new List<Announcement>
                {
                    new() { Title = "Query Store Walkthrough", Body = "Added a bonus video on diagnosing plan regressions with Query Store.", PublishedAt = now.AddDays(-8), Instructor = instructor6 }
                }
            };
            var c8s1 = MakeSection(course8, "Reading Execution Plans", 1, out var c8s1Lessons,
                "Estimated vs Actual Plans", "Index Scan vs Index Seek");
            var c8s2 = MakeSection(course8, "Indexing Mastery", 2, out var c8s2Lessons,
                "Clustered vs Non-Clustered Indexes", "Covering Indexes & Included Columns");
            var c8s3 = MakeSection(course8, "Locking, Blocking & Deadlocks", 3, out var c8s3Lessons,
                "Isolation Levels & RCSI", "Capturing & Resolving Deadlocks");
            course8.Sections = new List<Section> { c8s1, c8s2, c8s3 };

            var q8 = MakeQuiz(course8, c8s2, "SQL Indexing Assessment", 75m,
                ("How many clustered indexes can a single SQL Server table have?", QuestionType.SingleChoice, "Only one clustered index per table, as it defines physical row order.", 1, null, new[] { ("1", true), ("2", false), ("16", false), ("Unlimited", false) }),
                ("Included columns in a non-clustered index can eliminate key lookups.", QuestionType.TrueFalse, "Covering indexes satisfy the entire query from the index leaf level.", 2, null, new[] { ("True", true), ("False", false) }),
                ("Why can over-indexing hurt write performance?", QuestionType.ShortAnswer, "Every INSERT, UPDATE, or DELETE must also maintain all affected indexes.", 3, "Write operations must update all indexes", Array.Empty<(string, bool)>()));
            course8.Quizzes = new List<Quiz> { q8 };

            // --- COURSE 9: Cybersecurity & Ethical Hacking 101 (Published, Beginner, 500 EGP - 50 discount) ---
            var course9 = new Course
            {
                Title       = "Cybersecurity & Ethical Hacking 101",
                Description = "Network security, OWASP Top 10 vulnerabilities, and defensive hardening practices.",
                Difficulty  = Difficulty.Beginner,
                Price       = 500.00m,
                Discount    = 50.00m,
                Status      = CourseStatus.Published,
                CreatedAt   = now.AddDays(-30),
                PublishedAt = now.AddDays(-27),
                Instructor  = instructor6,
                CourseCategories = new List<CourseCategory> { new() { Category = catSecurity } },
                CourseTags       = new List<CourseTag> { new() { Tag = tagSec } },
                ApprovalEvents   = new List<ApprovalEvent>
                {
                    new() { Admin = admin,  Decision = ApprovalDecision.Rejected, ReviewedAt = now.AddDays(-29) },
                    new() { Admin = admin2, Decision = ApprovalDecision.Approved, ReviewedAt = now.AddDays(-27) }
                },
                Announcements = new List<Announcement>
                {
                    new() { Title = "Lab Environment Setup Guide", Body = "Please use isolated VMs only for all hands-on exercises.", PublishedAt = now.AddDays(-25), Instructor = instructor6 }
                }
            };
            var c9s1 = MakeSection(course9, "Security Foundations", 1, out var c9s1Lessons,
                "CIA Triad & Threat Modeling", "TCP/IP & Wireshark Basics");
            var c9s2 = MakeSection(course9, "OWASP Top 10", 2, out var c9s2Lessons,
                "SQL Injection & Parameterized Queries", "XSS, CSRF & Content Security Policy");
            var c9s3 = MakeSection(course9, "Authentication & Hardening", 3, out var c9s3Lessons,
                "Password Hashing with Argon2 & bcrypt", "JWT Pitfalls & Secure Cookies");
            course9.Sections = new List<Section> { c9s1, c9s2, c9s3 };

            var q9 = MakeQuiz(course9, c9s2, "OWASP Top 10 Quiz", 70m,
                ("What is the primary defense against SQL Injection?", QuestionType.SingleChoice, "Parameterized queries / prepared statements separate code from data.", 1, null, new[] { ("Parameterized queries", true), ("HTML encoding", false), ("Base64 encoding", false), ("Disabling HTTPS", false) }),
                ("HttpOnly cookies cannot be read via document.cookie in JavaScript.", QuestionType.TrueFalse, "HttpOnly mitigates session theft via XSS.", 2, null, new[] { ("True", true), ("False", false) }),
                ("Select valid defenses against CSRF.", QuestionType.MultipleChoice, "Anti-forgery tokens and SameSite cookie attributes protect against CSRF.", 3, null, new[] { ("Anti-forgery tokens", true), ("SameSite cookie attribute", true), ("Disabling CORS", false), ("Plaintext passwords", false) }));
            course9.Quizzes = new List<Quiz> { q9 };

            // --- COURSE 10: Deep Learning with PyTorch (PendingApproval, Advanced, 1100 EGP) ---
            var course10 = new Course
            {
                Title       = "Deep Learning with PyTorch",
                Description = "Neural networks, CNNs, Transformers, and GPU training workflows in PyTorch.",
                Difficulty  = Difficulty.Advanced,
                Price       = 1100.00m,
                Discount    = 0m,
                Status      = CourseStatus.PendingApproval,
                CreatedAt   = now.AddDays(-3),
                Instructor  = instructor2,
                CourseCategories = new List<CourseCategory> { new() { Category = catData } },
                CourseTags       = new List<CourseTag> { new() { Tag = tagPython }, new() { Tag = tagML } },
                ApprovalEvents   = new List<ApprovalEvent>()
            };
            var c10s1 = MakeSection(course10, "Tensors & Autograd", 1, out _,
                "PyTorch Tensors & GPU Acceleration", "Automatic Differentiation");
            var c10s2 = MakeSection(course10, "Convolutional Neural Networks", 2, out _,
                "Building ResNet Blocks", "Image Classification Lab");
            course10.Sections = new List<Section> { c10s1, c10s2 };

            // --- COURSE 11: TypeScript & Node.js (Draft, Beginner, 450 EGP) ---
            var course11 = new Course
            {
                Title       = "TypeScript & Node.js Backend Bootcamp",
                Description = "Build type-safe REST APIs with Express, Prisma, and PostgreSQL.",
                Difficulty  = Difficulty.Beginner,
                Price       = 450.00m,
                Discount    = 0m,
                Status      = CourseStatus.Draft,
                CreatedAt   = now.AddDays(-7),
                Instructor  = instructor3,
                CourseCategories = new List<CourseCategory> { new() { Category = catDev } },
                CourseTags       = new List<CourseTag> { new() { Tag = tagTs }, new() { Tag = tagNode } },
                ApprovalEvents   = new List<ApprovalEvent>()
            };
            var c11s1 = MakeSection(course11, "TypeScript Essentials", 1, out _,
                "Interfaces, Unions & Generics", "Configuring tsconfig.json");
            var c11s2 = MakeSection(course11, "Building REST APIs", 2, out _,
                "Express Middleware & Validation", "Error Handling Patterns");
            course11.Sections = new List<Section> { c11s1, c11s2 };

            // --- COURSE 12: Legacy PHP Migration (Draft + Rejected ApprovalEvent, Intermediate, 700 EGP) ---
            var course12 = new Course
            {
                Title       = "Legacy PHP Migration Workshop",
                Description = "Strategies for modernizing monolithic PHP applications step by step.",
                Difficulty  = Difficulty.Intermediate,
                Price       = 700.00m,
                Discount    = 0m,
                Status      = CourseStatus.Draft,
                CreatedAt   = now.AddDays(-20),
                Instructor  = instructor4,
                CourseCategories = new List<CourseCategory> { new() { Category = catDev } },
                CourseTags       = new List<CourseTag> { new() { Tag = tagArch } },
                ApprovalEvents   = new List<ApprovalEvent>
                {
                    new() { Admin = admin, Decision = ApprovalDecision.Rejected, ReviewedAt = now.AddDays(-16) }
                }
            };
            var c12s1 = MakeSection(course12, "Auditing Legacy Codebases", 1, out _,
                "Dependency Mapping", "Introducing Automated Tests");
            course12.Sections = new List<Section> { c12s1 };

            // ══════════════════════════════════════
            // 6. ENROLLMENTS (25) & LESSON PROGRESS + CERTIFICATES (6)
            // ══════════════════════════════════════

            // Course 1 Enrollments (5): student1 (Completed), student2 (Active), student5 (Completed), student6 (Active), student7 (Cancelled)
            var enroll1 = MakeCompletedEnrollment(student1, course1, now.AddDays(-70), now.AddDays(-10),
                c1s1Lessons.Concat(c1s2Lessons).Concat(c1s3Lessons).ToList());
            var enroll2 = MakeActiveEnrollment(student2, course1, now.AddDays(-45),
                completed: new[] { c1s1Lessons[0], c1s1Lessons[1], c1s1Lessons[2], c1s2Lessons[0] },
                inProgress: c1s2Lessons[1]);
            var enroll3 = MakeCompletedEnrollment(student5, course1, now.AddDays(-65), now.AddDays(-8),
                c1s1Lessons.Concat(c1s2Lessons).Concat(c1s3Lessons).ToList());
            var enroll4 = MakeActiveEnrollment(student6, course1, now.AddDays(-20),
                completed: new[] { c1s1Lessons[0], c1s1Lessons[1] },
                inProgress: c1s1Lessons[2]);
            var enroll5 = new Enrollment { Student = student7, Course = course1, Status = EnrollmentStatus.Cancelled, EnrolledAt = now.AddDays(-35) };
            course1.Enrollments = new List<Enrollment> { enroll1, enroll2, enroll3, enroll4, enroll5 };

            // Course 2 Enrollments (4): student3 (Active), student2 (Active), student8 (Active), student9 (Active)
            var enroll6 = MakeActiveEnrollment(student3, course2, now.AddDays(-40),
                completed: new[] { c2s1Lessons[0], c2s1Lessons[1], c2s1Lessons[2], c2s2Lessons[0] },
                inProgress: c2s2Lessons[1]);
            var enroll7 = MakeActiveEnrollment(student2, course2, now.AddDays(-25),
                completed: new[] { c2s1Lessons[0], c2s1Lessons[1] },
                inProgress: c2s1Lessons[2]);
            var enroll8 = MakeActiveEnrollment(student8, course2, now.AddDays(-18),
                completed: new[] { c2s1Lessons[0] },
                inProgress: c2s1Lessons[1]);
            var enroll9 = MakeActiveEnrollment(student9, course2, now.AddDays(-10),
                completed: Array.Empty<Lesson>(),
                inProgress: c2s1Lessons[0]);
            course2.Enrollments = new List<Enrollment> { enroll6, enroll7, enroll8, enroll9 };

            // Course 4 (Free) Enrollments (4): student1 (Completed), student4 (Active), student10 (Active), student11 (Active)
            var enroll10 = MakeCompletedEnrollment(student1, course4, now.AddDays(-55), now.AddDays(-40),
                c4s1Lessons.Concat(c4s2Lessons).Concat(c4s3Lessons).ToList());
            var enroll11 = MakeActiveEnrollment(student4, course4, now.AddDays(-30),
                completed: new[] { c4s1Lessons[0], c4s1Lessons[1], c4s2Lessons[0] },
                inProgress: c4s2Lessons[1]);
            var enroll12 = MakeActiveEnrollment(student10, course4, now.AddDays(-15),
                completed: new[] { c4s1Lessons[0] },
                inProgress: c4s1Lessons[1]);
            var enroll13 = MakeActiveEnrollment(student11, course4, now.AddDays(-7),
                completed: Array.Empty<Lesson>(),
                inProgress: c4s1Lessons[0]);
            course4.Enrollments = new List<Enrollment> { enroll10, enroll11, enroll12, enroll13 };

            // Course 5 Enrollments (3): student6 (Completed), student12 (Active), student13 (Active)
            var enroll14 = MakeCompletedEnrollment(student6, course5, now.AddDays(-50), now.AddDays(-12),
                c5s1Lessons.Concat(c5s2Lessons).Concat(c5s3Lessons).ToList());
            var enroll15 = MakeActiveEnrollment(student12, course5, now.AddDays(-22),
                completed: new[] { c5s1Lessons[0], c5s1Lessons[1] },
                inProgress: c5s2Lessons[0]);
            var enroll16 = MakeActiveEnrollment(student13, course5, now.AddDays(-11),
                completed: new[] { c5s1Lessons[0] },
                inProgress: c5s1Lessons[1]);
            course5.Enrollments = new List<Enrollment> { enroll14, enroll15, enroll16 };

            // Course 6 Enrollments (3): student7 (Completed), student3 (Active), student14 (Active)
            var enroll17 = MakeCompletedEnrollment(student7, course6, now.AddDays(-44), now.AddDays(-15),
                c6s1Lessons.Concat(c6s2Lessons).Concat(c6s3Lessons).ToList());
            var enroll18 = MakeActiveEnrollment(student3, course6, now.AddDays(-21),
                completed: new[] { c6s1Lessons[0], c6s1Lessons[1], c6s2Lessons[0] },
                inProgress: c6s2Lessons[1]);
            var enroll19 = MakeActiveEnrollment(student14, course6, now.AddDays(-6),
                completed: new[] { c6s1Lessons[0] },
                inProgress: c6s1Lessons[1]);
            course6.Enrollments = new List<Enrollment> { enroll17, enroll18, enroll19 };

            // Course 7 Enrollments (2): student8 (Completed), student1 (Active)
            var enroll20 = MakeCompletedEnrollment(student8, course7, now.AddDays(-39), now.AddDays(-6),
                c7s1Lessons.Concat(c7s2Lessons).Concat(c7s3Lessons).ToList());
            var enroll21 = MakeActiveEnrollment(student1, course7, now.AddDays(-14),
                completed: new[] { c7s1Lessons[0], c7s1Lessons[1] },
                inProgress: c7s2Lessons[0]);
            course7.Enrollments = new List<Enrollment> { enroll20, enroll21 };

            // Course 8 Enrollments (2): student9 (Active), student10 (Cancelled)
            var enroll22 = MakeActiveEnrollment(student9, course8, now.AddDays(-28),
                completed: new[] { c8s1Lessons[0], c8s1Lessons[1], c8s2Lessons[0] },
                inProgress: c8s2Lessons[1]);
            var enroll23 = new Enrollment { Student = student10, Course = course8, Status = EnrollmentStatus.Cancelled, EnrolledAt = now.AddDays(-26) };
            course8.Enrollments = new List<Enrollment> { enroll22, enroll23 };

            // Course 9 Enrollments (2): student11 (Active), student12 (Active)
            var enroll24 = MakeActiveEnrollment(student11, course9, now.AddDays(-20),
                completed: new[] { c9s1Lessons[0], c9s1Lessons[1] },
                inProgress: c9s2Lessons[0]);
            var enroll25 = MakeActiveEnrollment(student12, course9, now.AddDays(-5),
                completed: new[] { c9s1Lessons[0] },
                inProgress: c9s1Lessons[1]);
            course9.Enrollments = new List<Enrollment> { enroll24, enroll25 };

            // --- Certificates (6) ---
            course1.Certificates = new List<Certificate>
            {
                new() { Student = student1, VerificationId = "LUM-2026-DOTNET10", PdfReference = "certificates/LUM-2026-DOTNET10.pdf", IssuedAt = now.AddDays(-10) },
                new() { Student = student5, VerificationId = "LUM-2026-DOTNET11", PdfReference = "certificates/LUM-2026-DOTNET11.pdf", IssuedAt = now.AddDays(-8) }
            };
            course4.Certificates = new List<Certificate>
            {
                new() { Student = student1, VerificationId = "LUM-2026-GIT01", PdfReference = "certificates/LUM-2026-GIT01.pdf", IssuedAt = now.AddDays(-40) }
            };
            course5.Certificates = new List<Certificate>
            {
                new() { Student = student6, VerificationId = "LUM-2026-FLUTTER02", PdfReference = "certificates/LUM-2026-FLUTTER02.pdf", IssuedAt = now.AddDays(-12) }
            };
            course6.Certificates = new List<Certificate>
            {
                new() { Student = student7, VerificationId = "LUM-2026-FIGMA03", PdfReference = "certificates/LUM-2026-FIGMA03.pdf", IssuedAt = now.AddDays(-15) }
            };
            course7.Certificates = new List<Certificate>
            {
                new() { Student = student8, VerificationId = "LUM-2026-K8S04", PdfReference = "certificates/LUM-2026-K8S04.pdf", IssuedAt = now.AddDays(-6) }
            };

            // ══════════════════════════════════════
            // 7. QUIZ ATTEMPTS & ATTEMPT ANSWERS
            // ══════════════════════════════════════
            AddQuizAttempt(q1, student1, 100m, true,  now.AddDays(-20), new[] { ("Unit of Work", true), ("HasConversion<string>()", true), ("True", true), ("Independent scaling and tailored projections", true) });
            AddQuizAttempt(q1, student2, 50m,  false, now.AddDays(-18), new[] { ("Singleton", false), ("HasConversion<string>()", true), ("True", true), ("No answer", false) });
            AddQuizAttempt(q1, student5, 100m, true,  now.AddDays(-15), new[] { ("Unit of Work", true), ("HasConversion<string>()", true), ("True", true), ("Separate read/write optimization", true) });
            AddQuizAttempt(q2, student1, 75m,  true,  now.AddDays(-11), new[] { ("docker-compose.yml", true), ("True", true), ("bridge, host", true), ("Security", false) });
            AddQuizAttempt(q3, student3, 75m,  true,  now.AddDays(-12), new[] { ("F1-score", true), ("True", true), ("Cross-validation, Regularization", true), ("Too short", false) });
            AddQuizAttempt(q3, student8, 50m,  false, now.AddDays(-9),  new[] { ("Accuracy", false), ("True", true), ("Cross-validation", true), ("", false) });
            AddQuizAttempt(q4, student1, 100m, true,  now.AddDays(-42), new[] { ("git switch -c", true), ("True", true), ("fetch downloads, pull merges", true) });
            AddQuizAttempt(q5, student6, 100m, true,  now.AddDays(-14), new[] { ("StatelessWidget", true), ("True", true), ("Row, Column, Stack", true), ("Simpler state without events", true) });
            AddQuizAttempt(q6, student7, 100m, true,  now.AddDays(-17), new[] { ("4.5:1", true), ("True", true), ("Consistency and faster handoff", true) });
            AddQuizAttempt(q7, student8, 100m, true,  now.AddDays(-7),  new[] { ("ReplicaSet", true), ("False", true), ("livenessProbe, readinessProbe", true), ("Stable network ID and storage", true) });

            // ══════════════════════════════════════
            // 8. REVIEWS (20) & REVIEW VOTES (16)
            // ══════════════════════════════════════
            var rev1  = new Review { Student = student1,  Rating = 5, Body = "Absolutely brilliant! Best .NET course I've ever taken.",                   CreatedAt = now.AddDays(-9),  Votes = new List<ReviewVote> { new() { Student = student2, Helpful = true, CreatedAt = now.AddDays(-8) }, new() { Student = student5, Helpful = true, CreatedAt = now.AddDays(-7) } } };
            var rev2  = new Review { Student = student2,  Rating = 4, Body = "Very detailed. The Docker section could be a bit more in-depth.",            CreatedAt = now.AddDays(-14), Votes = new List<ReviewVote> { new() { Student = student6, Helpful = true, CreatedAt = now.AddDays(-12) }, new() { Student = student1, Helpful = false, CreatedAt = now.AddDays(-11) } } };
            var rev3  = new Review { Student = student5,  Rating = 5, Body = "Clean Architecture examples are super practical for real-world projects.",     CreatedAt = now.AddDays(-7),  Votes = new List<ReviewVote> { new() { Student = student2, Helpful = true, CreatedAt = now.AddDays(-6) } } };
            var rev4  = new Review { Student = student6,  Rating = 3, Body = "Great content, though the pacing in Module 2 is quite fast.",                CreatedAt = now.AddDays(-5) };
            course1.Reviews = new List<Review> { rev1, rev2, rev3, rev4 };

            var rev5  = new Review { Student = student3,  Rating = 5, Body = "Dr. Sara explains complex ML concepts with great clarity!",                  CreatedAt = now.AddDays(-10), Votes = new List<ReviewVote> { new() { Student = student8, Helpful = true, CreatedAt = now.AddDays(-9) } } };
            var rev6  = new Review { Student = student2,  Rating = 4, Body = "Loved the Pandas wrangling exercises.",                                      CreatedAt = now.AddDays(-8),  Votes = new List<ReviewVote> { new() { Student = student9, Helpful = true, CreatedAt = now.AddDays(-7) } } };
            var rev7  = new Review { Student = student8,  Rating = 2, Body = "Expected more deep learning topics, mostly classical ML.",                   CreatedAt = now.AddDays(-4),  Votes = new List<ReviewVote> { new() { Student = student3, Helpful = false, CreatedAt = now.AddDays(-3) } } };
            course2.Reviews = new List<Review> { rev5, rev6, rev7 };

            var rev8  = new Review { Student = student1,  Rating = 5, Body = "Best free Git course! Clear and straight to the point.",                     CreatedAt = now.AddDays(-38), Votes = new List<ReviewVote> { new() { Student = student4, Helpful = true, CreatedAt = now.AddDays(-30) } } };
            var rev9  = new Review { Student = student4,  Rating = 4, Body = "Merge conflict lesson saved me at work.",                                    CreatedAt = now.AddDays(-20) };
            var rev10 = new Review { Student = student10, Rating = 5, Body = "Great starting point for beginners.",                                        CreatedAt = now.AddDays(-10) };
            course4.Reviews = new List<Review> { rev8, rev9, rev10 };

            var rev11 = new Review { Student = student6,  Rating = 5, Body = "BLoC state management finally clicked for me!",                              CreatedAt = now.AddDays(-11), Votes = new List<ReviewVote> { new() { Student = student12, Helpful = true, CreatedAt = now.AddDays(-10) } } };
            var rev12 = new Review { Student = student12, Rating = 4, Body = "Good coverage of responsive layouts and GoRouter.",                          CreatedAt = now.AddDays(-6) };
            var rev13 = new Review { Student = student13, Rating = 3, Body = "Would love more iOS-specific deployment tips.",                              CreatedAt = now.AddDays(-3) };
            course5.Reviews = new List<Review> { rev11, rev12, rev13 };

            var rev14 = new Review { Student = student7,  Rating = 5, Body = "The Figma UI kit alone is worth it. Super organized!",                       CreatedAt = now.AddDays(-14), Votes = new List<ReviewVote> { new() { Student = student3, Helpful = true, CreatedAt = now.AddDays(-12) }, new() { Student = student14, Helpful = true, CreatedAt = now.AddDays(-5) } } };
            var rev15 = new Review { Student = student3,  Rating = 4, Body = "Auto Layout tricks were super helpful.",                                     CreatedAt = now.AddDays(-9) };
            course6.Reviews = new List<Review> { rev14, rev15 };

            var rev16 = new Review { Student = student8,  Rating = 5, Body = "Production-grade Kubernetes course, covers Helm and monitoring well.",       CreatedAt = now.AddDays(-5),  Votes = new List<ReviewVote> { new() { Student = student1, Helpful = true, CreatedAt = now.AddDays(-4) } } };
            var rev17 = new Review { Student = student1,  Rating = 5, Body = "Perfect follow-up to the .NET Microservices course.",                        CreatedAt = now.AddDays(-2) };
            course7.Reviews = new List<Review> { rev16, rev17 };

            var rev18 = new Review { Student = student9,  Rating = 4, Body = "Execution plan deep dive is gold for backend devs.",                         CreatedAt = now.AddDays(-12), Votes = new List<ReviewVote> { new() { Student = student10, Helpful = true, CreatedAt = now.AddDays(-11) } } };
            course8.Reviews = new List<Review> { rev18 };

            var rev19 = new Review { Student = student11, Rating = 5, Body = "Very practical OWASP Top 10 examples.",                                      CreatedAt = now.AddDays(-8),  Votes = new List<ReviewVote> { new() { Student = student12, Helpful = true, CreatedAt = now.AddDays(-4) } } };
            var rev20 = new Review { Student = student12, Rating = 1, Body = "Audio volume was a bit low in the first two lessons.",                       CreatedAt = now.AddDays(-3),  Votes = new List<ReviewVote> { new() { Student = student11, Helpful = false, CreatedAt = now.AddDays(-2) } } };
            course9.Reviews = new List<Review> { rev19, rev20 };

            // ══════════════════════════════════════
            // 9. Q&A THREADS (12) & ANSWERS (20)
            // ══════════════════════════════════════
            course1.QuestionThreads = new List<QuestionThread>
            {
                new()
                {
                    Body = "What is the difference between AddScoped and AddTransient in DI?", CreatedAt = now.AddDays(-40), Student = student2, Course = course1,
                    Answers = new List<Answer>
                    {
                        new() { Body = "AddScoped creates one instance per HTTP request, while AddTransient creates a new instance every time it is requested.", CreatedAt = now.AddDays(-39), Instructor = instructor1 },
                        new() { Body = "Also make sure never to inject a Scoped service directly into a Singleton!", CreatedAt = now.AddDays(-38), Instructor = instructor1 }
                    }
                },
                new()
                {
                    Body = "Should each microservice have its own database?", CreatedAt = now.AddDays(-25), Student = student5, Course = course1,
                    Answers = new List<Answer>
                    {
                        new() { Body = "Yes, database-per-service ensures loose coupling and independent deployments.", CreatedAt = now.AddDays(-24), Instructor = instructor1 }
                    }
                },
                new()
                {
                    Body = "How do we handle distributed transactions without 2PC?", CreatedAt = now.AddDays(-15), Student = student6, Course = course1,
                    Answers = new List<Answer>
                    {
                        new() { Body = "Use the Saga pattern (choreography or orchestration) with compensating actions.", CreatedAt = now.AddDays(-14), Instructor = instructor1 },
                        new() { Body = "Outbox pattern is also essential to guarantee message publishing.", CreatedAt = now.AddDays(-13), Instructor = instructor1 }
                    }
                }
            };

            course2.QuestionThreads = new List<QuestionThread>
            {
                new()
                {
                    Body = "Should I use StandardScaler before or after train_test_split?", CreatedAt = now.AddDays(-22), Student = student3, Course = course2,
                    Answers = new List<Answer>
                    {
                        new() { Body = "Always fit the scaler ONLY on the training set after splitting to prevent data leakage.", CreatedAt = now.AddDays(-21), Instructor = instructor2 },
                        new() { Body = "Using scikit-learn Pipeline automates this cleanly.", CreatedAt = now.AddDays(-20), Instructor = instructor2 }
                    }
                },
                new()
                {
                    Body = "Why is my Random Forest taking so long to fit?", CreatedAt = now.AddDays(-10), Student = student8, Course = course2,
                    Answers = new List<Answer>
                    {
                        new() { Body = "Try setting n_jobs=-1 to utilize all CPU cores, and tune max_depth.", CreatedAt = now.AddDays(-9), Instructor = instructor2 }
                    }
                }
            };

            course4.QuestionThreads = new List<QuestionThread>
            {
                new()
                {
                    Body = "When should I use git merge vs git rebase?", CreatedAt = now.AddDays(-30), Student = student4, Course = course4,
                    Answers = new List<Answer>
                    {
                        new() { Body = "Use rebase on local feature branches to keep history linear, and never rebase shared public branches.", CreatedAt = now.AddDays(-29), Instructor = instructor1 },
                        new() { Body = "Squash and merge on GitHub PRs is another great option for clean main history.", CreatedAt = now.AddDays(-28), Instructor = instructor1 }
                    }
                }
            };

            course5.QuestionThreads = new List<QuestionThread>
            {
                new()
                {
                    Body = "How do I pass arguments with GoRouter?", CreatedAt = now.AddDays(-18), Student = student12, Course = course5,
                    Answers = new List<Answer>
                    {
                        new() { Body = "Use pathParameters for IDs (e.g. /course/:id) and extra for complex objects.", CreatedAt = now.AddDays(-17), Instructor = instructor4 }
                    }
                },
                new()
                {
                    Body = "Can we use BlocProvider.value inside a modal bottom sheet?", CreatedAt = now.AddDays(-8), Student = student13, Course = course5,
                    Answers = new List<Answer>
                    {
                        new() { Body = "Yes! Since bottom sheets have a separate BuildContext tree, BlocProvider.value passes the existing instance.", CreatedAt = now.AddDays(-7), Instructor = instructor4 },
                        new() { Body = "Remember not to close the BLoC when using .value.", CreatedAt = now.AddDays(-6), Instructor = instructor4 }
                    }
                }
            };

            course6.QuestionThreads = new List<QuestionThread>
            {
                new()
                {
                    Body = "How do I export SVG icons cleanly for developers?", CreatedAt = now.AddDays(-16), Student = student3, Course = course6,
                    Answers = new List<Answer>
                    {
                        new() { Body = "Flatten strokes or outline them, group inside a square frame (e.g., 24x24), and export as SVG.", CreatedAt = now.AddDays(-15), Instructor = instructor5 }
                    }
                }
            };

            course7.QuestionThreads = new List<QuestionThread>
            {
                new()
                {
                    Body = "What is the difference between Ingress and Gateway API?", CreatedAt = now.AddDays(-12), Student = student1, Course = course7,
                    Answers = new List<Answer>
                    {
                        new() { Body = "Gateway API is the modern successor to Ingress with role-oriented, expressive routing.", CreatedAt = now.AddDays(-11), Instructor = instructor1 },
                        new() { Body = "Ingress is still widely used, but new clusters increasingly adopt Gateway API.", CreatedAt = now.AddDays(-10), Instructor = instructor1 }
                    }
                }
            };

            course8.QuestionThreads = new List<QuestionThread>
            {
                new()
                {
                    Body = "Does RCSI (Read Committed Snapshot Isolation) use tempdb heavily?", CreatedAt = now.AddDays(-14), Student = student9, Course = course8,
                    Answers = new List<Answer>
                    {
                        new() { Body = "Yes, row versions are stored in tempdb, so monitor tempdb I/O on write-heavy workloads.", CreatedAt = now.AddDays(-13), Instructor = instructor6 },
                        new() { Body = "In most OLTP systems, the elimination of reader-writer blocking far outweighs the tempdb overhead.", CreatedAt = now.AddDays(-12), Instructor = instructor6 }
                    }
                }
            };

            course9.QuestionThreads = new List<QuestionThread>
            {
                new()
                {
                    Body = "Why is bcrypt preferred over SHA-256 for passwords?", CreatedAt = now.AddDays(-7), Student = student11, Course = course9,
                    Answers = new List<Answer>
                    {
                        new() { Body = "SHA-256 is too fast for passwords; bcrypt/Argon2 are intentionally slow and include built-in salting.", CreatedAt = now.AddDays(-6), Instructor = instructor6 },
                        new() { Body = "Argon2id is the current OWASP top recommendation for new systems.", CreatedAt = now.AddDays(-5), Instructor = instructor6 }
                    }
                }
            };

            // ══════════════════════════════════════
            // 10. BOOKMARKS (12) & NOTES (12)
            // ══════════════════════════════════════
            student2.Bookmarks = new List<Bookmark>
            {
                new() { Lesson = c1s2Lessons[0], Position = 420, CreatedAt = now.AddDays(-20) },
                new() { Lesson = c2s1Lessons[1], Position = 185, CreatedAt = now.AddDays(-15) }
            };
            student2.Notes = new List<Note>
            {
                new() { Lesson = c1s2Lessons[0], Content = "Remember: HasConversion<> is crucial for enum -> string mapping.", CreatedAt = now.AddDays(-20) },
                new() { Lesson = c2s1Lessons[1], Content = "Dict comprehension syntax: {k: v for k, v in items}.", CreatedAt = now.AddDays(-15) }
            };

            student3.Bookmarks = new List<Bookmark>
            {
                new() { Lesson = c2s2Lessons[0], Position = 310, CreatedAt = now.AddDays(-18) },
                new() { Lesson = c6s2Lessons[1], Position = 540, CreatedAt = now.AddDays(-11) }
            };
            student3.Notes = new List<Note>
            {
                new() { Lesson = c2s2Lessons[0], Content = "Use .loc for label-based indexing and .iloc for integer position.", CreatedAt = now.AddDays(-18) },
                new() { Lesson = c6s2Lessons[1], Content = "Shift + A wraps selected layers in Auto Layout.", CreatedAt = now.AddDays(-11) }
            };

            student1.Bookmarks = new List<Bookmark>
            {
                new() { Lesson = c1s3Lessons[1], Position = 600, CreatedAt = now.AddDays(-13) },
                new() { Lesson = c7s1Lessons[1], Position = 245, CreatedAt = now.AddDays(-8) }
            };
            student1.Notes = new List<Note>
            {
                new() { Lesson = c1s3Lessons[1], Content = "Always pin base image tags in production Dockerfiles.", CreatedAt = now.AddDays(-13) },
                new() { Lesson = c7s1Lessons[1], Content = "ClusterIP is default Service type in Kubernetes.", CreatedAt = now.AddDays(-8) }
            };

            student6.Bookmarks = new List<Bookmark>
            {
                new() { Lesson = c5s2Lessons[0], Position = 150, CreatedAt = now.AddDays(-16) },
                new() { Lesson = c1s1Lessons[1], Position = 490, CreatedAt = now.AddDays(-14) }
            };
            student6.Notes = new List<Note>
            {
                new() { Lesson = c5s2Lessons[0], Content = "Use const constructors whenever possible for widget rebuild optimization.", CreatedAt = now.AddDays(-16) },
                new() { Lesson = c1s1Lessons[1], Content = "Core layer should have zero infrastructure dependencies.", CreatedAt = now.AddDays(-14) }
            };

            student8.Bookmarks = new List<Bookmark>
            {
                new() { Lesson = c7s2Lessons[0], Position = 275, CreatedAt = now.AddDays(-9) },
                new() { Lesson = c2s1Lessons[0], Position = 120, CreatedAt = now.AddDays(-12) }
            };
            student8.Notes = new List<Note>
            {
                new() { Lesson = c7s2Lessons[0], Content = "Enable encryption at rest for etcd when storing K8s Secrets.", CreatedAt = now.AddDays(-9) },
                new() { Lesson = c2s1Lessons[0], Content = "python -m venv .venv creates isolated environment.", CreatedAt = now.AddDays(-12) }
            };

            student9.Bookmarks = new List<Bookmark>
            {
                new() { Lesson = c8s2Lessons[0], Position = 390, CreatedAt = now.AddDays(-17) }
            };
            student9.Notes = new List<Note>
            {
                new() { Lesson = c8s2Lessons[0], Content = "Clustered index determines physical order on disk.", CreatedAt = now.AddDays(-17) }
            };

            student11.Bookmarks = new List<Bookmark>
            {
                new() { Lesson = c9s2Lessons[0], Position = 210, CreatedAt = now.AddDays(-10) }
            };
            student11.Notes = new List<Note>
            {
                new() { Lesson = c9s2Lessons[0], Content = "Never concatenate user input into SQL strings.", CreatedAt = now.AddDays(-10) }
            };

            // ══════════════════════════════════════
            // 11. ORDERS (25) & PAYMENTS (22)
            // ══════════════════════════════════════
            var orders = new List<Order>
            {
                // Paid orders (17)
                MakeOrder(student1,  course1, 1000.00m, 1000.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-70), "stripe_pi_01", "Stripe",   null),
                MakeOrder(student2,  course1, 1000.00m,  900.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-45), "stripe_pi_02", "Stripe",   coupon2),
                MakeOrder(student5,  course1, 1000.00m,  800.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-65), "stripe_pi_03", "Stripe",   coupon1),
                MakeOrder(student6,  course1, 1000.00m,  850.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-20), "paymob_tx_04", "Paymob",   coupon4),
                MakeOrder(student3,  course2,  900.00m,  900.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-40), "stripe_pi_05", "Stripe",   null),
                MakeOrder(student2,  course2,  900.00m,  720.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-25), "stripe_pi_06", "Stripe",   coupon1),
                MakeOrder(student8,  course2,  900.00m,  450.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-18), "paymob_tx_07", "Paymob",   coupon3),
                MakeOrder(student9,  course2,  900.00m,  900.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-10), "stripe_pi_08", "Stripe",   null),
                MakeOrder(student6,  course5,  650.00m,  650.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-50), "stripe_pi_09", "Stripe",   null),
                MakeOrder(student12, course5,  650.00m,  520.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-22), "paymob_tx_10", "Paymob",   coupon1),
                MakeOrder(student13, course5,  650.00m,  650.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-11), "stripe_pi_11", "Stripe",   null),
                MakeOrder(student7,  course6,  600.00m,  600.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-44), "stripe_pi_12", "Stripe",   null),
                MakeOrder(student3,  course6,  600.00m,  500.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-21), "paymob_tx_13", "Paymob",   coupon2),
                MakeOrder(student14, course6,  600.00m,  300.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-6),  "stripe_pi_14", "Stripe",   coupon3),
                MakeOrder(student8,  course7, 1200.00m, 1200.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-39), "stripe_pi_15", "Stripe",   null),
                MakeOrder(student1,  course7, 1200.00m,  960.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-14), "stripe_pi_16", "Stripe",   coupon1),
                MakeOrder(student9,  course8,  800.00m,  800.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-28), "paymob_tx_17", "Paymob",   null),
                MakeOrder(student11, course9,  450.00m,  450.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-20), "stripe_pi_18", "Stripe",   null),
                MakeOrder(student12, course9,  450.00m,  450.00m, OrderStatus.Paid,     PaymentStatus.Succeeded, now.AddDays(-5),  "paymob_tx_19", "Paymob",   null),

                // Refunded orders (2) — linked to Cancelled enrollments
                MakeOrder(student7,  course1, 1000.00m, 1000.00m, OrderStatus.Refunded, PaymentStatus.Refunded,  now.AddDays(-35), "stripe_pi_20", "Stripe",   null),
                MakeOrder(student10, course8,  800.00m,  800.00m, OrderStatus.Refunded, PaymentStatus.Refunded,  now.AddDays(-26), "paymob_tx_21", "Paymob",   null),

                // Failed order (1)
                MakeOrder(student15, course7, 1200.00m, 1200.00m, OrderStatus.Failed,   PaymentStatus.Failed,    now.AddDays(-15), "stripe_pi_22", "Stripe",   null),

                // Pending orders (3) — no completed payment yet
                MakeOrder(student4,  course3,  800.00m,  640.00m, OrderStatus.Pending,  null,                    now.AddDays(-2),  null,           null,       coupon1),
                MakeOrder(student13, course8,  800.00m,  800.00m, OrderStatus.Pending,  null,                    now.AddDays(-1),  null,           null,       null),
                MakeOrder(student14, course9,  450.00m,  450.00m, OrderStatus.Pending,  null,                    now.AddHours(-6), null,           null,       null)
            };

            // ══════════════════════════════════════
            // 12. PERSIST EVERYTHING
            // ══════════════════════════════════════
            await uow.Categories.AddAsync(catBusiness);
            await uow.Courses.AddAsync(course1);
            await uow.Courses.AddAsync(course2);
            await uow.Courses.AddAsync(course3);
            await uow.Courses.AddAsync(course4);
            await uow.Courses.AddAsync(course5);
            await uow.Courses.AddAsync(course6);
            await uow.Courses.AddAsync(course7);
            await uow.Courses.AddAsync(course8);
            await uow.Courses.AddAsync(course9);
            await uow.Courses.AddAsync(course10);
            await uow.Courses.AddAsync(course11);
            await uow.Courses.AddAsync(course12);

            foreach (var order in orders)
                await uow.Orders.AddAsync(order);

            await uow.Coupons.AddAsync(coupon1);
            await uow.Coupons.AddAsync(coupon2);
            await uow.Coupons.AddAsync(coupon3);
            await uow.Coupons.AddAsync(coupon4);
            await uow.Coupons.AddAsync(coupon5);
            await uow.Coupons.AddAsync(coupon6);
            await uow.Coupons.AddAsync(coupon7);

            await uow.CompleteAsync();
        }

        private static Section MakeSection(Course course, string title, int sortOrder, out List<Lesson> createdLessons, params string[] lessonTitles)
        {
            var section = new Section { Title = title, SortOrder = sortOrder, Course = course };
            createdLessons = lessonTitles
                .Select((t, idx) => new Lesson { Title = t, SortOrder = idx + 1, Course = course, Section = section })
                .ToList();
            section.Lessons = createdLessons;
            return section;
        }

        private static Quiz MakeQuiz(Course course, Section section, string title, decimal passingScore, params (string Prompt, QuestionType Type, string Explanation, int Order, string? CorrectAnswer, (string Text, bool IsCorrect)[] Options)[] questions)
        {
            var quiz = new Quiz { Title = title, PassingScore = passingScore, Course = course, Section = section };
            quiz.Questions = questions
                .Select(q =>
                {
                    var question = new Question
                    {
                        Prompt        = q.Prompt,
                        Type          = q.Type,
                        CorrectAnswer = q.CorrectAnswer,
                        Explanation   = q.Explanation,
                        SortOrder     = q.Order,
                        Quiz          = quiz
                    };
                    question.Options = q.Options
                        .Select((opt, idx) => new QuestionOption
                        {
                            Text      = opt.Text,
                            IsCorrect = opt.IsCorrect,
                            SortOrder = idx + 1,
                            Question  = question
                        })
                        .ToList();
                    return question;
                })
                .ToList();
            return quiz;
        }

        private static Enrollment MakeCompletedEnrollment(Student student, Course course, DateTime enrolledAt, DateTime completedAt, List<Lesson> lessons)
        {
            return new Enrollment
            {
                Student     = student,
                Course      = course,
                Status      = EnrollmentStatus.Completed,
                EnrolledAt  = enrolledAt,
                CompletedAt = completedAt,
                LessonProgresses = lessons
                    .Select((l, idx) => new LessonProgress
                    {
                        Lesson      = l,
                        IsCompleted = true,
                        CompletedAt = enrolledAt.AddDays(idx + 1) > completedAt ? completedAt : enrolledAt.AddDays(idx + 1)
                    })
                    .ToList()
            };
        }

        private static Enrollment MakeActiveEnrollment(Student student, Course course, DateTime enrolledAt, Lesson[] completed, Lesson inProgress)
        {
            var progresses = completed
                .Select((l, idx) => new LessonProgress { Lesson = l, IsCompleted = true, CompletedAt = enrolledAt.AddDays(idx + 1) })
                .ToList();
            progresses.Add(new LessonProgress { Lesson = inProgress, IsCompleted = false });

            return new Enrollment
            {
                Student          = student,
                Course           = course,
                Status           = EnrollmentStatus.Active,
                EnrolledAt       = enrolledAt,
                LessonProgresses = progresses
            };
        }

        private static void AddQuizAttempt(Quiz quiz, Student student, decimal score, bool isPassed, DateTime attemptedAt, (string Response, bool IsCorrect)[] answers)
        {
            var attempt = new QuizAttempt
            {
                Quiz        = quiz,
                Student     = student,
                Score       = score,
                IsPassed    = isPassed,
                AttemptedAt = attemptedAt
            };
            var questionsList = quiz.Questions.ToList();
            for (int i = 0; i < Math.Min(questionsList.Count, answers.Length); i++)
            {
                attempt.Answers.Add(new AttemptAnswer
                {
                    Question    = questionsList[i],
                    QuizAttempt = attempt,
                    Response    = answers[i].Response,
                    IsCorrect   = answers[i].IsCorrect
                });
            }
            quiz.Attempts.Add(attempt);
        }

        private static Order MakeOrder(
            Student student,
            Course course,
            decimal priceAtPurchase,
            decimal totalAmount,
            OrderStatus orderStatus,
            PaymentStatus? paymentStatus,
            DateTime createdAt,
            string? externalId,
            string? provider,
            Coupon? coupon)
        {
            var order = new Order
            {
                Student     = student,
                TotalAmount = totalAmount,
                Currency    = "EGP",
                Status      = orderStatus,
                CreatedAt   = createdAt,
                Items       = new List<OrderItem> { new() { Course = course, PriceAtPurchase = priceAtPurchase } }
            };

            if (coupon != null)
            {
                order.OrderCoupons.Add(new OrderCoupon { Coupon = coupon });
            }

            if (paymentStatus.HasValue && externalId != null && provider != null)
            {
                order.Payments.Add(new Payment
                {
                    ExternalId = externalId,
                    Amount     = totalAmount,
                    Currency   = "EGP",
                    Status     = paymentStatus.Value,
                    PaidAt     = paymentStatus.Value == PaymentStatus.Succeeded || paymentStatus.Value == PaymentStatus.Refunded ? createdAt : null,
                    Provider   = provider
                });
            }

            return order;
        }

        /// <summary>
        /// Seeds platform Identity roles and links Identity accounts to seeded Admin, Instructor, and Student profiles.
        /// </summary>
        public static async Task SeedIdentityAsync(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            AppDbContext context)
        {
            string[] roles = [PlatformRoles.Admin, PlatformRoles.Instructor, PlatformRoles.Student];

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                    if (!roleResult.Succeeded)
                    {
                        var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
                        throw new InvalidOperationException($"Failed to seed role '{role}': {errors}");
                    }
                }
            }

            const string defaultSeedPassword = "Lumora@123";

            // Ensure requested team test accounts exist and have domain profiles linked
            await EnsureTeamAdminAsync(context, "ahmedhany@gmail.com", "Ahmed Hany");
            await EnsureTeamInstructorAsync(context, "habibakhaled@gmail.com", "Habiba Khaled");
            await EnsureTeamStudentAsync(context, "mariembadawy@gmail.com", "Mariem Badawy");

            var customPasswords = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["ahmedhany@gmail.com"] = "Lumora@1",
                ["habibakhaled@gmail.com"] = "Lumora@2",
                ["mariembadawy@gmail.com"] = "Lumora@3"
            };

            var admins = await context.Admins.ToListAsync();
            foreach (var admin in admins)
            {
                var password = customPasswords.GetValueOrDefault(admin.Email, defaultSeedPassword);
                var user = await EnsureIdentityUserAsync(
                    userManager,
                    admin.Email,
                    admin.FullName,
                    admin.AccountStatus,
                    admin.EmailVerifiedAt,
                    PlatformRoles.Admin,
                    password);

                if (admin.UserId != user.Id)
                {
                    admin.UserId = user.Id;
                }
            }

            var instructors = await context.Instructors.ToListAsync();
            foreach (var instructor in instructors)
            {
                var password = customPasswords.GetValueOrDefault(instructor.Email, defaultSeedPassword);
                var user = await EnsureIdentityUserAsync(
                    userManager,
                    instructor.Email,
                    instructor.FullName,
                    instructor.AccountStatus,
                    instructor.EmailVerifiedAt,
                    PlatformRoles.Instructor,
                    password);

                if (instructor.UserId != user.Id)
                {
                    instructor.UserId = user.Id;
                }
            }

            var students = await context.Students.ToListAsync();
            foreach (var student in students)
            {
                var password = customPasswords.GetValueOrDefault(student.Email, defaultSeedPassword);
                var user = await EnsureIdentityUserAsync(
                    userManager,
                    student.Email,
                    student.FullName,
                    student.AccountStatus,
                    student.EmailVerifiedAt,
                    PlatformRoles.Student,
                    password);

                if (student.UserId != user.Id)
                {
                    student.UserId = user.Id;
                }
            }

            await context.SaveChangesAsync();
        }

        private static async Task EnsureTeamAdminAsync(AppDbContext context, string email, string fullName)
        {
            if (await context.Admins.AnyAsync(a => a.Email == email))
                return;

            await context.Admins.AddAsync(new Admin
            {
                FullName = fullName,
                Email = email,
                AccountStatus = AccountStatus.Active,
                EmailVerifiedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        private static async Task EnsureTeamInstructorAsync(AppDbContext context, string email, string fullName)
        {
            if (await context.Instructors.AnyAsync(i => i.Email == email))
                return;

            await context.Instructors.AddAsync(new Instructor
            {
                FullName = fullName,
                Email = email,
                AccountStatus = AccountStatus.Active,
                EmailVerifiedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        private static async Task EnsureTeamStudentAsync(AppDbContext context, string email, string fullName)
        {
            if (await context.Students.AnyAsync(s => s.Email == email))
                return;

            await context.Students.AddAsync(new Student
            {
                FullName = fullName,
                Email = email,
                AccountStatus = AccountStatus.Active,
                EmailVerifiedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        private static async Task<ApplicationUser> EnsureIdentityUserAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string fullName,
            AccountStatus status,
            DateTime? emailVerifiedAt,
            string role,
            string password)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = emailVerifiedAt.HasValue,
                    FullName = fullName,
                    AccountStatus = status,
                    EmailVerifiedAt = emailVerifiedAt,
                    CreatedAt = DateTime.UtcNow
                };

                var createResult = await userManager.CreateAsync(user, password);
                if (!createResult.Succeeded)
                {
                    var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to seed user '{email}': {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                var roleResult = await userManager.AddToRoleAsync(user, role);
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to assign role '{role}' to '{email}': {errors}");
                }
            }

            return user;
        }
    }
}