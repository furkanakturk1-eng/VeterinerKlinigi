using System.ComponentModel.DataAnnotations;

namespace Petsis.Models.Entities;

public class AsiKaydi : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Display(Name = "Yapıldığı Tarih")]
    [DataType(DataType.Date)]
    public DateOnly YapilmaTarihi { get; set; }

    [Display(Name = "Sonraki Doz Tarihi")]
    [DataType(DataType.Date)]
    public DateOnly? SonrakiDozTarihi { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (YapilmaTarihi > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Yapıldığı tarih gelecekte olamaz.", [nameof(YapilmaTarihi)]);
        if (SonrakiDozTarihi is not null && SonrakiDozTarihi <= YapilmaTarihi)
            yield return new ValidationResult("Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.", [nameof(SonrakiDozTarihi)]);
    }
}
