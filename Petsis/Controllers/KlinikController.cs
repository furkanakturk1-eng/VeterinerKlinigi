using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petsis.Data;
using Petsis.Models;
using Petsis.Models.Entities;

namespace Petsis.Controllers;

[Authorize(Roles = Roller.Admin)]
public class KlinikController(PetsisDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var klinikler = await db.Klinikler
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .OrderBy(k => k.Ad)
            .ToListAsync();
        return View(klinikler);
    }

    public IActionResult Create() => View("Form", new Klinik());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Klinik klinik)
    {
        if (!ModelState.IsValid) return View("Form", klinik);
        db.Klinikler.Add(klinik);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{klinik.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var klinik = await db.Klinikler.FindAsync(id);
        return klinik is null ? NotFound() : View("Form", klinik);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Klinik klinik)
    {
        if (id != klinik.Id) return BadRequest();
        if (!ModelState.IsValid) return View("Form", klinik);
        db.Update(klinik);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var klinik = await db.Klinikler.Include(k => k.Hizmetler).Include(k => k.Veterinerler)
            .FirstOrDefaultAsync(k => k.Id == id);
        return klinik is null ? NotFound() : View(klinik);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var klinik = await db.Klinikler.Include(k => k.Hizmetler).Include(k => k.Veterinerler)
            .FirstOrDefaultAsync(k => k.Id == id);
        if (klinik is null) return NotFound();
        if (klinik.Hizmetler.Count > 0 || klinik.Veterinerler.Count > 0)
        {
            TempData["Hata"] = "Hizmeti veya hekimi olan klinik silinemez. Önce onları taşıyın ya da silin.";
            return RedirectToAction(nameof(Index));
        }
        db.Klinikler.Remove(klinik);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Klinik silindi.";
        return RedirectToAction(nameof(Index));
    }
}
