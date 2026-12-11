using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Petsis.Models.Entities;

public class EvcilHayvan : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(40)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(60)]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [Display(Name = "Doğum Tarihi")]
    [DataType(DataType.Date)]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 500, ErrorMessage = "Kilo 0,01 ile 500 kg arasında olmalıdır.")]
    [Column(TypeName = "decimal(6,2)")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    [StringLength(200)]
    public string? FotografYolu { get; set; }

    // Sahip formdan değil, controller'da giriş yapan kullanıcıdan atanır; bu yüzden model doğrulamasına girmez.
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public string SahipId { get; set; } = string.Empty;
    public Kullanici? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

    [NotMapped]
    public int YasAy => (DateTime.Today.Year - DogumTarihi.Year) * 12 + DateTime.Today.Month - DogumTarihi.Month;

    [NotMapped]
    public string YasMetni => YasAy < 12 ? $"{Math.Max(YasAy, 0)} aylık" : $"{YasAy / 12} yaşında";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Doğum tarihi gelecekte olamaz.", [nameof(DogumTarihi)]);
        if (DogumTarihi < DateOnly.FromDateTime(DateTime.Today).AddYears(-60))
            yield return new ValidationResult("Doğum tarihi çok eski görünüyor.", [nameof(DogumTarihi)]);
    }
}
