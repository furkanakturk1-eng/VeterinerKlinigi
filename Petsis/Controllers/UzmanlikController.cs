using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petsis.Data;
using Petsis.Models;
using Petsis.Models.Entities;

namespace Petsis.Controllers;

[Authorize(Roles = Roller.Admin)]
public class UzmanlikController(PetsisDbContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Uzmanliklar.Include(u => u.Veterinerler).OrderBy(u => u.Ad).ToListAsync());

    public IActionResult Create() => View("Form", new Uzmanlik());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Uzmanlik uzmanlik)
    {
        if (await db.Uzmanliklar.AnyAsync(u => u.Ad == uzmanlik.Ad))
            ModelState.AddModelError(nameof(Uzmanlik.Ad), "Bu uzmanlık zaten tanımlı.");
        if (!ModelState.IsValid) return View("Form", uzmanlik);
        db.Uzmanliklar.Add(uzmanlik);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Uzmanlık eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var u = await db.Uzmanliklar.FindAsync(id);
        return u is null ? NotFound() : View("Form", u);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Uzmanlik uzmanlik)
    {
        if (id != uzmanlik.Id) return BadRequest();
        if (await db.Uzmanliklar.AnyAsync(u => u.Ad == uzmanlik.Ad && u.Id != id))
            ModelState.AddModelError(nameof(Uzmanlik.Ad), "Bu uzmanlık zaten tanımlı.");
        if (!ModelState.IsValid) return View("Form", uzmanlik);
        db.Update(uzmanlik);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Uzmanlık güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var u = await db.Uzmanliklar.FindAsync(id);
        return u is null ? NotFound() : View(u);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var u = await db.Uzmanliklar.FindAsync(id);
        if (u is null) return NotFound();
        db.Uzmanliklar.Remove(u);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Uzmanlık silindi.";
        return RedirectToAction(nameof(Index));
    }
}
