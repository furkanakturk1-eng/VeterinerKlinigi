namespace Petsis.Models.Dto;

// API entity yerine bu DTO'ları döndürür: döngüsel ilişki, gereksiz alan veya hassas veri (ör. kullanıcı bilgisi) dışarı çıkmaz.

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret, string Klinik);

public record VeterinerDto(int Id, string AdSoyad, string Klinik, IEnumerable<string> Uzmanliklar, IEnumerable<string> Hizmetler);

public record MusaitlikDto(string Gun, string Baslangic, string Bitis);

public record VeterinerDetayDto(int Id, string AdSoyad, string? Biyografi, string Klinik,
    IEnumerable<string> Uzmanliklar, IEnumerable<HizmetDto> Hizmetler, IEnumerable<MusaitlikDto> Musaitlikler);

public record UygunHekimDto(int VeterinerId, string AdSoyad, int BosSaatSayisi, IEnumerable<string> Saatler);

public record AsiDto(int Id, string AsiAdi, DateOnly YapilmaTarihi, DateOnly? SonrakiDozTarihi, string Durum);

public record AsiTakvimiDto(int HayvanId, string HayvanAdi, string Tur, IEnumerable<AsiDto> Gecmis, IEnumerable<AsiDto> Yaklasan, IEnumerable<AsiDto> Geciken);

public record RandevuDto(int Id, string Hayvan, string Hizmet, string Veteriner, DateTime Baslangic, DateTime Bitis,
    int SureDakika, decimal Ucret, string Durum, string? RedNedeni);

public record RandevuOlusturDto(int EvcilHayvanId, int HizmetId, int VeterinerId, DateTime Baslangic, string? Not);

public record HizmetRaporDto(int HizmetId, string Hizmet, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);

public record HataDto(string Hata);
