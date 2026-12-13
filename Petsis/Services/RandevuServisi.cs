using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Petsis.Data;
using Petsis.Models;
using Petsis.Models.Entities;

namespace Petsis.Services;

public record IslemSonucu(bool Basarili, string Mesaj, Randevu? Randevu = null)
{
    public static IslemSonucu Hata(string mesaj) => new(false, mesaj);
}

public record UygunHekim(int VeterinerId, string AdSoyad, List<TimeOnly> Saatler);

/// <summary>
/// Randevu iş kuralları tek yerde: uygun saat hesaplama, çakışma kontrolü, oluşturma, onay/red, iptal.
/// MVC controller'ları, REST API ve MCP araçları aynı servisi kullanır.
/// </summary>
public class RandevuServisi(PetsisDbContext db, ErisimServisi erisim)
{
    /// <summary>Uygun saat listesinde kullanılan adım aralığı (dakika).</summary>
    public const int SlotAdimi = 15;

    /// <summary>Çakışma hesabında yer kaplayan durumlar.</summary>
    private static readonly RandevuDurumu[] AktifDurumlar = [RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi];

    /// <summary>Seçilen tarihte, seçilen hizmeti verebilen hekimleri ve boş başlangıç saatlerini döndürür.</summary>
    public async Task<List<UygunHekim>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
    {
        var hizmet = await db.Hizmetler.Include(h => h.Klinik).FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null) return [];

        var gun = tarih.DayOfWeek;
        var hekimler = await db.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .Include(v => v.Musaitlikler.Where(m => m.Gun == gun))
            .Include(v => v.Klinik)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var hekimIdleri = hekimler.Select(h => h.Id).ToList();
        var dolu = await db.Randevular
            .Where(r => hekimIdleri.Contains(r.VeterinerId) && AktifDurumlar.Contains(r.Durum)
                        && r.Baslangic < gunSonu && r.Bitis > gunBasi)
            .Select(r => new { r.VeterinerId, r.Baslangic, r.Bitis })
            .ToListAsync();

        var simdi = DateTime.Now;
        var sonuc = new List<UygunHekim>();
        foreach (var v in hekimler)
        {
            var saatler = new List<TimeOnly>();
            foreach (var m in v.Musaitlikler.OrderBy(m => m.Baslangic))
            {
                // Müsaitlik ile klinik çalışma saatlerinin kesişimi
                var bas = m.Baslangic > v.Klinik!.AcilisSaati ? m.Baslangic : v.Klinik.AcilisSaati;
                var bit = m.Bitis < v.Klinik.KapanisSaati ? m.Bitis : v.Klinik.KapanisSaati;
                for (var t = bas; t.AddMinutes(hizmet.SureDakika) <= bit && t.AddMinutes(hizmet.SureDakika) > t; t = t.AddMinutes(SlotAdimi))
                {
                    var b = tarih.ToDateTime(t);
                    var s = b.AddMinutes(hizmet.SureDakika);
                    if (b <= simdi) continue;
                    if (dolu.Any(d => d.VeterinerId == v.Id && b < d.Bitis && d.Baslangic < s)) continue;
                    saatler.Add(t);
                }
            }
            if (saatler.Count > 0) sonuc.Add(new UygunHekim(v.Id, v.AdSoyad, saatler));
        }
        return sonuc;
    }

    /// <summary>Randevu talebini tüm kurallara göre kontrol eder; uygunsa "Bekliyor" durumunda kaydeder.</summary>
    public async Task<IslemSonucu> OlusturAsync(ClaimsPrincipal user, int hayvanId, int hizmetId, int veterinerId, DateTime baslangic, string? not)
    {
        var hayvan = await (await erisim.HayvanlarAsync(user)).FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan is null || !ErisimServisi.HayvaniDuzenleyebilir(user, hayvan))
            return IslemSonucu.Hata("Evcil hayvan bulunamadı.");

        var kontrol = await KontrolEtAsync(hayvanId, hizmetId, veterinerId, baslangic, haricRandevuId: null);
        if (!kontrol.Basarili) return kontrol;

        var hizmet = (await db.Hizmetler.FindAsync(hizmetId))!;
        var randevu = new Randevu
        {
            EvcilHayvanId = hayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Baslangic = baslangic,
            Bitis = baslangic.AddMinutes(hizmet.SureDakika),
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            SahipNotu = not,
            Durum = RandevuDurumu.Bekliyor,
            OlusturmaTarihi = DateTime.Now
        };
        db.Randevular.Add(randevu);
        await db.SaveChangesAsync();
        return new IslemSonucu(true, "Randevu talebiniz alındı. Hekim veya yönetici onayladığında kesinleşecek.", randevu);
    }

    /// <summary>Admin'in randevu saatini/hekimini değiştirmesi (aynı kurallar uygulanır).</summary>
    public async Task<IslemSonucu> GuncelleAsync(int randevuId, int veterinerId, DateTime baslangic)
    {
        var r = await db.Randevular.FindAsync(randevuId);
        if (r is null) return IslemSonucu.Hata("Randevu bulunamadı.");
        var kontrol = await KontrolEtAsync(r.EvcilHayvanId, r.HizmetId, veterinerId, baslangic, randevuId);
        if (!kontrol.Basarili) return kontrol;
        r.VeterinerId = veterinerId;
        r.Baslangic = baslangic;
        r.Bitis = baslangic.AddMinutes(r.SureDakika);
        await db.SaveChangesAsync();
        return new IslemSonucu(true, "Randevu güncellendi.", r);
    }

    public async Task<IslemSonucu> KontrolEtAsync(int hayvanId, int hizmetId, int veterinerId, DateTime baslangic, int? haricRandevuId)
    {
        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null) return IslemSonucu.Hata("Hizmet bulunamadı.");

        var hekim = await db.Veterinerler.Include(v => v.Hizmetler).Include(v => v.Musaitlikler).Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (hekim is null) return IslemSonucu.Hata("Hekim bulunamadı.");
        if (hekim.Hizmetler.All(h => h.Id != hizmetId))
            return IslemSonucu.Hata($"{hekim.AdSoyad} \"{hizmet.Ad}\" hizmetini vermiyor.");

        if (baslangic <= DateTime.Now) return IslemSonucu.Hata("Geçmiş bir saate randevu alınamaz.");
        if (baslangic.Minute % 5 != 0) return IslemSonucu.Hata("Randevu saati 5 dakikanın katı olmalıdır.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != baslangic.Date) return IslemSonucu.Hata("Randevu gün içinde bitmelidir.");

        var bas = TimeOnly.FromDateTime(baslangic);
        var bit = TimeOnly.FromDateTime(bitis);
        if (bas < hekim.Klinik!.AcilisSaati || bit > hekim.Klinik.KapanisSaati)
            return IslemSonucu.Hata($"Klinik {hekim.Klinik.AcilisSaati:HH\\:mm}–{hekim.Klinik.KapanisSaati:HH\\:mm} saatleri arasında hizmet veriyor.");

        var gun = baslangic.DayOfWeek;
        if (!hekim.Musaitlikler.Any(m => m.Gun == gun && m.Baslangic <= bas && bit <= m.Bitis))
        {
            var araliklar = hekim.Musaitlikler.Where(m => m.Gun == gun).OrderBy(m => m.Baslangic)
                .Select(m => $"{m.Baslangic:HH\\:mm}–{m.Bitis:HH\\:mm}").ToList();
            return IslemSonucu.Hata(araliklar.Count == 0
                ? $"{hekim.AdSoyad} {gun.Ad()} günleri çalışmıyor."
                : $"{hekim.AdSoyad} {gun.Ad()} günü yalnızca {string.Join(", ", araliklar)} saatlerinde müsait ({hizmet.SureDakika} dk'lık hizmet bu aralığa sığmalı).");
        }

        // Hizmet süresi dahil çakışma: [bas, bit) aralıkları kesişiyor mu?
        var hekimCakisma = await db.Randevular
            .Where(r => r.Id != haricRandevuId && r.VeterinerId == veterinerId && AktifDurumlar.Contains(r.Durum)
                        && r.Baslangic < bitis && baslangic < r.Bitis)
            .OrderBy(r => r.Baslangic).FirstOrDefaultAsync();
        if (hekimCakisma is not null)
            return IslemSonucu.Hata($"{hekim.AdSoyad} {hekimCakisma.Baslangic:HH\\:mm}–{hekimCakisma.Bitis:HH\\:mm} arasında başka bir randevuda. Lütfen başka bir saat seçin.");

        var hayvanCakisma = await db.Randevular
            .Where(r => r.Id != haricRandevuId && r.EvcilHayvanId == hayvanId && AktifDurumlar.Contains(r.Durum)
                        && r.Baslangic < bitis && baslangic < r.Bitis)
            .FirstOrDefaultAsync();
        if (hayvanCakisma is not null)
            return IslemSonucu.Hata($"Bu hayvanın {hayvanCakisma.Baslangic:HH\\:mm}–{hayvanCakisma.Bitis:HH\\:mm} arasında başka bir randevusu var.");

        return new IslemSonucu(true, "Uygun");
    }

    /// <summary>Admin her randevuyu, veteriner yalnızca kendi randevusunu onaylayabilir/reddedebilir.</summary>
    public async Task<IslemSonucu> DurumDegistirAsync(ClaimsPrincipal user, int randevuId, bool onay, string? redNedeni)
    {
        var r = await (await erisim.RandevularAsync(user)).FirstOrDefaultAsync(x => x.Id == randevuId);
        if (r is null || !(user.IsInRole(Roller.Admin) || user.IsInRole(Roller.Veteriner)))
            return IslemSonucu.Hata("Randevu bulunamadı.");
        if (r.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu.Hata("Yalnızca bekleyen randevular onaylanabilir veya reddedilebilir.");

        if (onay)
        {
            // Onay anında yeniden çakışma kontrolü (bu arada başka bir randevu onaylanmış olabilir)
            var cakisma = await db.Randevular.AnyAsync(x => x.Id != r.Id && x.VeterinerId == r.VeterinerId
                && x.Durum == RandevuDurumu.Onaylandi && x.Baslangic < r.Bitis && r.Baslangic < x.Bitis);
            if (cakisma) return IslemSonucu.Hata("Bu saatte onaylanmış başka bir randevu var.");
            r.Durum = RandevuDurumu.Onaylandi;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(redNedeni)) return IslemSonucu.Hata("Red nedeni yazın.");
            r.Durum = RandevuDurumu.Reddedildi;
            r.RedNedeni = redNedeni.Trim();
        }
        await db.SaveChangesAsync();
        return new IslemSonucu(true, onay ? "Randevu onaylandı." : "Randevu reddedildi.", r);
    }

    /// <summary>Sahibi (veya admin) ileri tarihli bekleyen/onaylı randevusunu iptal edebilir.</summary>
    public async Task<IslemSonucu> IptalAsync(ClaimsPrincipal user, int randevuId)
    {
        var r = await (await erisim.RandevularAsync(user)).FirstOrDefaultAsync(x => x.Id == randevuId);
        if (r is null || user.IsInRole(Roller.Veteriner)) return IslemSonucu.Hata("Randevu bulunamadı.");
        if (!AktifDurumlar.Contains(r.Durum)) return IslemSonucu.Hata("Bu randevu iptal edilemez.");
        if (r.Baslangic <= DateTime.Now) return IslemSonucu.Hata("Geçmiş randevular iptal edilemez.");
        r.Durum = RandevuDurumu.IptalEdildi;
        await db.SaveChangesAsync();
        return new IslemSonucu(true, "Randevu iptal edildi.", r);
    }

    /// <summary>
    /// Hekim muayene notunu girer/günceller. Not girilen randevu "Tamamlandı" olur.
    /// Yalnızca onaylanmış (veya zaten tamamlanmış) ve başlangıç saati gelmiş randevulara not girilebilir.
    /// </summary>
    public async Task<IslemSonucu> MuayeneNotuKaydetAsync(ClaimsPrincipal user, int randevuId, string tani, string? tedavi, string? notlar)
    {
        if (!(user.IsInRole(Roller.Veteriner) || user.IsInRole(Roller.Admin))) return IslemSonucu.Hata("Yetkiniz yok.");
        var r = await (await erisim.RandevularAsync(user)).Include(x => x.MuayeneNotu).FirstOrDefaultAsync(x => x.Id == randevuId);
        if (r is null) return IslemSonucu.Hata("Randevu bulunamadı.");
        if (r.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
            return IslemSonucu.Hata("Muayene notu yalnızca onaylanmış randevular için girilebilir.");
        if (r.Baslangic > DateTime.Now)
            return IslemSonucu.Hata("Randevu saati gelmeden muayene notu girilemez.");

        r.MuayeneNotu ??= new MuayeneNotu { RandevuId = r.Id };
        r.MuayeneNotu.Tani = tani.Trim();
        r.MuayeneNotu.Tedavi = tedavi?.Trim();
        r.MuayeneNotu.Notlar = notlar?.Trim();
        r.MuayeneNotu.Tarih = DateTime.Now;
        r.Durum = RandevuDurumu.Tamamlandi;
        await db.SaveChangesAsync();
        return new IslemSonucu(true, "Muayene notu kaydedildi, randevu tamamlandı.", r);
    }
}
