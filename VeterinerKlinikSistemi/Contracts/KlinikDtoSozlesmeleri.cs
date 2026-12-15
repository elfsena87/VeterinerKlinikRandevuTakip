using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Contracts;

public sealed record SayfaliYanit<T>(
    int ToplamKayit,
    int Sayfa,
    int Boyut,
    IReadOnlyList<T> Veriler)
{
    public int ToplamSayfa => Boyut <= 0
        ? 0
        : (int)Math.Ceiling(ToplamKayit / (double)Boyut);

    public bool SonrakiSayfaVarMi => Sayfa < ToplamSayfa;
}

public sealed class HastaSorguParametreleri
{
    public string? Tur { get; init; }
    public string? Arama { get; init; }
    public bool? GecikmisAsi { get; init; }
    public int Sayfa { get; init; } = 1;
    public int Boyut { get; init; } = 10;

    public (int GecerliSayfa, int GecerliBoyut) SayfalamaNormalizeEt() =>
        (Math.Max(1, Sayfa), Math.Clamp(Boyut, 1, 50));
}

public sealed record HastaKartDto(
    int Id,
    string Ad,
    string Tur,
    string Irk,
    double Kilo,
    string SahipAdSoyad,
    int ToplamAsiSayisi,
    string? SiradakiAsiAdi,
    DateTime? SiradakiAsiTarihi);

public sealed record AsiTakipDto(
    int Id,
    int HayvanId,
    string HayvanAd,
    string HayvanTur,
    string AsiAdi,
    DateTime YapildigiTarih,
    DateTime? SonrakiDozTarihi,
    int? KalanGun,
    string Durum,
    string HekimAdSoyad);

public sealed record RandevuOzetDto(
    int Id,
    DateTime Baslangic,
    DateTime Bitis,
    string Durum,
    string HastaAd,
    string HastaTur,
    string HizmetAdi,
    string HekimAdSoyad,
    string UzmanlikAlani);

public sealed record TurIstatistikDto(
    string Tur,
    int HastaSayisi,
    double OrtalamaKilo);

public sealed record HekimYogunlukDto(
    int VeterinerId,
    string AdSoyad,
    string UzmanlikAlani,
    int ToplamRandevu,
    int TamamlananRandevu);

public sealed record KlinikAnalitikDto(
    DateTime RaporZamani,
    int ToplamHasta,
    int GecikmisAsiSayisi,
    int YaklasanAsiSayisi,
    int BugunkuRandevuSayisi,
    IReadOnlyList<TurIstatistikDto> TurDagilimi,
    IReadOnlyList<HekimYogunlukDto> HekimYogunlugu);

public sealed record ApiAsiOlusturIstegi(
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hasta seçilmelidir.")]
    int HayvanId,

    int? VeterinerId,

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Aşı adı 2 ile 100 karakter arasında olmalıdır.")]
    string AsiAdi,

    DateTime YapildigiTarih,
    DateTime? SonrakiDozTarihi,

    [MaxLength(250, ErrorMessage = "Açıklama en fazla 250 karakter olabilir.")]
    string? Aciklama);