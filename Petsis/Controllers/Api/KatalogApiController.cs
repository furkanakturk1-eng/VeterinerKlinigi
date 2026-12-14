using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petsis.Data;
using Petsis.Models;
using Petsis.Models.Dto;
using Petsis.Services;

namespace Petsis.Controllers.Api;

/// <summary>Herkese açık katalog uçları: hizmetler, hekimler ve uygun hekim/saat sorgusu.</summary>
[ApiController]
[Route("api")]
[Produces("application/json")]
public class KatalogApiController(PetsisDbContext db, RandevuServisi servis) : ControllerBase
{
    /// <summary>Tüm hizmetler (süre ve ücretleriyle).</summary>
    [HttpGet("hizmetler")]
    public async Task<ActionResult<IEnumerable<HizmetDto>>> Hizmetler() =>
        Ok(await db.Hizmetler.OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret, h.Klinik!.Ad))
            .ToListAsync());

    /// <summary>Tüm veteriner hekimleri listeler; uzmanlık adına veya hizmete göre LINQ ile filtrelenebilir.</summary>
    [HttpGet("veterinerler")]
    public async Task<ActionResult<IEnumerable<VeterinerDto>>> Veterinerler(string? uzmanlik, int? hizmetId)
    {
        var sorgu = db.Veterinerler.AsQueryable();
        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Ad.Contains(uzmanlik)));
        if (hizmetId is not null)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));

        var liste = await sorgu.OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(v.Id, v.AdSoyad, v.Klinik!.Ad,
                v.Uzmanliklar.Select(u => u.Ad).ToList(),
                v.Hizmetler.Select(h => h.Ad).ToList()))
            .ToListAsync();
        return Ok(liste);
    }

    /// <summary>Tek hekimin detayı ve haftalık müsaitlik saatleri.</summary>
    [HttpGet("veterinerler/{id:int}")]
    public async Task<ActionResult<VeterinerDetayDto>> Veteriner(int id)
    {
        var v = await db.Veterinerler.Include(x => x.Klinik).Include(x => x.Uzmanliklar)
            .Include(x => x.Hizmetler).ThenInclude(h => h.Klinik).Include(x => x.Musaitlikler)
            .AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (v is null) return NotFound(new HataDto($"{id} numaralı hekim bulunamadı."));

        return Ok(new VeterinerDetayDto(v.Id, v.AdSoyad, v.Biyografi, v.Klinik!.Ad,
            v.Uzmanliklar.Select(u => u.Ad),
            v.Hizmetler.Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret, h.Klinik!.Ad)),
            v.Musaitlikler.OrderBy(m => m.Gun.Sira()).ThenBy(m => m.Baslangic)
                .Select(m => new MusaitlikDto(m.Gun.Ad(), m.Baslangic.ToString("HH:mm"), m.Bitis.ToString("HH:mm")))));
    }

    /// <summary>Belirli bir tarihte, seçilen hizmet için uygun hekimleri ve boş saatlerini getirir.</summary>
    [HttpGet("uygun-hekimler")]
    public async Task<ActionResult<IEnumerable<UygunHekimDto>>> UygunHekimler(int hizmetId, DateOnly? tarih)
    {
        if (tarih is null) return BadRequest(new HataDto("tarih parametresi zorunludur (yyyy-MM-dd)."));
        if (tarih < DateOnly.FromDateTime(DateTime.Today)) return BadRequest(new HataDto("Geçmiş bir tarih sorgulanamaz."));
        if (!await db.Hizmetler.AnyAsync(h => h.Id == hizmetId)) return NotFound(new HataDto($"{hizmetId} numaralı hizmet bulunamadı."));

        var liste = await servis.UygunSaatlerAsync(hizmetId, tarih.Value);
        return Ok(liste.Select(h => new UygunHekimDto(h.VeterinerId, h.AdSoyad, h.Saatler.Count, h.Saatler.Select(s => s.ToString("HH:mm")))));
    }
}
