# Lumora — Authentication & Authorization Summary

**Branch / Commit:** `main` (`84a417e` — *Add authentication and authorization for students, instructors, and admins*)  
**Stack:** ASP.NET Core Identity + Entity Framework Core 10 + Cookie Authentication + RBAC  

---

## 1. What Was Implemented

### A. ASP.NET Core Identity & Database Integration (N-Tier Preserved)
* **`Lumora.Core` stays 100% dependency-free:** No NuGet packages were added to `Lumora.Core`; we only added `public string? UserId { get; set; }` to:
  * `Lumora.Core/Models/Student.cs`
  * `Lumora.Core/Models/Instructor.cs`
  * `Lumora.Core/Models/Admin.cs`
* **`ApplicationUser` in `Lumora.Data`:**
  * Added `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (`10.0.15`) to `Lumora.Data`.
  * Created `Lumora.Data/Identity/ApplicationUser.cs` inheriting from `IdentityUser` with `FullName`, `AccountStatus`, `EmailVerifiedAt`, `CreatedAt`, and 1-to-1 navigation links to `StudentProfile`, `InstructorProfile`, and `AdminProfile`.
  * Updated `AppDbContext` to inherit from `IdentityDbContext<ApplicationUser>`, excluding Identity tables from our custom `NEWID()`, `MaxLength(36)`, and `Restrict` conventions.
  * Configured 1-to-1 unique filtered indexes (`WHERE [UserId] IS NOT NULL`) and foreign keys in `StudentConfiguration`, `InstructorConfiguration`, and `AdminConfiguration`.
  * Generated and applied migration `20261127143333_AddIdentityAndUserLinks`.
  * Added `DbSeeder.SeedIdentityAsync(...)` to seed the platform roles (`Admin`, `Instructor`, `Student`) and link Identity accounts to their domain profiles.

### B. Security, Cookie Policy & Pipeline (`Program.cs`)
* Configured `AddIdentity<ApplicationUser, IdentityRole>` with:
  * Password rules: minimum 8 characters (uppercase, lowercase, digit, and special character).
  * Unique email enforcement (`RequireUniqueEmail = true`).
  * Account lockout: 15-minute lockout after 5 failed login attempts.
* Hardened the `Lumora.Auth` cookie:
  * `HttpOnly = true` and `SameSite = Lax`.
  * `SecurePolicy`: `SameAsRequest` in Development (for `http://localhost:5000`) and `Always` in Production.
  * Redirect paths: `/Account/Login`, `/Account/Logout`, `/Account/AccessDenied`.
* Registered `LumoraClaimsPrincipalFactory` so `FullName` is stored directly inside the encrypted auth cookie on sign-in.
* Added `app.UseAuthentication()` before `app.UseAuthorization()` and wired `SeedIdentityAsync` to run automatically at startup.

### C. Authentication Flows (`AccountController`)
* **`Register`:**
  * Restricted to `Student` or `Instructor` roles only (public `Admin` signup is blocked).
  * Creates the `ApplicationUser`, assigns the role, and creates the linked `Student` or `Instructor` record (with automatic rollback if any step fails).
* **`Login`:**
  * Blocks accounts with `AccountStatus.Suspended`.
  * Authenticates via `PasswordSignInAsync(..., lockoutOnFailure: true)` and safely redirects to `returnUrl` (`Url.IsLocalUrl`) or the user's role dashboard.
* **`Logout`:** `POST` action protected with `[ValidateAntiForgeryToken]` calling `SignOutAsync()`.
* **`ForgotPassword` & `ResetPassword`:** Generates real Identity password reset tokens and updates passwords (displays a **Development Preview Link** in `Development` mode until an SMTP service is connected).
* **`AccessDenied`:** Dedicated restriction page when a signed-in user tries to access a route outside their role.

### D. Authorization (RBAC) & IDOR Protection
* **Public (`[AllowAnonymous]`):** `HomeController`, `CatalogController`, `VerificationController`, `AccountController`.
* **Role-Protected:**
  * `StudentController` & `CheckoutController` → `[Authorize(Roles = PlatformRoles.Student)]`
  * `InstructorController` → `[Authorize(Roles = PlatformRoles.Instructor)]`
  * `AdminController` → `[Authorize(Roles = PlatformRoles.Admin)]`
  * `DashboardController` → `[Authorize]`
* **Removed Hardcoded IDs:**
  * Removed `studentId = "2"`, `instructorId = ""`, `adminId` action parameters, and the hidden `StudentId` input in `Views/Checkout/Index.cshtml`.
  * Controllers now resolve `StudentId`, `InstructorId`, and `AdminId` server-side from the authenticated user's `User.GetUserId()` (`Lumora.Web/Extensions/ClaimsPrincipalExtensions.cs`).
* **Layouts & Navigation Updates:**
  * Replaced static placeholder names/avatars in `_Layout.cshtml`, `_StudentLayout.cshtml`, `_InstructorLayout.cshtml`, and `_AdminLayout.cshtml` with `@User.GetFullName()` and `@User.GetInitials()`.
  * Replaced fake `Sign Out` links with real `POST /Account/Logout` forms protected by `@Html.AntiForgeryToken()`.
  * Removed the `Quick Prototype Role Access` bypass links from `Login.cshtml`.

---

## 2. How to Pull & Run Locally

1. Pull the latest changes from `main`:
   ```powershell
   git pull origin main
   ```
2. Run the app from Visual Studio (`F5` / `Ctrl+F5`) or the terminal:
   ```powershell
   dotnet run --project "Lumora project\Lumora.Web\Lumora.Web.csproj"
   ```
3. **No manual migration command needed:** On startup, `Program.cs` automatically runs `MigrateAsync()` and `SeedIdentityAsync()` so your local `LumoraDb` gets the Identity tables and test accounts ready immediately.

### Important Note for Your Feature Controllers
* Protect your controllers/actions with `[Authorize(Roles = PlatformRoles.Student)]` (or `Instructor` / `Admin`).
* Never accept `studentId`, `instructorId`, or `adminId` from query strings or form inputs — always resolve the current user from claims:
  ```csharp
  var userId = User.GetUserId();
  var student = await _unitOfWork.Students.FirstOrDefaultAsync(s => s.UserId == userId);
  ```

---

## 3. Test Accounts by Layer

| Layer / Role | Email | Password |
| :--- | :--- | :--- |
| **Admin** | `ahmedhany@gmail.com` | `Lumora@1` |
| **Instructor** | `habibakhaled@gmail.com` | `Lumora@2` |
| **Student** | `mariembadawy@gmail.com` | `Lumora@3` |

---

## 4. What to Test

1. **Guest Access (Not Signed In):**
   * Open `/`, `/Catalog`, and `/Verification` → should load normally.
   * Try opening `/Student/Dashboard`, `/Instructor/Dashboard`, `/Admin/Dashboard`, or `/Checkout` → should redirect to `/Account/Login`.
2. **Registration (`/Account/Register`):**
   * Register a new **Student** account and a new **Instructor** account, then sign in → each should redirect to its corresponding dashboard and display your name in the sidebar.
3. **Role-Based Access Control (RBAC):**
   * Sign in as **Student** (`mariembadawy@gmail.com` / `Lumora@3`) and try opening `/Instructor/Dashboard` or `/Admin/Dashboard` → should redirect to `/Account/AccessDenied`.
   * Repeat the cross-role check using the **Instructor** (`habibakhaled@gmail.com`) and **Admin** (`ahmedhany@gmail.com`) accounts.
4. **Lockout Protection:**
   * Enter a wrong password 5 times on a test account → the account locks for 15 minutes automatically.
5. **Forgot & Reset Password (`/Account/ForgotPassword`):**
   * Submit a registered email → click **Reset Password Now** in the development preview box, set a new password, and sign in with it.
6. **Sign Out & Cookie Verification:**
   * Click **Sign Out** → redirects to `/` and removes the `HttpOnly` `Lumora.Auth` cookie (`DevTools -> Application -> Cookies`).
