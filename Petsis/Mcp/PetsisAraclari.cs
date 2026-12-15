using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using Petsis.Controllers.Api;
using Petsis.Data;
using Petsis.Models;
using Petsis.Models.Dto;
using Petsis.Models.Entities;
using Petsis.Services;

namespace Petsis.Mcp;

/// <summary>
/// Yapay zekâ asistanının çağırabileceği MCP araçları.
/// İş kuralları MVC ve REST API ile aynı servislerde (RandevuServisi, ErisimServisi); burada yalnızca çağrılır.
/// Her araç giriş yapan kullanıcının verisiyle sınırlıdır.
/// </summary>
[McpServerToolType]
public class PetsisAraclari(PetsisDbContext db, ErisimServisi erisim, RandevuServisi servis, IHttpContextAccessor http)
{
    private ClaimsPrincipal Kullanici => http.HttpContext?.User ?? new ClaimsPrincipal();

    [McpServerTool(Name = "hizmetler", ReadOnly = true)]
    [Description("Klinikte verilen hizmetleri id, süre (dk) ve ücret (TL) bilgisiyle listeler. Diğer araçlarda hizmetId gerektiğinde önce bunu çağır.")]
    public async Task<List<HizmetDto>> Hizmetler() =>
        await db.Hizmetler.OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret, h.Klinik!.Ad)).ToListAsync();

    [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
    [Description("Kullanıcının erişebildiği evcil hayvanları (id, ad, tür, ırk, yaş, kilo) listeler.")]
    public async Task<object> Hayvanlarim()
    {
        var liste = await (await erisim.HayvanlarAsync(Kullanici)).OrderBy(h => h.Ad).ToListAsync();
        return liste.Select(h => new { h.Id, h.Ad, h.Tur, h.Irk, Yas = h.YasMetni, KiloKg = h.Kilo }).ToList();
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Belirtilen gün için seçilen hizmeti verebilen hekimleri ve boş başlangıç saatlerini listeler.")]
    public async Task<object> UygunSaatler(
        [Description("Hizmet id'si (hizmetler aracından)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-15)")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return new HataDto("Tarih yyyy-MM-dd biçiminde olmalı.");
        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null) return new HataDto($"{hizmetId} numaralı hizmet yok. Önce 'hizmetler' aracını çağır.");

        var liste = await servis.UygunSaatlerAsync(hizmetId, gun);
        return new
        {
            Hizmet = hizmet.Ad, hizmet.SureDakika, Tarih = gun.ToString("yyyy-MM-dd"), Gun = gun.DayOfWeek.Ad(),
            Hekimler = liste.Select(h => new UygunHekimDto(h.VeterinerId, h.AdSoyad, h.Saatler.Count, h.Saatler.Select(s => s.ToString("HH:mm")))),
            Mesaj = liste.Count == 0 ? "Bu gün için uygun saat yok, başka bir gün dene." : null
        };
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Evcil hayvanın (adıyla) geçmiş, yaklaşan ve geciken aşılarını döner. Ör: 'Pamuk'un bir sonraki aşısı ne zaman?'")]
    public async Task<object> AsiTakvimi([Description("Evcil hayvanın adı, ör. Pamuk")] string hayvanAdi)
    {
        var eslesen = await (await erisim.HayvanlarAsync(Kullanici)).Include(h => h.AsiKayitlari)
            .Where(h => h.Ad.ToLower() == hayvanAdi.Trim().ToLower()).ToListAsync();
        if (eslesen.Count == 0) return new HataDto($"'{hayvanAdi}' adında, size ait bir evcil hayvan bulunamadı.");
        return eslesen.Select(HastaApiController.AsiTakvimiOlustur).ToList();
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Kullanıcının yaklaşan (bekleyen/onaylı) randevularını listeler.")]
    public async Task<object> Randevularim()
    {
        var simdi = DateTime.Now;
        return await (await erisim.RandevularAsync(Kullanici))
            .Where(r => r.Baslangic >= simdi && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            .OrderBy(r => r.Baslangic)
            .Select(r => new { r.Id, Hayvan = r.EvcilHayvan!.Ad, Hizmet = r.Hizmet!.Ad, Hekim = r.Veteriner!.AdSoyad, r.Baslangic, r.Ucret, Durum = r.Durum.ToString() })
            .ToListAsync();
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false, Idempotent = false)]
    [Description("Evcil hayvan için 'Bekliyor' durumunda randevu talebi oluşturur. Saat uygun değilse (çakışma, müsaitlik dışı vb.) nedenini açıklar. Önce uygun_saatler ile boş saat bulman önerilir.")]
    public async Task<object> RandevuOlustur(
        [Description("Evcil hayvanın adı")] string hayvanAdi,
        [Description("Hizmet id'si")] int hizmetId,
        [Description("Hekim (veteriner) id'si")] int veterinerId,
        [Description("Başlangıç zamanı, yyyy-MM-dd HH:mm biçiminde (ör. 2026-12-15 10:30)")] string baslangic,
        [Description("Hekime iletilecek not (isteğe bağlı)")] string? not = null)
    {
        if (!DateTime.TryParseExact(baslangic, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
            return new HataDto("Başlangıç 'yyyy-MM-dd HH:mm' biçiminde olmalı.");

        var hayvanlar = await (await erisim.HayvanlarAsync(Kullanici))
            .Where(h => h.Ad.ToLower() == hayvanAdi.Trim().ToLower()).ToListAsync();
        if (hayvanlar.Count == 0) return new HataDto($"'{hayvanAdi}' adında, size ait bir evcil hayvan bulunamadı.");
        if (hayvanlar.Count > 1) return new HataDto($"'{hayvanAdi}' adında birden fazla hayvan var; ids: {string.Join(", ", hayvanlar.Select(h => h.Id))}.");

        var sonuc = await servis.OlusturAsync(Kullanici, hayvanlar[0].Id, hizmetId, veterinerId, zaman, not);
        if (!sonuc.Basarili) return new { Basarili = false, Neden = sonuc.Mesaj };
        var r = sonuc.Randevu!;
        return new { Basarili = true, sonuc.Mesaj, RandevuId = r.Id, r.Baslangic, r.Bitis, r.Ucret, Durum = "Bekliyor" };
    }
}
