using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Entities
{
    public class Klinik
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı boş bırakılamaz.")]
        [MaxLength(100)]
        public string KlinikAdi { get; set; }

        [Required(ErrorMessage = "Adres bilgisi zorunludur.")]
        [MaxLength(250)]
        public string Adres { get; set; }

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [MaxLength(20)]
        public string Telefon { get; set; }

        public TimeSpan AcilisSaati { get; set; } = new TimeSpan(9, 0, 0);
        public TimeSpan KapanisSaati { get; set; } = new TimeSpan(19, 30, 0);

        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}