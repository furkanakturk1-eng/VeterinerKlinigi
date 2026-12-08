namespace Petsis.Models;

/// <summary>Sistemdeki roller. Yetkilendirme attribute'larında sabit olarak kullanılır.</summary>
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
    public const string AdminVeyaVeteriner = Admin + "," + Veteriner;
}
