using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Petsis.Data;
using Petsis.Models;
using Petsis.Models.Entities;
using Petsis.Models.ViewModels;
using Petsis.Services;

namespace Petsis.Controllers;

[Authorize]
public class RandevuController(PetsisDbContext db, ErisimServisi erisim, RandevuServisi servis) : Controller
{
    public async Task<IActionResult> Index(RandevuDurumu? durum, bool gecmis = false)
    {
        var sorgu = (await erisim.RandevularAsync(User))
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet).Include(r => r.Veteriner)
            .AsQueryable();
        if (durum is not null) sorgu = sorgu.Where(r => r.Durum == durum);
        var simdi = DateTime.Now;
        sorgu = gecmis ? sorgu.Where(r => r.Baslangic < simdi).OrderByDescending(r => r.Baslangic)
                       : sorgu.Where(r => r.Baslangic >= simdi).OrderBy(r => r.Baslangic);
        ViewBag.Durum = durum;
        ViewBag.Gecmis = gecmis;
        return View(await sorgu.Take(200).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var r = await (await erisim.RandevularAsync(User))
            .Include(x => x.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(x => x.Hizmet).Include(x => x.Veteriner).Include(x => x.MuayeneNotu)
            .FirstOrDefaultAsync(x => x.Id == id);
        return r is null ? NotFound() : View(r);
    }

    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create(int? hayvanId, int? hizmetId)
    {
        await ListeleriDoldurAsync();
        return View(new RandevuFormViewModel
        {
            EvcilHayvanId = hayvanId ?? 0,
            HizmetId = hizmetId ?? 0,
            Tarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create(RandevuFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await servis.OlusturAsync(User, model.EvcilHayvanId, model.HizmetId, model.VeterinerId,
                model.Tarih!.Value.ToDateTime(model.Saat!.Value), model.SahipNotu);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Details), new { id = sonuc.Randevu!.Id });
            }
            // İş kuralı ihlali (çakışma, müsaitlik dışı vb.) kullanıcıya formda gösterilir
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }
        await ListeleriDoldurAsync();
        return View(model);
    }

    /// <summary>Form üzerindeki "uygun saatler" önerileri için JSON (aynı servis katmanı).</summary>
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih, int? veterinerId)
    {
        var liste = await servis.UygunSaatlerAsync(hizmetId, tarih, veterinerId);
        return Json(liste.Select(h => new { h.VeterinerId, h.AdSoyad, saatler = h.Saatler.Select(s => s.ToString("HH:mm")) }));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> Onayla(int id)
    {
        var sonuc = await servis.DurumDegistirAsync(User, id, onay: true, null);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> Reddet(int id, string? redNedeni)
    {
        var sonuc = await servis.DurumDegistirAsync(User, id, onay: false, redNedeni);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await servis.IptalAsync(User, id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var r = await (await erisim.RandevularAsync(User))
            .Include(x => x.EvcilHayvan).Include(x => x.Hizmet).Include(x => x.MuayeneNotu)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        ViewBag.Randevu = r;
        return View(r.MuayeneNotu ?? new MuayeneNotu { RandevuId = id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> MuayeneNotu(int id, [Bind("Tani,Tedavi,Notlar")] MuayeneNotu form)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await servis.MuayeneNotuKaydetAsync(User, id, form.Tani, form.Tedavi, form.Notlar);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }
        var r = await (await erisim.RandevularAsync(User)).Include(x => x.EvcilHayvan).Include(x => x.Hizmet)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        ViewBag.Randevu = r;
        form.RandevuId = id;
        return View(form);
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var r = await db.Randevular.Include(x => x.EvcilHayvan).Include(x => x.Hizmet).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        await ListeleriDoldurAsync();
        ViewBag.Randevu = r;
        return View(new RandevuFormViewModel
        {
            Id = r.Id, EvcilHayvanId = r.EvcilHayvanId, HizmetId = r.HizmetId, VeterinerId = r.VeterinerId,
            Tarih = DateOnly.FromDateTime(r.Baslangic), Saat = TimeOnly.FromDateTime(r.Baslangic), SahipNotu = r.SahipNotu
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Edit(int id, RandevuFormViewModel model)
    {
        var r = await db.Randevular.Include(x => x.EvcilHayvan).Include(x => x.Hizmet).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null || id != model.Id) return NotFound();
        if (ModelState.IsValid)
        {
            var sonuc = await servis.GuncelleAsync(id, model.VeterinerId, model.Tarih!.Value.ToDateTime(model.Saat!.Value));
            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }
        await ListeleriDoldurAsync();
        ViewBag.Randevu = r;
        return View(model);
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await db.Randevular.Include(x => x.EvcilHayvan).FirstOrDefaultAsync(x => x.Id == id);
        return r is null ? NotFound() : View(r);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var r = await db.Randevular.FindAsync(id);
        if (r is null) return NotFound();
        db.Randevular.Remove(r);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ListeleriDoldurAsync()
    {
        var hayvanlar = await (await erisim.HayvanlarAsync(User)).Include(h => h.Sahip).OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Hayvanlar = new SelectList(hayvanlar.Select(h => new
        {
            h.Id,
            Ad = User.IsInRole(Roller.Admin) ? $"{h.Ad} ({h.Tur}) · {h.Sahip?.AdSoyad}" : $"{h.Ad} ({h.Tur})"
        }), "Id", "Ad");
        var hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Hizmetler = new SelectList(hizmetler.Select(h => new { h.Id, Ad = $"{h.Ad} · {h.SureDakika} dk · {h.Ucret:#,0.##} ₺" }), "Id", "Ad");
        ViewBag.Hekimler = await db.Veterinerler.Include(v => v.Hizmetler).OrderBy(v => v.AdSoyad).ToListAsync();
    }
}
