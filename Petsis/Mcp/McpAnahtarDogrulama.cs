using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Petsis.Models.Entities;

namespace Petsis.Mcp;

/// <summary>
/// MCP ucu için kimlik doğrulama: "Authorization: Bearer psk_..." başlığındaki kişisel anahtarı
/// SHA-256 özetiyle eşleştirip ilgili kullanıcıyı (rolleriyle birlikte) oturum açmış sayar.
/// </summary>
public class McpAnahtarDogrulama(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
    UserManager<Kullanici> userManager, SignInManager<Kullanici> signInManager)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Sema = "McpAnahtar";
    public const string Onek = "psk_";

    public static string Ozet(string anahtar) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));

    public static string YeniAnahtar() => Onek + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? baslik = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(baslik) || !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var anahtar = baslik["Bearer ".Length..].Trim();
        if (!anahtar.StartsWith(Onek)) return AuthenticateResult.Fail("Geçersiz anahtar biçimi.");

        var ozet = Ozet(anahtar);
        var kullanici = await userManager.Users.FirstOrDefaultAsync(u => u.McpAnahtarOzeti == ozet);
        if (kullanici is null) return AuthenticateResult.Fail("Anahtar tanınmadı.");

        // Identity'nin oluşturduğu principal: NameIdentifier + roller (Admin/Veteriner/Uye)
        var principal = await signInManager.CreateUserPrincipalAsync(kullanici);
        var kimlik = new ClaimsIdentity(principal.Claims, Sema);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(kimlik), Sema));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer realm=\"Petsis MCP\"";
        return Task.CompletedTask;
    }
}
