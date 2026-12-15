using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petsis.Data;
using Petsis.Models;
using Petsis.Models.Entities;
using Petsis.Models.ViewModels;
using Petsis.Services;

namespace Petsis.Controllers;

public class HomeController(PetsisDbContext db, ErisimServisi erisim, UserManager<Kullanici> userManager) : Controller
{
    /// <summary>Role göre farklı genel bakış paneli gösterir.</summary>
    public async Task<IActionResult> Index(string aralik = "30g")
    {
        if (User.IsInRole(Roller.Admin)) return View("AdminPanel", await AdminPaneliAsync(aralik));
        if (User.IsInRole(Roller.Veteriner)) return View("VeterinerPanel", await VeterinerPaneliAsync());
        if (User.IsInRole(Roller.Uye)) return View("UyePanel", await UyePaneliAsync());
        return View(); // ziyaretçi tanıtım sayfası
    }

    private async Task<AdminPanelViewModel> AdminPaneliAsync(string aralik)
    {
        var bugun = DateTime.Today;
        DateTime? baslangic = aralik switch
        {
            "12a" => bugun.AddMonths(-12),
            "3a" => bugun.AddMonths(-3),
            "30g" => bugun.AddDays(-30),
            "bugun" => bugun,
            _ => null
        };
        var bitis = aralik == "bugun" ? bugun.AddDays(1) : DateTime.Now;

        // LINQ: seçilen aralıktaki randevular
        var randevular = await db.Randevular
            .Where(r => (baslangic == null || r.Baslangic >= baslangic) && r.Baslangic < bitis)
            .Select(r => new { r.Baslangic, r.Durum, r.Ucret, Hizmet = r.Hizmet!.Ad })
            .ToListAsync();

        var gecerli = randevular.Where(r => r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi).ToList();

        // Grafik: günlük (uzun aralıklarda haftalık/aylık) randevu sayısı
        var gruplar = aralik is "12a" or "tum"
            ? gecerli.GroupBy(r => new DateTime(r.Baslangic.Year, r.Baslangic.Month, 1)).OrderBy(g => g.Key)
                .Select(g => (Etiket: g.Key.ToString("MMM yy"), Adet: g.Count()))
            : gecerli.GroupBy(r => r.Baslangic.Date).OrderBy(g => g.Key)
                .Select(g => (Etiket: g.Key.ToString("d MMM"), Adet: g.Count()));

        var uyeler = await userManager.GetUsersInRoleAsync(Roller.Uye);
        return new AdminPanelViewModel
        {
            Aralik = aralik,
            BekleyenSayisi = await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            RandevuSayisi = gecerli.Count,
            Ciro = gecerli.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret),
            HayvanSayisi = await db.EvcilHayvanlar.CountAsync(),
            UyeSayisi = uyeler.Count,
            IptalOrani = randevular.Count == 0 ? 0 : 100.0 * randevular.Count(r => r.Durum == RandevuDurumu.IptalEdildi) / randevular.Count,
            GrafikEtiketler = gruplar.Select(g => g.Etiket).ToList(),
            GrafikDegerler = gruplar.Select(g => g.Adet).ToList(),
            HizmetDagilimi = gecerli.GroupBy(r => r.Hizmet)
                .Select(g => (g.Key, g.Count(), g.Sum(x => x.Ucret)))
                .OrderByDescending(x => x.Item2).ToList(),
            SonRandevular = await db.Randevular
                .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
                .OrderByDescending(r => r.OlusturmaTarihi).Take(6).ToListAsync(),
            BugunHekimler = (await db.Veterinerler
                .Select(v => new { v.AdSoyad, Adet = v.Randevular.Count(r => r.Baslangic >= bugun && r.Baslangic < bugun.AddDays(1)
                    && (r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Bekliyor)) })
                .ToListAsync()).Select(x => (x.AdSoyad, x.Adet)).ToList()
        };
    }

    private async Task<VeterinerPanelViewModel> VeterinerPaneliAsync()
    {
        var bugun = DateTime.Today;
        var randevular = (await erisim.RandevularAsync(User))
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip).Include(r => r.Hizmet);
        var vetId = await erisim.VeterinerIdAsync(User);
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
        return new VeterinerPanelViewModel
        {
            AdSoyad = await db.Veterinerler.Where(v => v.Id == vetId).Select(v => v.AdSoyad).FirstOrDefaultAsync() ?? "",
            Bugun = await randevular.Where(r => r.Baslangic >= bugun && r.Baslangic < bugun.AddDays(1)
                    && r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi)
                .OrderBy(r => r.Baslangic).ToListAsync(),
            Bekleyenler = await randevular.Where(r => r.Durum == RandevuDurumu.Bekliyor && r.Baslangic >= DateTime.Now)
                .OrderBy(r => r.Baslangic).ToListAsync(),
            NotBekleyen = await randevular.CountAsync(r => r.Durum == RandevuDurumu.Onaylandi && r.Baslangic < DateTime.Now),
            BuAyTamamlanan = await randevular.CountAsync(r => r.Durum == RandevuDurumu.Tamamlandi && r.Baslangic >= ayBasi)
        };
    }

    private async Task<UyePanelViewModel> UyePaneliAsync()
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var hayvanlar = await erisim.HayvanlarAsync(User);
        return new UyePanelViewModel
        {
            Hayvanlar = await hayvanlar.OrderBy(h => h.Ad).ToListAsync(),
            YaklasanRandevular = await (await erisim.RandevularAsync(User))
                .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
                .Where(r => r.Baslangic >= DateTime.Now && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
                .OrderBy(r => r.Baslangic).Take(5).ToListAsync(),
            YaklasanAsilar = await db.AsiKayitlari.Include(a => a.EvcilHayvan)
                .Where(a => hayvanlar.Any(h => h.Id == a.EvcilHayvanId) && a.SonrakiDozTarihi != null
                            && a.SonrakiDozTarihi <= bugun.AddDays(60))
                .OrderBy(a => a.SonrakiDozTarihi).ToListAsync()
        };
    }

    /// <summary>404, 403 vb. durum kodları için sayfa.</summary>
    [Route("Home/Durum/{kod:int}")]
    public IActionResult Durum(int kod)
    {
        ViewBag.Kod = kod;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
