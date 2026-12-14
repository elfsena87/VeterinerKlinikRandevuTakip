using VeterinerKlinikSistemi.Entities;

namespace VeterinerKlinikSistemi.ViewModels
{
    public sealed record RandevuSatirItem
    {
        public int Id { get; init; }
        public string HayvanAd { get; init; } = string.Empty;
        public string HayvanTur { get; init; } = string.Empty;
        public string SahipAdSoyad { get; init; } = string.Empty;
        public string VeterinerAdSoyad { get; init; } = string.Empty;
        public string HizmetAdi { get; init; } = string.Empty;
        public DateTime RandevuTarihi { get; init; }
        public DateTime BitisTarihi { get; init; }
        public int SureDakika { get; init; }
        public decimal ToplamUcret { get; init; }
        public RandevuDurumu Durum { get; init; }
        public string? Sikayet { get; init; }
        public string? MuayeneNotu { get; init; }

        public bool GecmisMi => BitisTarihi < DateTime.Now;
        public string SaatAraligi => $"{RandevuTarihi:HH:mm} – {BitisTarihi:HH:mm}";
        public string TarihMetni => RandevuTarihi.ToString("dd MMM yyyy");

        public bool UyeIptalEdebilirMi =>
            Durum == RandevuDurumu.Bekliyor && RandevuTarihi > DateTime.Now;

        public string DurumEtiketi => Durum switch
        {
            RandevuDurumu.Bekliyor => "Onay Bekliyor",
            RandevuDurumu.Onaylandi => "Onaylandı",
            RandevuDurumu.Tamamlandi => "Tamamlandı",
            RandevuDurumu.Reddedildi => "İptal / Reddedildi",
            _ => "Belirsiz"
        };
    }

    public sealed record RandevuListeViewModel
    {
        public string KullaniciRolu { get; init; } = "Uye";
        public string SeciliFiltre { get; init; } = "tumu";
        public IReadOnlyList<RandevuSatirItem> Randevular { get; init; } = [];

        public bool AdminMi => KullaniciRolu == "Admin";
        public bool VeterinerMi => KullaniciRolu == "Veteriner";
        public bool YoneticiYetkiliMi => AdminMi || VeterinerMi;

        public int ToplamSayi => Randevular.Count;
        public int BekleyenSayi => Randevular.Count(r => r.Durum == RandevuDurumu.Bekliyor);
        public int OnayliSayi => Randevular.Count(r => r.Durum == RandevuDurumu.Onaylandi);
        public int TamamlananSayi => Randevular.Count(r => r.Durum == RandevuDurumu.Tamamlandi);
    }
}