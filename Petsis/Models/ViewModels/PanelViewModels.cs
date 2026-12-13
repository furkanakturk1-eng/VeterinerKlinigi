using Petsis.Models.Entities;

namespace Petsis.Models.ViewModels;

public class AdminPanelViewModel
{
    public string Aralik { get; set; } = "30g";
    public int BekleyenSayisi { get; set; }
    public int RandevuSayisi { get; set; }
    public decimal Ciro { get; set; }
    public int HayvanSayisi { get; set; }
    public int UyeSayisi { get; set; }
    public double IptalOrani { get; set; }
    public List<string> GrafikEtiketler { get; set; } = [];
    public List<int> GrafikDegerler { get; set; } = [];
    public List<(string Hizmet, int Adet, decimal Ciro)> HizmetDagilimi { get; set; } = [];
    public List<Randevu> SonRandevular { get; set; } = [];
    public List<(string Hekim, int Adet)> BugunHekimler { get; set; } = [];
}

public class VeterinerPanelViewModel
{
    public string AdSoyad { get; set; } = string.Empty;
    public List<Randevu> Bugun { get; set; } = [];
    public List<Randevu> Bekleyenler { get; set; } = [];
    public int NotBekleyen { get; set; }
    public int BuAyTamamlanan { get; set; }
}

public class UyePanelViewModel
{
    public List<EvcilHayvan> Hayvanlar { get; set; } = [];
    public List<Randevu> YaklasanRandevular { get; set; } = [];
    public List<AsiKaydi> YaklasanAsilar { get; set; } = [];
}
