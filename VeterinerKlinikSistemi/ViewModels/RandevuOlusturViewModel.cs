using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.ViewModels
{
    public sealed record HayvanSecenekItem(int Id, string Ad, string Tur, string Irk)
    {
        public string GorunenAd => $"{Ad} ({Tur} • {Irk})";
    }

    public sealed record HizmetKartItem(
        int Id,
        string HizmetAdi,
        string? Aciklama,
        int SureDakika,
        decimal Ucret)
    {
        public string TarifeOzeti => $"{SureDakika} dk • {Ucret:N2} ₺";
    }

    public sealed record VeterinerSecenekItem(int Id, string AdSoyad, string UzmanlikAlani)
    {
        public string UnvanVeUzmanlik => $"{AdSoyad} — {UzmanlikAlani}";
    }

    public readonly record struct MusaitSlotItem(TimeSpan Baslangic, TimeSpan Bitis)
    {
        public string Etiket => $"{Baslangic:hh\\:mm} - {Bitis:hh\\:mm}";
        public string Deger => Baslangic.ToString(@"hh\:mm");
    }

    public sealed class RandevuOlusturViewModel : IValidatableObject
    {
        [Display(Name = "Evcil Hayvan")]
        public int HayvanId { get; set; }

        [Display(Name = "Klinik Hizmeti")]
        public int HizmetId { get; set; }

        [Display(Name = "Veteriner Hekim")]
        public int VeterinerId { get; set; }

        [Display(Name = "Randevu Tarihi")]
        [DataType(DataType.Date)]
        public DateTime Tarih { get; set; } = DateTime.Today.AddDays(1);

        [Display(Name = "Randevu Saati")]
        public string? SecilenSaat { get; set; }

        [Display(Name = "Şikayet / Ön Bilgi")]
        public string? Sikayet { get; set; }

        public IReadOnlyList<HayvanSecenekItem> Hayvanlar { get; set; } = [];
        public IReadOnlyList<HizmetKartItem> Hizmetler { get; set; } = [];
        public IReadOnlyList<VeterinerSecenekItem> UygunVeterinerler { get; set; } = [];
        public IReadOnlyList<MusaitSlotItem> BosSlotlar { get; set; } = [];

        public bool HayvanKayitliMi => Hayvanlar.Count > 0;
        public bool HizmetMevcutMu => Hizmetler.Count > 0;
        public HizmetKartItem? SeciliHizmet => Hizmetler.FirstOrDefault(h => h.Id == HizmetId);

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            (Func<bool> GecersizMi, string Mesaj, string[] Alanlar)[] kurallar =
            [
                (() => HayvanId <= 0, "Lütfen randevu alınacak evcil hayvanı seçiniz.", [nameof(HayvanId)]),
                (() => HizmetId <= 0, "Lütfen bir klinik hizmeti seçiniz.", [nameof(HizmetId)]),
                (() => VeterinerId <= 0, "Lütfen bir veteriner hekim seçiniz.", [nameof(VeterinerId)]),
                (() => Tarih.Date < DateTime.Today, "Geçmiş bir tarihe randevu oluşturulamaz.", [nameof(Tarih)]),
                (() => Tarih.Date > DateTime.Today.AddDays(60), "En fazla 60 gün sonrası için randevu alınabilir.", [nameof(Tarih)]),
                (() => string.IsNullOrWhiteSpace(SecilenSaat) || !TimeSpan.TryParse(SecilenSaat, out _),
                    "Lütfen uygun bir randevu saat dilimi seçiniz.", [nameof(SecilenSaat)]),
                (() => Sikayet?.Length > 350, "Şikayet açıklaması en fazla 350 karakter olabilir.", [nameof(Sikayet)])
            ];

            return kurallar
                .Where(k => k.GecersizMi())
                .Select(k => new ValidationResult(k.Mesaj, k.Alanlar));
        }
    }
}