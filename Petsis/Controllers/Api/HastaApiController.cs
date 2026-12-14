using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petsis.Data;
using Petsis.Models;
using Petsis.Models.Dto;
using Petsis.Models.Entities;
using Petsis.Services;

namespace Petsis.Controllers.Api;

/// <summary>Giriş gerektiren uçlar. Her kullanıcı yalnızca erişebildiği kayıtları görür (ErisimServisi).</summary>
[ApiController]
[Route("api")]
[Authorize]
[Produces("application/json")]
public class HastaApiController(PetsisDbContext db, ErisimServisi erisim, RandevuServisi servis) : ControllerBase
{
    /// <summary>Bir evcil hayvanın aşı geçmişi, yaklaşan ve geciken aşıları.</summary>
    [HttpGet("hayvanlar/{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
    {
        var hayvan = await (await erisim.HayvanlarAsync(User)).Include(h => h.AsiKayitlari)
            .AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return NotFound(new HataDto("Evcil hayvan bulunamadı."));
        return Ok(AsiTakvimiOlustur(hayvan));
    }

    public static AsiTakvimiDto AsiTakvimiOlustur(EvcilHayvan h)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        AsiDto Donustur(AsiKaydi a) => new(a.Id, a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi,
            a.SonrakiDozTarihi is null ? "Tek doz" : a.SonrakiDozTarihi < bugun ? "Gecikti" : "Planlandı");
        return new AsiTakvimiDto(h.Id, h.Ad, h.Tur,
            Gecmis: h.AsiKayitlari.OrderByDescending(a => a.YapilmaTarihi).Select(Donustur),
            Yaklasan: h.AsiKayitlari.Where(a => a.SonrakiDozTarihi >= bugun).OrderBy(a => a.SonrakiDozTarihi).Select(Donustur),
            Geciken: h.AsiKayitlari.Where(a => a.SonrakiDozTarihi < bugun).OrderBy(a => a.SonrakiDozTarihi).Select(Donustur));
    }

    /// <summary>Kullanıcının erişebildiği randevular; duruma ve tarih aralığına göre filtrelenebilir.</summary>
    [HttpGet("randevular")]
    public async Task<ActionResult<IEnumerable<RandevuDto>>> Randevular(RandevuDurumu? durum, DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = await erisim.RandevularAsync(User);
        if (durum is not null) sorgu = sorgu.Where(r => r.Durum == durum);
        if (baslangic is not null) { var b = baslangic.Value.ToDateTime(TimeOnly.MinValue); sorgu = sorgu.Where(r => r.Baslangic >= b); }
        if (bitis is not null) { var s = bitis.Value.ToDateTime(TimeOnly.MinValue).AddDays(1); sorgu = sorgu.Where(r => r.Baslangic < s); }

        var liste = await sorgu.OrderBy(r => r.Baslangic).Take(500).Select(RandevuProjeksiyonu).ToListAsync();
        return Ok(liste.Select(DtoyaCevir));
    }

    [HttpGet("randevular/{id:int}")]
    public async Task<ActionResult<RandevuDto>> Randevu(int id)
    {
        var r = await (await erisim.RandevularAsync(User)).Where(x => x.Id == id).Select(RandevuProjeksiyonu).FirstOrDefaultAsync();
        return r is null ? NotFound(new HataDto("Randevu bulunamadı.")) : Ok(DtoyaCevir(r));
    }

    /// <summary>Yeni randevu talebi ("Bekliyor"). Çakışma veya kural ihlalinde 400 ve nedeni döner.</summary>
    [HttpPost("randevular")]
    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<ActionResult<RandevuDto>> RandevuOlustur(RandevuOlusturDto dto)
    {
        var sonuc = await servis.OlusturAsync(User, dto.EvcilHayvanId, dto.HizmetId, dto.VeterinerId, dto.Baslangic, dto.Not);
        if (!sonuc.Basarili) return BadRequest(new HataDto(sonuc.Mesaj));
        var r = await db.Randevular.Where(x => x.Id == sonuc.Randevu!.Id).Select(RandevuProjeksiyonu).FirstAsync();
        return CreatedAtAction(nameof(Randevu), new { id = r.Id }, DtoyaCevir(r));
    }

    /// <summary>Admin veya ilgili hekim bekleyen randevuyu onaylar / reddeder.</summary>
    [HttpPatch("randevular/{id:int}/durum")]
    [Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<ActionResult<RandevuDto>> DurumGuncelle(int id, [FromQuery] bool onay, [FromQuery] string? redNedeni)
    {
        if (!await (await erisim.RandevularAsync(User)).AnyAsync(r => r.Id == id)) return NotFound(new HataDto("Randevu bulunamadı."));
        var sonuc = await servis.DurumDegistirAsync(User, id, onay, redNedeni);
        if (!sonuc.Basarili) return BadRequest(new HataDto(sonuc.Mesaj));
        var r = await db.Randevular.Where(x => x.Id == id).Select(RandevuProjeksiyonu).FirstAsync();
        return Ok(DtoyaCevir(r));
    }

    /// <summary>Hizmet türüne göre randevu sayısı ve ciro raporu (yalnızca admin).</summary>
    [HttpGet("raporlar/hizmetler")]
    [Authorize(Roles = Roller.Admin)]
    public async Task<ActionResult<IEnumerable<HizmetRaporDto>>> HizmetRaporu(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic > bitis) return BadRequest(new HataDto("Başlangıç tarihi bitişten sonra olamaz."));
        var b = baslangic?.ToDateTime(TimeOnly.MinValue);
        var s = bitis?.ToDateTime(TimeOnly.MinValue).AddDays(1);

        // LINQ: aralıktaki iptal/red dışı randevuları hizmete göre grupla
        var satirlar = await db.Randevular
            .Where(r => (b == null || r.Baslangic >= b) && (s == null || r.Baslangic < s))
            .Where(r => r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi)
            .Select(r => new { r.HizmetId, Hizmet = r.Hizmet!.Ad, r.Durum, r.Ucret })
            .ToListAsync();

        var rapor = satirlar
            .GroupBy(r => new { r.HizmetId, r.Hizmet })
            .Select(g => new HizmetRaporDto(g.Key.HizmetId, g.Key.Hizmet, g.Count(),
                g.Count(x => x.Durum == RandevuDurumu.Tamamlandi),
                g.Where(x => x.Durum == RandevuDurumu.Tamamlandi).Sum(x => x.Ucret)))
            .OrderByDescending(x => x.Ciro)
            .ToList();
        return Ok(rapor);
    }

    private static readonly System.Linq.Expressions.Expression<Func<Randevu, RandevuSatir>> RandevuProjeksiyonu = r =>
        new RandevuSatir(r.Id, r.EvcilHayvan!.Ad, r.Hizmet!.Ad, r.Veteriner!.AdSoyad, r.Baslangic, r.Bitis, r.SureDakika, r.Ucret, r.Durum, r.RedNedeni);

    private static RandevuDto DtoyaCevir(RandevuSatir r) =>
        new(r.Id, r.Hayvan, r.Hizmet, r.Veteriner, r.Baslangic, r.Bitis, r.SureDakika, r.Ucret, r.Durum.GorunenAd(), r.RedNedeni);

    public record RandevuSatir(int Id, string Hayvan, string Hizmet, string Veteriner, DateTime Baslangic, DateTime Bitis,
        int SureDakika, decimal Ucret, RandevuDurumu Durum, string? RedNedeni);
}
