using System.ComponentModel.DataAnnotations;

namespace Petsis.Models.ViewModels;

public class RandevuFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçin.")]
    [Display(Name = "Evcil hayvan")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hekim seçin.")]
    [Display(Name = "Hekim")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Saat seçin.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    [StringLength(500)]
    [Display(Name = "Not (isteğe bağlı)")]
    public string? SahipNotu { get; set; }
}
