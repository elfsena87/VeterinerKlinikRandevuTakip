using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Entities
{
    public class Asi
    {
        [Key]
        public int Id { get; set; }

        public int HayvanId { get; set; }
        public Hayvan? Hayvan { get; set; }

        public int? VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [MaxLength(100)]
        public string AsiAdi { get; set; }

        [DataType(DataType.Date)]
        public DateTime YapildigiTarih { get; set; }

        [DataType(DataType.Date)]
        public DateTime? SonrakiDozTarihi { get; set; }

        [MaxLength(250)]
        public string? Aciklama { get; set; }
    }
}