using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Petsis.Models.Entities;

/// <summary>Sisteme giriş yapan kullanıcı (Admin, Veteriner veya Üye).</summary>
public class Kullanici : IdentityUser
{
    [Required, StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    /// <summary>MCP istemcisinin (Claude Desktop, VS Code vb.) kullandığı kişisel erişim anahtarının SHA-256 özeti.
    /// Anahtarın kendisi veritabanında tutulmaz, yalnızca oluşturulduğu an kullanıcıya gösterilir.</summary>
    [StringLength(64)]
    public string? McpAnahtarOzeti { get; set; }

    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}
