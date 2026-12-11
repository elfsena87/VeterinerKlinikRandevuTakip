using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.ViewModels
{
    public class HayvanFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(60, ErrorMessage = "Ad en fazla 60 karakter olabilir.")]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür seçimi zorunludur.")]
        [StringLength(40)]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = string.Empty;

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [StringLength(60)]
        [Display(Name = "Irk / Cins")]
        public string Irk { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime DogumTarihi { get; set; } = DateTime.Today.AddYears(-1);

        [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public double Kilo { get; set; }

        public string? MevcutFotoUrl { get; set; }

        [Display(Name = "Fotoğraf")]
        public IFormFile? Fotograf { get; set; }
    }
}