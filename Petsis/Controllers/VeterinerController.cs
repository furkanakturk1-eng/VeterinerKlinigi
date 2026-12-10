using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Petsis.Data;
using Petsis.Models;
using Petsis.Models.Entities;
using Petsis.Models.ViewModels;

namespace Petsis.Controllers;

[Authorize(Roles = Roller.Admin)]
public class VeterinerController(PetsisDbContext db, UserManager<Kullanici> userManager) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Index(int? uzmanlikId)
    {
        var sorgu = db.Veterinerler
            .Include(v => v.Klinik).Include(v => v.Uzmanliklar).Include(v => v.Hizmetler)
            .AsQueryable();
        if (uzmanlikId is not null)
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Id == uzmanlikId));

        ViewBag.Uzmanliklar = await db.Uzmanliklar.OrderBy(u => u.Ad).ToListAsync();
        ViewBag.SeciliUzmanlik = uzmanlikId;
        return View(await sorgu.OrderBy(v => v.AdSoyad).ToListAsync());
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var v = await db.Veterinerler
            .Include(x => x.Klinik).Include(x => x.Uzmanliklar).Include(x => x.Hizmetler)
            .Include(x => x.Musaitlikler).Include(x => x.Kullanici)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (v is null) return NotFound();
        ViewBag.YeniMusaitlik = new MusaitlikEkleViewModel { VeterinerId = id, Baslangic = new(9, 0), Bitis = new(17, 0) };
        return View(v);
    }

    public async Task<IActionResult> Create()
    {
        await ListeleriDoldurAsync();
        return View("Form", new VeterinerFormViewModel { KlinikId = await db.Klinikler.Select(k => k.Id).FirstOrDefaultAsync() });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Yeni hekim için şifre zorunludur.");
        if (await userManager.FindByEmailAsync(model.Eposta) is not null)
            ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta başka bir hesapta kullanılıyor.");
        if (!ModelState.IsValid)
        {
            await ListeleriDoldurAsync();
            return View("Form", model);
        }

        // Önce hekimin giriş hesabı, sonra hekim kaydı oluşturulur
        var hesap = new Kullanici { UserName = model.Eposta, Email = model.Eposta, AdSoyad = model.AdSoyad, EmailConfirmed = true };
        var sonuc = await userManager.CreateAsync(hesap, model.Sifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var e in sonuc.Errors) ModelState.AddModelError(string.Empty, e.Description);
            await ListeleriDoldurAsync();
            return View("Form", model);
        }
        await userManager.AddToRoleAsync(hesap, Roller.Veteriner);

        var veteriner = new Veteriner { KullaniciId = hesap.Id };
        await ModeldenAktarAsync(model, veteriner);
        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} eklendi. Şimdi müsaitlik saatlerini tanımlayın.";
        return RedirectToAction(nameof(Details), new { id = veteriner.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var v = await db.Veterinerler.Include(x => x.Uzmanliklar).Include(x => x.Hizmetler).Include(x => x.Kullanici)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (v is null) return NotFound();
        await ListeleriDoldurAsync();
        return View("Form", new VeterinerFormViewModel
        {
            Id = v.Id, AdSoyad = v.AdSoyad, Telefon = v.Telefon, Biyografi = v.Biyografi, KlinikId = v.KlinikId,
            Eposta = v.Kullanici?.Email ?? string.Empty,
            SeciliUzmanliklar = v.Uzmanliklar.Select(u => u.Id).ToList(),
            SeciliHizmetler = v.Hizmetler.Select(h => h.Id).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        var v = await db.Veterinerler.Include(x => x.Uzmanliklar).Include(x => x.Hizmetler).Include(x => x.Kullanici)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (v is null) return NotFound();

        var baskasi = await userManager.FindByEmailAsync(model.Eposta);
        if (baskasi is not null && baskasi.Id != v.KullaniciId)
            ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta başka bir hesapta kullanılıyor.");
        if (!ModelState.IsValid)
        {
            await ListeleriDoldurAsync();
            return View("Form", model);
        }

        await ModeldenAktarAsync(model, v);

        if (v.Kullanici is not null)
        {
            v.Kullanici.AdSoyad = model.AdSoyad;
            await userManager.SetEmailAsync(v.Kullanici, model.Eposta);
            await userManager.SetUserNameAsync(v.Kullanici, model.Eposta);
            if (!string.IsNullOrWhiteSpace(model.Sifre))
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(v.Kullanici);
                await userManager.ResetPasswordAsync(v.Kullanici, token, model.Sifre);
            }
        }
        await db.SaveChangesAsync();
        TempData["Basari"] = "Hekim bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var v = await db.Veterinerler.FindAsync(id);
        return v is null ? NotFound() : View(v);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var v = await db.Veterinerler.Include(x => x.Kullanici).FirstOrDefaultAsync(x => x.Id == id);
        if (v is null) return NotFound();
        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Randevu geçmişi olan hekim silinemez.";
            return RedirectToAction(nameof(Index));
        }
        db.Veterinerler.Remove(v);
        await db.SaveChangesAsync();
        if (v.Kullanici is not null) await userManager.DeleteAsync(v.Kullanici);
        TempData["Basari"] = "Hekim silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---- Müsaitlik saatleri ----

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(MusaitlikEkleViewModel model)
    {
        var v = await db.Veterinerler.Include(x => x.Musaitlikler).Include(x => x.Klinik)
            .FirstOrDefaultAsync(x => x.Id == model.VeterinerId);
        if (v is null) return NotFound();

        if (!ModelState.IsValid || model.Baslangic is null || model.Bitis is null)
            TempData["Hata"] = "Başlangıç ve bitiş saatini girin.";
        else if (model.Bitis <= model.Baslangic)
            TempData["Hata"] = "Bitiş saati başlangıçtan sonra olmalıdır.";
        else if (model.Baslangic < v.Klinik!.AcilisSaati || model.Bitis > v.Klinik.KapanisSaati)
            TempData["Hata"] = $"Müsaitlik kliniğin çalışma saatleri ({v.Klinik.AcilisSaati:HH\\:mm}–{v.Klinik.KapanisSaati:HH\\:mm}) içinde olmalıdır.";
        else if (v.Musaitlikler.Any(m => m.Gun == model.Gun && model.Baslangic < m.Bitis && m.Baslangic < model.Bitis))
            TempData["Hata"] = "Bu aralık aynı gündeki başka bir müsaitlikle çakışıyor.";
        else
        {
            v.Musaitlikler.Add(new Musaitlik { Gun = model.Gun, Baslangic = model.Baslangic.Value, Bitis = model.Bitis.Value });
            await db.SaveChangesAsync();
            TempData["Basari"] = "Müsaitlik eklendi.";
        }
        return RedirectToAction(nameof(Details), new { id = model.VeterinerId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var m = await db.Musaitlikler.FindAsync(id);
        if (m is null) return NotFound();
        db.Musaitlikler.Remove(m);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik silindi.";
        return RedirectToAction(nameof(Details), new { id = m.VeterinerId });
    }

    private async Task ModeldenAktarAsync(VeterinerFormViewModel model, Veteriner v)
    {
        v.AdSoyad = model.AdSoyad;
        v.Telefon = model.Telefon;
        v.Biyografi = model.Biyografi;
        v.KlinikId = model.KlinikId;
        v.Uzmanliklar.Clear();
        foreach (var u in await db.Uzmanliklar.Where(u => model.SeciliUzmanliklar.Contains(u.Id)).ToListAsync())
            v.Uzmanliklar.Add(u);
        v.Hizmetler.Clear();
        foreach (var h in await db.Hizmetler.Where(h => model.SeciliHizmetler.Contains(h.Id)).ToListAsync())
            v.Hizmetler.Add(h);
    }

    private async Task ListeleriDoldurAsync()
    {
        ViewBag.Klinikler = new SelectList(await db.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad");
        ViewBag.Uzmanliklar = await db.Uzmanliklar.OrderBy(u => u.Ad).ToListAsync();
        ViewBag.Hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }
}
