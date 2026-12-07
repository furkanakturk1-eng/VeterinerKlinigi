using System.ComponentModel.DataAnnotations;

namespace Petsis.Models.Entities;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    public string? Telefon { get; set; }

    [StringLength(500)]
    [Display(Name = "Hakkında")]
    public string? Biyografi { get; set; }

    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    /// <summary>Hekimin giriş yaptığı kullanıcı hesabı.</summary>
    public string? KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    public ICollection<Uzmanlik> Uzmanliklar { get; set; } = new List<Uzmanlik>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
