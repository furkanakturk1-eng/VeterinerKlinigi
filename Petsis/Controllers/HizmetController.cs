using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Petsis.Data;
using Petsis.Models;
using Petsis.Models.Entities;

namespace Petsis.Controllers;

[Authorize(Roles = Roller.Admin)]
public class HizmetController(PetsisDbContext db) : Controller
{
    [AllowAnonymous] // hizmet listesi herkese açık (ziyaretçiler fiyatları görebilir)
    public async Task<IActionResult> Index()
    {
        var hizmetler = await db.Hizmetler.Include(h => h.Klinik).Include(h => h.Veterinerler)
            .OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad).ToListAsync();
        return View(hizmetler);
    }

    public async Task<IActionResult> Create()
    {
        await KlinikListesiAsync();
        return View("Form", new Hizmet { KlinikId = await db.Klinikler.Select(k => k.Id).FirstOrDefaultAsync() });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Hizmet hizmet)
    {
        if (!await db.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
            ModelState.AddModelError(nameof(Hizmet.KlinikId), "Geçerli bir klinik seçin.");
        if (!ModelState.IsValid)
        {
            await KlinikListesiAsync();
            return View("Form", hizmet);
        }
        db.Hizmetler.Add(hizmet);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{hizmet.Ad} hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null) return NotFound();
        await KlinikListesiAsync();
        return View("Form", hizmet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Hizmet hizmet)
    {
        if (id != hizmet.Id) return BadRequest();
        if (!await db.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
            ModelState.AddModelError(nameof(Hizmet.KlinikId), "Geçerli bir klinik seçin.");
        if (!ModelState.IsValid)
        {
            await KlinikListesiAsync();
            return View("Form", hizmet);
        }
        db.Update(hizmet);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null) return NotFound();
        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }
        db.Hizmetler.Remove(hizmet);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task KlinikListesiAsync() =>
        ViewBag.Klinikler = new SelectList(await db.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad");
}
