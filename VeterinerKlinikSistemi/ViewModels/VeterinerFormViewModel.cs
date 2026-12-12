using System.ComponentModel.DataAnnotations;
using System.Net.Mail;

namespace VeterinerKlinikSistemi.ViewModels
{
    public sealed record HizmetSecenekItem
    {
        public int Id { get; init; }
        public string HizmetAdi { get; init; } = string.Empty;
        public decimal Ucret { get; init; }
    }

    public sealed class VeterinerFormViewModel : IValidatableObject
    {
        public int Id { get; set; }

        [Display(Name = "Hekim Adı Soyadı")]
        public string? AdSoyad { get; set; }

        [Display(Name = "Kurumsal E-posta")]
        public string? Email { get; set; }

        [Display(Name = "Giriş Şifresi")]
        public string? Sifre { get; set; } = "123";

        [Display(Name = "Uzmanlık Alanı")]
        public string? UzmanlikAlani { get; set; }

        [Display(Name = "Aktif Görevde")]
        public bool AktifMi { get; set; } = true;

        public List<int> SeciliHizmetIdler { get; set; } = [];
        public List<HizmetSecenekItem> TumHizmetler { get; set; } = [];

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(AdSoyad))
                yield return new ValidationResult("Hekim adı soyadı boş bırakılamaz.", [nameof(AdSoyad)]);
            else if (AdSoyad.Trim().Length > 100)
                yield return new ValidationResult("Ad soyad en fazla 100 karakter olabilir.", [nameof(AdSoyad)]);

            if (string.IsNullOrWhiteSpace(UzmanlikAlani))
                yield return new ValidationResult("Uzmanlık alanı belirtilmelidir.", [nameof(UzmanlikAlani)]);
            else if (UzmanlikAlani.Trim().Length > 100)
                yield return new ValidationResult("Uzmanlık alanı 100 karakteri geçemez.", [nameof(UzmanlikAlani)]);

            if (Id == 0)
            {
                if (string.IsNullOrWhiteSpace(Email) || !MailAddress.TryCreate(Email.Trim(), out _))
                    yield return new ValidationResult("Geçerli bir kurumsal e-posta adresi giriniz.", [nameof(Email)]);

                if (string.IsNullOrWhiteSpace(Sifre) || Sifre.Length < 3)
                    yield return new ValidationResult("Giriş şifresi en az 3 karakter olmalıdır.", [nameof(Sifre)]);
            }
        }
    }
}