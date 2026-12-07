using System.ComponentModel.DataAnnotations;

namespace Petsis.Models.Entities;

/// <summary>Hekim uzmanlık alanı (küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.).</summary>
public class Uzmanlik
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    [Display(Name = "Uzmanlık")]
    public string Ad { get; set; } = string.Empty;

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
