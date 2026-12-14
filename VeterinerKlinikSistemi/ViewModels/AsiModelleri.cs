using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.ViewModels;

public readonly record struct DozDurumu(string Kod, string Etiket, int? GunFarki)
{
    public static DozDurumu Hesapla(DateTime? sonrakiDoz, DateTime referans)
    {
        if (sonrakiDoz is null)
            return new("tamamlandi", "Tek Dozluk", null);

        int fark = (sonrakiDoz.Value.Date - referans.Date).Days;
        return fark switch
        {
            < 0 => new("gecikmis", $"{Math.Abs(fark)} gün gecikti", fark),
            0 => new("yaklasan", "Bugün tekrar günü", 0),
            <= 14 => new("yaklasan", $"{fark} gün kaldı", fark),
            _ => new("planli", $"{fark} gün sonra", fark)
        };
    }
}

public sealed record DostSekmesi(int Id, string Ad, string Tur, string SahipAd, int AsiSayisi);

public sealed record AsiDefterSatiri(
    int Id,
    int HayvanId,
    string HayvanAd,
    string HayvanTur,
    string SahipAd,
    string? HekimAd,
    string AsiAdi,
    DateTime YapildigiTarih,
    DateTime? SonrakiDozTarihi,
    string? Aciklama,
    DozDurumu Durum);

public sealed record AsiDefteriViewModel(
    bool KlinikYetkiliMi,
    bool AdminMi,
    string AktifFiltre,
    int? SeciliHayvanId,
    IReadOnlyList<DostSekmesi> Dostlar,
    IReadOnlyList<AsiDefterSatiri> Satirlar)
{
    public int GecikenSayisi => Satirlar.Count(s => s.Durum.Kod == "gecikmis");
    public int YaklasanSayisi => Satirlar.Count(s => s.Durum.Kod == "yaklasan");
}

public sealed class AsiIslemeFormu : IValidatableObject
{
    [Display(Name = "Hasta / Evcil Hayvan")]
    public int HayvanId { get; set; }

    [Display(Name = "Sorumlu Veteriner Hekim")]
    public int? VeterinerId { get; set; }

    [Display(Name = "Aşı veya Parazit Uygulaması")]
    public string? AsiAdi { get; set; }

    [Display(Name = "Yapıldığı Tarih")]
    [DataType(DataType.Date)]
    public DateTime YapildigiTarih { get; set; } = DateTime.Today;

    [Display(Name = "Sonraki Doz Tarihi")]
    [DataType(DataType.Date)]
    public DateTime? SonrakiDozTarihi { get; set; } = DateTime.Today.AddYears(1);

    [Display(Name = "Klinik Notu / Seri No")]
    public string? Aciklama { get; set; }

    public bool KlinikYetkiliMi { get; set; }
    public bool AdminMi { get; set; }
    public IReadOnlyList<DostSekmesi> DostSecenekleri { get; set; } = [];
    public IReadOnlyList<(int Id, string Etiket)> HekimSecenekleri { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (HayvanId <= 0)
            yield return new("Lütfen bir evcil hayvan seçin.", [nameof(HayvanId)]);

        if (string.IsNullOrWhiteSpace(AsiAdi))
            yield return new("Aşı adını boş bırakamazsınız.", [nameof(AsiAdi)]);
        else if (AsiAdi.Trim().Length > 100)
            yield return new("Aşı adı 100 karakteri geçemez.", [nameof(AsiAdi)]);

        if (YapildigiTarih.Date > DateTime.Today)
            yield return new("Uygulama tarihi bugünden ileri olamaz.", [nameof(YapildigiTarih)]);

        if (SonrakiDozTarihi.HasValue && SonrakiDozTarihi.Value.Date <= YapildigiTarih.Date)
            yield return new("Sonraki doz tarihi uygulama gününden sonra olmalıdır.", [nameof(SonrakiDozTarihi)]);

        if (Aciklama?.Length > 250)
            yield return new("Not alanı en fazla 250 karakter olabilir.", [nameof(Aciklama)]);
    }
}