using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Petsis.Data;
using Petsis.Models.Entities;
using Petsis.Services;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı: SQLite (bağlantı dizesinde parola yok, dosya tabanlı)
var baglanti = builder.Configuration.GetConnectionString("PetsisDb")
    ?? throw new InvalidOperationException("PetsisDb bağlantı dizesi bulunamadı.");
builder.Services.AddDbContext<PetsisDbContext>(o => o.UseSqlite(baglanti));

// Kimlik doğrulama: ASP.NET Core Identity + roller
builder.Services.AddIdentity<Kullanici, IdentityRole>(o =>
    {
        // Ödevde admin şifresi "sau" istendiği için parola kuralları gevşetildi.
        o.Password.RequiredLength = 3;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.User.RequireUniqueEmail = true;
        o.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<PetsisDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Hesap/Giris";
    o.LogoutPath = "/Hesap/Cikis";
    o.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    o.ReturnUrlParameter = "donusUrl";
    // API isteklerinde giriş sayfasına yönlendirmek yerine 401/403 durum kodu dön
    o.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddScoped<ErisimServisi>();
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddControllersWithViews()
    .AddJsonOptions(o => o.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All));
builder.Services.AddOpenApi(); // REST API dokümanı: /openapi/v1.json
// Türkçe karakterlerin HTML çıktısında &#xF6; gibi kodlanmaması için
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(o =>
    o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

var app = builder.Build();

// Türkçe kültür (tarih ve ay adları). type="number" alanları her zaman nokta gönderdiği için
// ondalık ayıracı nokta, binlik ayıracı boşluk olarak ayarlandı.
var tr = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
tr.NumberFormat.NumberDecimalSeparator = tr.NumberFormat.CurrencyDecimalSeparator = ".";
tr.NumberFormat.NumberGroupSeparator = tr.NumberFormat.CurrencyGroupSeparator = " ";
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = tr;
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(tr),
    SupportedCultures = [tr],
    SupportedUICultures = [tr]
});

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapOpenApi();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Uygulama açılırken bekleyen migration'ları uygula
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PetsisDbContext>();
    db.Database.Migrate();
    await SeedData.YukleAsync(scope.ServiceProvider);
}

app.Run();
