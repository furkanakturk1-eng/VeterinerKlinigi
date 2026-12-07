using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Petsis.Models.Entities;

/// <summary>Sisteme giriş yapan kullanıcı (Admin, Veteriner veya Üye).</summary>
public class Kullanici : IdentityUser
{
    [Required, StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}
