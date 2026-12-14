using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Petsis.Models;
using Petsis.Models.Entities;

namespace Petsis.Data;

/// <summary>Uygulama ilk açıldığında roller, admin hesabı ve örnek verileri oluşturur.</summary>
public static class SeedData
{
    public const string AdminEposta = "b211200006@sakarya.edu.tr";
    public const string AdminSifre = "sau";

    public static async Task YukleAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<PetsisDbContext>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<Kullanici>>();

        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));

        await KullaniciOlusturAsync(userManager, AdminEposta, AdminSifre, "Sistem Yöneticisi", Roller.Admin);

        if (await db.Klinikler.AnyAsync()) return;

        var klinik = new Klinik
        {
            Ad = "Petsis Merkez Veteriner Kliniği",
            Adres = "Esentepe Kampüsü, Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(19, 0)
        };
        var muayene = new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 750, Aciklama = "Genel sağlık kontrolü", Klinik = klinik };
        var asi = new Hizmet { Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 500, Aciklama = "Karma, kuduz, iç-dış parazit vb.", Klinik = klinik };
        var kisir = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 6000, Aciklama = "Ameliyat ve kısa gözlem", Klinik = klinik };
        var dis = new Hizmet { Ad = "Diş Temizliği", SureDakika = 60, Ucret = 2500, Aciklama = "Ultrasonik diş taşı temizliği", Klinik = klinik };
        var tiras = new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 60, Ucret = 1200, Aciklama = "Yıkama, tıraş, tırnak kesimi", Klinik = klinik };

        var kucuk = new Uzmanlik { Ad = "Küçük Hayvan" };
        var egzotik = new Uzmanlik { Ad = "Egzotik Hayvan" };
        var cerrahi = new Uzmanlik { Ad = "Cerrahi" };
        var derma = new Uzmanlik { Ad = "Dermatoloji" };

        var elifHesap = await KullaniciOlusturAsync(userManager, "elif@petsis.com", "vet123", "Dr. Elif Yılmaz", Roller.Veteriner);
        var mertHesap = await KullaniciOlusturAsync(userManager, "mert@petsis.com", "vet123", "Dr. Mert Kaya", Roller.Veteriner);
        var zeynepHesap = await KullaniciOlusturAsync(userManager, "zeynep@petsis.com", "vet123", "Dr. Zeynep Demir", Roller.Veteriner);

        var elif = new Veteriner
        {
            AdSoyad = "Dr. Elif Yılmaz", Klinik = klinik, KullaniciId = elifHesap.Id, Telefon = "0555 111 11 11",
            Biyografi = "Kedi ve köpek iç hastalıkları, deri hastalıkları.",
            Uzmanliklar = { kucuk, derma }, Hizmetler = { muayene, asi, tiras }
        };
        var mert = new Veteriner
        {
            AdSoyad = "Dr. Mert Kaya", Klinik = klinik, KullaniciId = mertHesap.Id, Telefon = "0555 222 22 22",
            Biyografi = "Yumuşak doku cerrahisi ve diş tedavileri.",
            Uzmanliklar = { cerrahi, kucuk }, Hizmetler = { muayene, kisir, dis }
        };
        var zeynep = new Veteriner
        {
            AdSoyad = "Dr. Zeynep Demir", Klinik = klinik, KullaniciId = zeynepHesap.Id, Telefon = "0555 333 33 33",
            Biyografi = "Kuş, sürüngen ve kemirgen hastaları.",
            Uzmanliklar = { egzotik }, Hizmetler = { muayene, asi }
        };

        // Hafta içi 09:00-17:00 çalışma; Zeynep Hanım cumartesi de çalışıyor
        foreach (var v in new[] { elif, mert, zeynep })
            for (var g = DayOfWeek.Monday; g <= DayOfWeek.Friday; g++)
                v.Musaitlikler.Add(new Musaitlik { Gun = g, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) });
        zeynep.Musaitlikler.Add(new Musaitlik { Gun = DayOfWeek.Saturday, Baslangic = new TimeOnly(10, 0), Bitis = new TimeOnly(14, 0) });

        db.Veterinerler.AddRange(elif, mert, zeynep);
        db.Hizmetler.AddRange(muayene, asi, kisir, dis, tiras);
        await db.SaveChangesAsync();

        // Örnek üyeler ve hayvanları
        var ayse = await KullaniciOlusturAsync(userManager, "ayse@petsis.com", "uye123", "Ayşe Çelik", Roller.Uye);
        var can = await KullaniciOlusturAsync(userManager, "can@petsis.com", "uye123", "Can Öztürk", Roller.Uye);

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var pamuk = new EvcilHayvan
        {
            Ad = "Pamuk", Tur = "Kedi", Irk = "Van Kedisi", DogumTarihi = bugun.AddYears(-2).AddMonths(-3), Kilo = 4.2m, SahipId = ayse.Id,
            AsiKayitlari =
            {
                new AsiKaydi { AsiAdi = "Karma (FVRCP)", YapilmaTarihi = bugun.AddMonths(-11), SonrakiDozTarihi = bugun.AddDays(20) },
                new AsiKaydi { AsiAdi = "Kuduz", YapilmaTarihi = bugun.AddMonths(-6), SonrakiDozTarihi = bugun.AddMonths(6) },
                new AsiKaydi { AsiAdi = "İç Parazit", YapilmaTarihi = bugun.AddMonths(-4), SonrakiDozTarihi = bugun.AddDays(-5) }
            }
        };
        var boncuk = new EvcilHayvan { Ad = "Boncuk", Tur = "Muhabbet Kuşu", DogumTarihi = bugun.AddYears(-1), Kilo = 0.04m, SahipId = ayse.Id };
        var karabas = new EvcilHayvan
        {
            Ad = "Karabaş", Tur = "Köpek", Irk = "Kangal", DogumTarihi = bugun.AddYears(-4), Kilo = 48.5m, SahipId = can.Id,
            AsiKayitlari = { new AsiKaydi { AsiAdi = "Karma (DHPPi+L)", YapilmaTarihi = bugun.AddMonths(-2), SonrakiDozTarihi = bugun.AddMonths(10) } }
        };
        db.EvcilHayvanlar.AddRange(pamuk, boncuk, karabas);
        await db.SaveChangesAsync();

        OrnekRandevular(db, [elif, mert, zeynep], [pamuk, boncuk, karabas]);
        await db.SaveChangesAsync();
    }

    /// <summary>Panellerde grafik/rapor görünsün diye son 60 güne ait geçmiş ve yaklaşan örnek randevular.</summary>
    private static void OrnekRandevular(PetsisDbContext db, Veteriner[] hekimler, EvcilHayvan[] hayvanlar)
    {
        string[] tanilar = ["Genel durum iyi", "Hafif dermatit", "Kulak enfeksiyonu", "Diş taşı", "Parazit kontrolü temiz"];
        var sayac = 0;
        for (var gunOnce = 60; gunOnce >= -3; gunOnce--)
        {
            var gun = DateTime.Today.AddDays(-gunOnce);
            if (gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
            if (gunOnce == 0) continue; // bugün için örnek oluşturma
            var adet = 1 + sayac % 3;
            for (var i = 0; i < adet; i++, sayac++)
            {
                var hekim = hekimler[sayac % hekimler.Length];
                var kisaHizmetler = hekim.Hizmetler.Where(h => h.SureDakika <= 60).ToList(); // örnekte ameliyat yok
                var hizmet = kisaHizmetler[(sayac / 3) % kisaHizmetler.Count];
                var hayvan = hayvanlar[(sayac / 2) % hayvanlar.Length];
                var bas = gun.AddHours(9 + i * 2 + sayac % 2);
                var durum = gunOnce < 0 ? (i == 0 ? RandevuDurumu.Bekliyor : RandevuDurumu.Onaylandi)
                          : sayac % 9 == 0 ? RandevuDurumu.IptalEdildi
                          : sayac % 11 == 0 ? RandevuDurumu.Reddedildi
                          : RandevuDurumu.Tamamlandi;
                var r = new Randevu
                {
                    EvcilHayvan = hayvan, Veteriner = hekim, Hizmet = hizmet,
                    Baslangic = bas, Bitis = bas.AddMinutes(hizmet.SureDakika),
                    SureDakika = hizmet.SureDakika, Ucret = hizmet.Ucret, Durum = durum,
                    OlusturmaTarihi = bas.AddDays(-3),
                    RedNedeni = durum == RandevuDurumu.Reddedildi ? "Hekim o saatte ameliyatta" : null
                };
                if (durum == RandevuDurumu.Tamamlandi)
                    r.MuayeneNotu = new MuayeneNotu { Tani = tanilar[sayac % tanilar.Length], Tedavi = "Kontrol önerildi", Tarih = r.Bitis };
                db.Randevular.Add(r);
            }
        }
    }

    private static async Task<Kullanici> KullaniciOlusturAsync(UserManager<Kullanici> um, string eposta, string sifre, string adSoyad, string rol)
    {
        var kullanici = await um.FindByEmailAsync(eposta);
        if (kullanici is null)
        {
            kullanici = new Kullanici { UserName = eposta, Email = eposta, AdSoyad = adSoyad, EmailConfirmed = true };
            var sonuc = await um.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
                throw new InvalidOperationException($"{eposta} oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        }
        if (!await um.IsInRoleAsync(kullanici, rol))
            await um.AddToRoleAsync(kullanici, rol);
        return kullanici;
    }
}
