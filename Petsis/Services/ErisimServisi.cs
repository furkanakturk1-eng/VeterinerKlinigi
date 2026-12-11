using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Petsis.Data;
using Petsis.Models;
using Petsis.Models.Entities;

namespace Petsis.Services;

/// <summary>
/// Kullanıcının hangi kayıtları görebileceğini tek yerde belirler.
/// Üye yalnızca kendi hayvanlarını/randevularını, veteriner yalnızca kendisine randevu alınmış
/// hayvanları ve kendi randevularını, admin her şeyi görür.
/// MVC, REST API ve MCP katmanları bu sınıfı kullanır; böylece id değiştirerek başkasının verisine erişilemez.
/// </summary>
public class ErisimServisi(PetsisDbContext db)
{
    public static string? KullaniciId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier);

    public async Task<int?> VeterinerIdAsync(ClaimsPrincipal user)
    {
        var id = KullaniciId(user);
        if (id is null || !user.IsInRole(Roller.Veteriner)) return null;
        return await db.Veterinerler.Where(v => v.KullaniciId == id).Select(v => (int?)v.Id).FirstOrDefaultAsync();
    }

    public async Task<IQueryable<EvcilHayvan>> HayvanlarAsync(ClaimsPrincipal user)
    {
        if (user.IsInRole(Roller.Admin)) return db.EvcilHayvanlar;
        if (user.IsInRole(Roller.Veteriner))
        {
            var vetId = await VeterinerIdAsync(user);
            return db.EvcilHayvanlar.Where(h => h.Randevular.Any(r => r.VeterinerId == vetId));
        }
        var uid = KullaniciId(user);
        return db.EvcilHayvanlar.Where(h => h.SahipId == uid);
    }

    public async Task<IQueryable<Randevu>> RandevularAsync(ClaimsPrincipal user)
    {
        if (user.IsInRole(Roller.Admin)) return db.Randevular;
        if (user.IsInRole(Roller.Veteriner))
        {
            var vetId = await VeterinerIdAsync(user);
            return db.Randevular.Where(r => r.VeterinerId == vetId);
        }
        var uid = KullaniciId(user);
        return db.Randevular.Where(r => r.EvcilHayvan!.SahipId == uid);
    }

    /// <summary>Hayvan kaydını değiştirme yetkisi: sahibi veya admin.</summary>
    public static bool HayvaniDuzenleyebilir(ClaimsPrincipal user, EvcilHayvan h) =>
        user.IsInRole(Roller.Admin) || h.SahipId == KullaniciId(user);
}
