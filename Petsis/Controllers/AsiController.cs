using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petsis.Data;
using Petsis.Models.Entities;
using Petsis.Services;

namespace Petsis.Controllers;

/// <summary>Aşı kayıtları. Hayvanı görebilen her kullanıcı (sahibi, ilgili veteriner, admin) aşı ekleyebilir.</summary>
[Authorize]
public class AsiController(PetsisDbContext db, ErisimServisi erisim) : Controller
{
    private async Task<EvcilHayvan?> HayvanAsync(int hayvanId) =>
        await (await erisim.HayvanlarAsync(User)).FirstOrDefaultAsync(h => h.Id == hayvanId);

    private async Task<AsiKaydi?> KayitAsync(int id)
    {
        var hayvanlar = await erisim.HayvanlarAsync(User);
        return await db.AsiKayitlari.Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && hayvanlar.Any(h => h.Id == a.EvcilHayvanId));
    }

    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await HayvanAsync(hayvanId);
        if (hayvan is null) return NotFound();
        return View("Form", new AsiKaydi { EvcilHayvanId = hayvanId, EvcilHayvan = hayvan, YapilmaTarihi = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AsiKaydi kayit)
    {
        var hayvan = await HayvanAsync(kayit.EvcilHayvanId);
        if (hayvan is null) return NotFound();
        if (!ModelState.IsValid)
        {
            kayit.EvcilHayvan = hayvan;
            return View("Form", kayit);
        }
        db.AsiKayitlari.Add(kayit);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{kayit.AsiAdi} aşısı kaydedildi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var kayit = await KayitAsync(id);
        return kayit is null ? NotFound() : View("Form", kayit);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi form)
    {
        var kayit = await KayitAsync(id);
        if (kayit is null || id != form.Id) return NotFound();
        if (!ModelState.IsValid)
        {
            form.EvcilHayvanId = kayit.EvcilHayvanId;
            form.EvcilHayvan = kayit.EvcilHayvan;
            return View("Form", form);
        }
        kayit.AsiAdi = form.AsiAdi;
        kayit.YapilmaTarihi = form.YapilmaTarihi;
        kayit.SonrakiDozTarihi = form.SonrakiDozTarihi;
        await db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var kayit = await KayitAsync(id);
        return kayit is null ? NotFound() : View(kayit);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var kayit = await KayitAsync(id);
        if (kayit is null) return NotFound();
        db.AsiKayitlari.Remove(kayit);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }
}
