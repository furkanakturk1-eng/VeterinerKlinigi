using Microsoft.EntityFrameworkCore;
using Petsis.Data;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı: SQLite (bağlantı dizesinde parola yok, dosya tabanlı)
var baglanti = builder.Configuration.GetConnectionString("PetsisDb")
    ?? throw new InvalidOperationException("PetsisDb bağlantı dizesi bulunamadı.");
builder.Services.AddDbContext<PetsisDbContext>(o => o.UseSqlite(baglanti));

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Uygulama açılırken bekleyen migration'ları uygula
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PetsisDbContext>();
    db.Database.Migrate();
}

app.Run();
