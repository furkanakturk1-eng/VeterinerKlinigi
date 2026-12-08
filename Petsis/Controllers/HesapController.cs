using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Petsis.Models;
using Petsis.Models.Entities;
using Petsis.Models.ViewModels;

namespace Petsis.Controllers;

/// <summary>Üye olma, giriş ve çıkış işlemleri (ASP.NET Core Identity).</summary>
public class HesapController(SignInManager<Kullanici> signInManager, UserManager<Kullanici> userManager) : Controller
{
    [HttpGet, AllowAnonymous]
    public IActionResult Giris(string? donusUrl = null) => View(new GirisViewModel { DonusUrl = donusUrl });

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var sonuc = await signInManager.PasswordSignInAsync(model.Eposta, model.Sifre, model.BeniHatirla, lockoutOnFailure: true);
        if (sonuc.Succeeded)
        {
            if (!string.IsNullOrEmpty(model.DonusUrl) && Url.IsLocalUrl(model.DonusUrl))
                return Redirect(model.DonusUrl);
            return RedirectToAction("Index", "Home");
        }
        if (sonuc.IsLockedOut)
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme. Hesap birkaç dakika kilitlendi.");
        else
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(model);
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Kayit() => View(new KayitViewModel());

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var kullanici = new Kullanici
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            AdSoyad = model.AdSoyad,
            PhoneNumber = model.Telefon
        };
        var sonuc = await userManager.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Code == "DuplicateUserName" ? "Bu e-posta ile kayıtlı bir hesap var." : hata.Description);
            return View(model);
        }

        // Kendi kendine kayıt olan herkes "Üye" (hayvan sahibi) rolündedir.
        await userManager.AddToRoleAsync(kullanici, Roller.Uye);
        await signInManager.SignInAsync(kullanici, isPersistent: false);
        TempData["Basari"] = "Hoş geldiniz! Hesabınız oluşturuldu.";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    public IActionResult ErisimEngellendi() => View();
}
