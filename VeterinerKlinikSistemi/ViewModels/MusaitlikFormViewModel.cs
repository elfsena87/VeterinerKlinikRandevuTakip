using System.ComponentModel.DataAnnotations;
using VeterinerKlinikSistemi.Entities;

namespace VeterinerKlinikSistemi.ViewModels
{
    public sealed class MusaitlikFormViewModel : IValidatableObject
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;

        [Display(Name = "Çalışma Günü")]
        public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

        [Display(Name = "Başlangıç Saati")]
        public TimeSpan BaslangicSaati { get; set; } = new(9, 0, 0);

        [Display(Name = "Bitiş Saati")]
        public TimeSpan BitisSaati { get; set; } = new(17, 0, 0);

        public List<Musaitlik> MevcutSaatler { get; set; } = [];

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!Enum.IsDefined(Gun))
                yield return new ValidationResult("Geçerli bir haftanın günü seçilmelidir.", [nameof(Gun)]);

            if (BitisSaati <= BaslangicSaati)
            {
                yield return new ValidationResult(
                    "Bitiş saati başlangıç saatinden ileri bir saat olmalıdır.",
                    [nameof(BitisSaati)]);
                yield break;
            }

            if ((BitisSaati - BaslangicSaati).TotalMinutes < 30)
            {
                yield return new ValidationResult(
                    "Çalışma aralığı en az 30 dakika olmalıdır.",
                    [nameof(BaslangicSaati), nameof(BitisSaati)]);
            }
        }
    }
}