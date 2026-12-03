using System.Globalization;
using LicenseManagementSystem.Data;
using LicenseManagementSystem.Data.Repositories;
using LicenseManagementSystem.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.Authorization;

var builder = WebApplication.CreateBuilder(args);

// ── Localization ──────────────────────────────────────────────────────────
builder.Services.AddLocalization(opts => opts.ResourcesPath = "Resources");
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AppLocalizer>();

// ── Cookie Authentication ─────────────────────────────────────────────────
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath         = "/Account/Login";
        options.LogoutPath        = "/Account/Logout";
        options.AccessDeniedPath  = "/Account/Login";
        options.ExpireTimeSpan    = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

// ── MVC — tüm controller'lar varsayılan olarak [Authorize] ───────────────
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AuthorizeFilter());

    static bool IsTr() =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr";

    var mp = options.ModelBindingMessageProvider;

    mp.SetValueMustNotBeNullAccessor(_ =>
        IsTr() ? "Bu alan zorunludur." : "This field is required.");

    mp.SetMissingBindRequiredValueAccessor(_ =>
        IsTr() ? "Bu alan zorunludur." : "This field is required.");

    mp.SetValueIsInvalidAccessor(_ =>
        IsTr() ? "Geçersiz değer." : "The value is invalid.");

    mp.SetAttemptedValueIsInvalidAccessor((v, _) =>
        IsTr() ? $"'{v}' geçersiz bir değerdir." : $"The value '{v}' is not valid.");

    mp.SetNonPropertyValueMustBeANumberAccessor(() =>
        IsTr() ? "Lütfen bir sayı giriniz." : "The value must be a number.");

    mp.SetValueMustBeANumberAccessor(_ =>
        IsTr() ? "Lütfen geçerli bir sayı giriniz." : "The value must be a number.");

    mp.SetNonPropertyAttemptedValueIsInvalidAccessor(v =>
        IsTr() ? $"'{v}' geçersiz bir değerdir." : $"The value '{v}' is not valid.");

    mp.SetNonPropertyUnknownValueIsInvalidAccessor(() =>
        IsTr() ? "Girilen değer geçersiz." : "The supplied value is invalid.");

    mp.SetUnknownValueIsInvalidAccessor(_ =>
        IsTr() ? "Girilen değer geçersiz." : "The supplied value is invalid.");

    mp.SetMissingKeyOrValueAccessor(() =>
        IsTr() ? "Anahtar veya değer eksik." : "A value is required.");

}).AddViewLocalization();

// ── PostgreSQL (Npgsql Saf SQL Katmanı — EF Core kullanılmaz) ─────────────
builder.Services.AddSingleton<IDbConnectionFactory, NpgsqlConnectionFactory>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IProviderRepository, ProviderRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ILicenseRepository, LicenseRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IMailLogRepository, MailLogRepository>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IVtysReportsRepository, VtysReportsRepository>();

// ── E-posta ve arka plan servisleri ──────────────────────────────────────
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddHostedService<LicenseExpirationService>();

var app = builder.Build();

// ── Başlangıç kontrolü: varsayılan admin yoksa PostgreSQL'e ekle ──────────
using (var scope = app.Services.CreateScope())
{
    var logger   = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var userRepo = scope.ServiceProvider.GetRequiredService<IUserRepository>();
    try
    {
        await userRepo.EnsureDefaultUserAsync(
            "meryemakbaba",
            BCrypt.Net.BCrypt.HashPassword("meryem23"));
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "PostgreSQL başlangıç kullanıcı kontrolü atlandı.");
    }
}

// ── Desteklenen kültürler ─────────────────────────────────────────────────
var supportedCultures = new[] { new CultureInfo("en"), new CultureInfo("tr") };

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en"),
    SupportedCultures     = supportedCultures,
    SupportedUICultures   = supportedCultures,
    RequestCultureProviders = new List<IRequestCultureProvider>
    {
        new CookieRequestCultureProvider(),
        new QueryStringRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider()
    }
};

app.UseRequestLocalization(localizationOptions);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
