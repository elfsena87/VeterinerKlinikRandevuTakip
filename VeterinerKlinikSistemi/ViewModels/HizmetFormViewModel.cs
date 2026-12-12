using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.ViewModels
{
    public sealed class HizmetFormViewModel : IValidatableObject
    {
        public int Id { get; set; }

        [Display(Name = "Hizmet Adı")]
        public string? HizmetAdi { get; set; }

        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        [Display(Name = "İşlem Süresi (Dakika)")]
        public int SureDakika { get; set; } = 30;

        [Display(Name = "Ücret (₺)")]
        public decimal Ucret { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(HizmetAdi))
                yield return new ValidationResult("Hizmet adı boş bırakılamaz.", [nameof(HizmetAdi)]);
            else if (HizmetAdi.Trim().Length > 100)
                yield return new ValidationResult("Hizmet adı en fazla 100 karakter olabilir.", [nameof(HizmetAdi)]);

            if (Aciklama?.Length > 300)
                yield return new ValidationResult("Açıklama 300 karakteri geçemez.", [nameof(Aciklama)]);

            if (SureDakika is < 10 or > 260)
                yield return new ValidationResult("İşlem süresi 10 ile 260 dakika arasında olmalıdır.", [nameof(SureDakika)]);

            if (Ucret is < 0 or > 60000)
                yield return new ValidationResult("Ücret 0 ile 60.000 ₺ arasında olmalıdır.", [nameof(Ucret)]);
        }
    }
}