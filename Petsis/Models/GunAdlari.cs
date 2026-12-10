namespace Petsis.Models;

public static class GunAdlari
{
    private static readonly string[] Adlar = ["Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi"];

    public static string Ad(this DayOfWeek gun) => Adlar[(int)gun];

    /// <summary>Pazartesi ile başlayan hafta sırası.</summary>
    public static IEnumerable<DayOfWeek> Hafta =>
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];

    public static int Sira(this DayOfWeek gun) => gun == DayOfWeek.Sunday ? 7 : (int)gun;
}
