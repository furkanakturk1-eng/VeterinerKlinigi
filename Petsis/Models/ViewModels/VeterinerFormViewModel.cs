using System.ComponentModel.DataAnnotations;

namespace Petsis.Models.ViewModels;

/// <summary>Admin'in hekim ekleme/düzenleme formu. Hekim için giriş hesabı da bu formdan açılır.</summary>
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon girin.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [StringLength(500)]
    [Display(Name = "Hakkında")]
    public string? Biyografi { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçin.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Giriş e-postası zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "Giriş e-postası")]
    public string Eposta { get; set; } = string.Empty;

    /// <summary>Yeni hekimde zorunlu, düzenlemede boş bırakılırsa şifre değişmez.</summary>
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    [Display(Name = "Uzmanlık alanları")]
    public List<int> SeciliUzmanliklar { get; set; } = [];

    [Display(Name = "Verebildiği hizmetler")]
    public List<int> SeciliHizmetler { get; set; } = [];
}

public class MusaitlikEkleViewModel
{
    public int VeterinerId { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly? Baslangic { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly? Bitis { get; set; }
}
