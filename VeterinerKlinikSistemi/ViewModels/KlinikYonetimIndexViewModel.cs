using VeterinerKlinikSistemi.Entities;

namespace VeterinerKlinikSistemi.ViewModels
{
    public sealed record VeterinerOzetItem
    {
        public int Id { get; init; }
        public string AdSoyad { get; init; } = string.Empty;
        public string UzmanlikAlani { get; init; } = string.Empty;
        public bool AktifMi { get; init; }
        public IReadOnlyList<string> HizmetAdlari { get; init; } = [];
        public int MusaitlikGunSayisi { get; init; }

        public bool HizmetAtanmisMi => HizmetAdlari.Count > 0;
        public string DurumMetni => AktifMi ? "Aktif" : "Pasif";
        public string CalismaOzet => MusaitlikGunSayisi > 0
            ? $"{MusaitlikGunSayisi} gün tanımlı"
            : "Saat girilmedi";
    }

    public sealed record KlinikYonetimIndexViewModel
    {
        public IReadOnlyList<Hizmet> Hizmetler { get; init; } = [];
        public IReadOnlyList<VeterinerOzetItem> Veterinerler { get; init; } = [];

        public int AktifHekimSayisi => Veterinerler.Count(v => v.AktifMi);
        public decimal OrtalamaHizmetUcreti => Hizmetler.Count > 0
            ? Hizmetler.Average(h => h.Ucret)
            : 0m;
        public bool RandevuyaHazirMi => Hizmetler.Count > 0 && AktifHekimSayisi > 0;
    }
}