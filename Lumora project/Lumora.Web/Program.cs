using Lumora.Data;
using Lumora.Extensions;
using Lumora.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found in appsettings.json.");

// 1. Presentation Tier: Kestrel limits, MVC, Caching & Session Cart
builder.AddLumoraPresentation();

// 2. Data Access Tier: DbContext, Unit of Work & Repositories
builder.Services.AddLumoraData(connectionString);

// 3. Security & Identity Tier: ASP.NET Core Identity, Auth Cookie & Rate Limiting
builder.Services.AddLumoraIdentityAndSecurity(builder.Environment);

// 4. Business Logic & Infrastructure Tiers: Services, Strategies, Observers, Storage, Payments & PDF
builder.Services.AddLumoraServices();

// 5. External HTTP Clients: Brevo Email & OpenRouter AI Assistants
builder.Services.AddLumoraExternalHttpClients(builder.Configuration);

var app = builder.Build();

// Automatically migrate & seed initial platform data if empty
await app.InitializeLumoraDatabaseAsync();

// Configure HTTP Request Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

// Map default route to Home/Index (Public Landing Page)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
