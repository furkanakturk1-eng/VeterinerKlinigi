using System.ComponentModel.DataAnnotations;

namespace Petsis.Models.Entities;

/// <summary>Tamamlanan randevu için hekimin girdiği muayene notu (randevu ile 1-1).</summary>
public class MuayeneNotu
{
    public int Id { get; set; }

    public int RandevuId { get; set; }
    public Randevu? Randevu { get; set; }

    [Required(ErrorMessage = "Tanı zorunludur.")]
    [StringLength(300)]
    [Display(Name = "Tanı / Bulgular")]
    public string Tani { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Uygulanan Tedavi")]
    public string? Tedavi { get; set; }

    [StringLength(1000)]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    public DateTime Tarih { get; set; } = DateTime.Now;
}
