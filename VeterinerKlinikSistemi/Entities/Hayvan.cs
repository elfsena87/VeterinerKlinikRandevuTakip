using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Entities
{
    public class Hayvan
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string SahipId { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [MaxLength(60)]
        public string Ad { get; set; }

        [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
        [MaxLength(40)]
        public string Tur { get; set; }

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [MaxLength(60)]
        public string Irk { get; set; }

        [DataType(DataType.Date)]
        public DateTime DogumTarihi { get; set; }

        [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
        public double Kilo { get; set; }

        public string? FotoUrl { get; set; }

        public ICollection<Asi> Asilar { get; set; } = new List<Asi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}