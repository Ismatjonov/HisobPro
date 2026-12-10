using HisobPro.Infrastructure;
using HisobPro.Infrastructure.Identity;
using HisobPro.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using HisobPro.Web.Services;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var dataProtectionPath = builder.Configuration["DataProtection:KeysDirectory"];
if (string.IsNullOrWhiteSpace(dataProtectionPath))
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("Set DataProtection:KeysDirectory to a persistent protected directory in non-development environments.");
    dataProtectionPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "data-protection-keys");
}
dataProtectionPath = Path.GetFullPath(dataProtectionPath, builder.Environment.ContentRootPath);
Directory.CreateDirectory(dataProtectionPath);
var dataProtection = builder.Services.AddDataProtection()
    .SetApplicationName("HisobPro")
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath));
if (!builder.Environment.IsDevelopment())
{
    var certificatePath = builder.Configuration["DataProtection:CertificatePath"];
    var certificatePassword = builder.Configuration["DataProtection:CertificatePassword"];
    if (string.IsNullOrWhiteSpace(certificatePath) || string.IsNullOrWhiteSpace(certificatePassword) || !File.Exists(certificatePath))
        throw new InvalidOperationException("Set a Data Protection certificate path and password in the secret store for non-development environments.");
    var certificate = X509CertificateLoader.LoadPkcs12FromFile(certificatePath, certificatePassword, X509KeyStorageFlags.EphemeralKeySet);
    dataProtection.ProtectKeysWithCertificate(certificate);
}

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<TenantAccessService>();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    foreach (var proxy in builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
    {
        if (!IPAddress.TryParse(proxy, out var address))
            throw new InvalidOperationException($"Invalid trusted proxy IP address: {proxy}");
        options.KnownProxies.Add(address);
    }
});
builder.Services.AddIdentityApiEndpoints<ApplicationUser>(options =>
    {
        var developmentRegistration = builder.Environment.IsDevelopment();
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = developmentRegistration ? 8 : 10;
        options.Password.RequireDigit = !developmentRegistration;
        options.Password.RequireUppercase = !developmentRegistration;
        options.Password.RequireLowercase = !developmentRegistration;
        options.Password.RequireNonAlphanumeric = !developmentRegistration;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.SignIn.RequireConfirmedEmail = !developmentRegistration;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = builder.Environment.IsDevelopment() ? "HisobPro.Auth" : "__Host-HisobPro.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Path = "/";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.Cookie.MaxAge = TimeSpan.FromDays(14);
});
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddTransient<IEmailSender<ApplicationUser>, DevelopmentIdentityEmailSender>();
}
else
{
    var email = builder.Configuration.GetSection("Email");
    if (string.IsNullOrWhiteSpace(email["SmtpHost"]) || email.GetValue<int>("SmtpPort") <= 0 ||
        string.IsNullOrWhiteSpace(email["Username"]) || string.IsNullOrWhiteSpace(email["Password"]) ||
        string.IsNullOrWhiteSpace(email["FromAddress"]) || !email.GetValue("EnableSsl", true))
        throw new InvalidOperationException("Production email is not configured. Set the Email SMTP settings through environment variables or a secret store.");
    builder.Services.AddTransient<IEmailSender<ApplicationUser>, SmtpIdentityEmailSender>();
}
builder.Services.AddRateLimiter(options => options.AddPolicy("auth", context =>
    RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        })).AddPolicy("invite", context =>
    RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(10),
            QueueLimit = 0,
            AutoReplenishment = true
        })));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var pendingMigrations = await db.Database.GetPendingMigrationsAsync();
    if (pendingMigrations.Any())
    {
        app.Logger.LogInformation("Applying {MigrationCount} pending HisobPro database migrations: {Migrations}",
            pendingMigrations.Count(), string.Join(", ", pendingMigrations));
        await db.Database.MigrateAsync();
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseForwardedHeaders();
app.UseHttpsRedirection();
app.UseRouting();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

var auth = app.MapGroup("/api/auth").RequireRateLimiting("auth");
auth.MapIdentityApi<ApplicationUser>();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

public partial class Program { }
