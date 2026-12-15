using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Petsis.Mcp;
using Petsis.Models.Entities;

namespace Petsis.Controllers;

/// <summary>Kullanıcının MCP (yapay zekâ asistanı) bağlantı anahtarını yönettiği sayfa.</summary>
[Authorize]
public class ProfilController(UserManager<Kullanici> userManager) : Controller
{
    public async Task<IActionResult> Mcp()
    {
        var k = await userManager.GetUserAsync(User);
        ViewBag.AnahtarVar = k?.McpAnahtarOzeti is not null;
        ViewBag.Adres = $"{Request.Scheme}://{Request.Host}/mcp";
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarOlustur()
    {
        var k = await userManager.GetUserAsync(User);
        if (k is null) return Challenge();
        var anahtar = McpAnahtarDogrulama.YeniAnahtar();
        k.McpAnahtarOzeti = McpAnahtarDogrulama.Ozet(anahtar);
        await userManager.UpdateAsync(k);
        TempData["YeniAnahtar"] = anahtar; // yalnızca bir kez gösterilir
        return RedirectToAction(nameof(Mcp));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarSil()
    {
        var k = await userManager.GetUserAsync(User);
        if (k is null) return Challenge();
        k.McpAnahtarOzeti = null;
        await userManager.UpdateAsync(k);
        TempData["Basari"] = "MCP anahtarı iptal edildi.";
        return RedirectToAction(nameof(Mcp));
    }
}
