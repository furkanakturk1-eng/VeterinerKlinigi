using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Petsis.Data;
using Petsis.Models;
using Petsis.Models.Entities;
using Petsis.Services;

namespace Petsis.Controllers;

[Authorize]
public class EvcilHayvanController(PetsisDbContext db, ErisimServisi erisim, UserManager<Kullanici> userManager, IWebHostEnvironment env) : Controller
{
    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];

    public async Task<IActionResult> Index(string? ara)
    {
        var sorgu = (await erisim.HayvanlarAsync(User)).Include(h => h.Sahip).Include(h => h.AsiKayitlari).AsQueryable();
        if (!string.IsNullOrWhiteSpace(ara))
            sorgu = sorgu.Where(h => h.Ad.Contains(ara) || h.Tur.Contains(ara) || h.Sahip!.AdSoyad.Contains(ara));
        ViewBag.Ara = ara;
        return View(await sorgu.OrderBy(h => h.Ad).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        // Erişim filtresi uygulanmış sorgudan aranır: başkasının hayvanı için 404 döner.
        var hayvan = await (await erisim.HayvanlarAsync(User))
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
            .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
            .Include(h => h.Randevular).ThenInclude(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(h => h.Id == id);
        return hayvan is null ? NotFound() : View(hayvan);
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Create()
    {
        await SahipListesiAsync();
        return View("Form", new EvcilHayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddYears(-1)) });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Create(EvcilHayvan hayvan, IFormFile? fotograf)
    {
        // Üye başkası adına kayıt açamaz: sahip her zaman giriş yapan kullanıcıdır.
        if (!User.IsInRole(Roller.Admin)) hayvan.SahipId = ErisimServisi.KullaniciId(User)!;
        if (string.IsNullOrEmpty(hayvan.SahipId) || await userManager.FindByIdAsync(hayvan.SahipId) is null)
            ModelState.AddModelError(nameof(EvcilHayvan.SahipId), "Hayvan sahibini seçin.");
        FotografKontrol(fotograf);
        if (!ModelState.IsValid)
        {
            await SahipListesiAsync();
            return View("Form", hayvan);
        }
        hayvan.FotografYolu = await FotografKaydetAsync(fotograf);
        db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{hayvan.Ad} kaydedildi.";
        return RedirectToAction(nameof(Details), new { id = hayvan.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await (await erisim.HayvanlarAsync(User)).FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return NotFound();
        if (!ErisimServisi.HayvaniDuzenleyebilir(User, hayvan)) return Forbid();
        await SahipListesiAsync();
        return View("Form", hayvan);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo,SahipId")] EvcilHayvan form, IFormFile? fotograf)
    {
        var hayvan = await (await erisim.HayvanlarAsync(User)).FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null || id != form.Id) return NotFound();
        if (!ErisimServisi.HayvaniDuzenleyebilir(User, hayvan)) return Forbid();

        FotografKontrol(fotograf);
        if (!ModelState.IsValid)
        {
            form.FotografYolu = hayvan.FotografYolu;
            form.SahipId = hayvan.SahipId;
            await SahipListesiAsync();
            return View("Form", form);
        }
        hayvan.Ad = form.Ad;
        hayvan.Tur = form.Tur;
        hayvan.Irk = form.Irk;
        hayvan.DogumTarihi = form.DogumTarihi;
        hayvan.Kilo = form.Kilo;
        if (User.IsInRole(Roller.Admin) && await userManager.FindByIdAsync(form.SahipId) is not null)
            hayvan.SahipId = form.SahipId;
        if (fotograf is not null) hayvan.FotografYolu = await FotografKaydetAsync(fotograf);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Bilgiler güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await (await erisim.HayvanlarAsync(User)).FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return NotFound();
        return ErisimServisi.HayvaniDuzenleyebilir(User, hayvan) ? View(hayvan) : Forbid();
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await (await erisim.HayvanlarAsync(User)).FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return NotFound();
        if (!ErisimServisi.HayvaniDuzenleyebilir(User, hayvan)) return Forbid();
        db.EvcilHayvanlar.Remove(hayvan);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{hayvan.Ad} kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private void FotografKontrol(IFormFile? f)
    {
        if (f is null) return;
        if (f.Length > 2 * 1024 * 1024)
            ModelState.AddModelError("fotograf", "Fotoğraf en fazla 2 MB olabilir.");
        if (!IzinliUzantilar.Contains(Path.GetExtension(f.FileName).ToLowerInvariant()))
            ModelState.AddModelError("fotograf", "Yalnızca JPG, PNG veya WEBP yükleyebilirsiniz.");
    }

    private async Task<string?> FotografKaydetAsync(IFormFile? f)
    {
        if (f is null) return null;
        var klasor = Path.Combine(env.WebRootPath, "uploads");
        Directory.CreateDirectory(klasor);
        var ad = $"{Guid.NewGuid():N}{Path.GetExtension(f.FileName).ToLowerInvariant()}";
        await using var akim = System.IO.File.Create(Path.Combine(klasor, ad));
        await f.CopyToAsync(akim);
        return "/uploads/" + ad;
    }

    private async Task SahipListesiAsync()
    {
        if (!User.IsInRole(Roller.Admin)) return;
        var uyeler = await userManager.GetUsersInRoleAsync(Roller.Uye);
        ViewBag.Sahipler = new SelectList(uyeler.OrderBy(u => u.AdSoyad), "Id", "AdSoyad");
    }
}
