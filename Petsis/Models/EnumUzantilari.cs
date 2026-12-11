using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Petsis.Models;

public static class EnumUzantilari
{
    /// <summary>Enum değerinin [Display(Name=...)] adını döndürür (ör. Onaylandi → "Onaylandı").</summary>
    public static string GorunenAd(this Enum deger) =>
        deger.GetType().GetMember(deger.ToString()).FirstOrDefault()?
            .GetCustomAttribute<DisplayAttribute>()?.GetName() ?? deger.ToString();
}
