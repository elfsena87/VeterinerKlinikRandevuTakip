using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinikSistemi.Entities
{
    public class Hizmet
    {
        [Key]
        public int Id { get; set; }

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [MaxLength(100)]
        public string HizmetAdi { get; set; }

        [MaxLength(300)]
        public string? Aciklama { get; set; }

        [Range(10, 260, ErrorMessage = "Süre 10 ile 260 dakika arasında olmalıdır.")]
        public int SureDakika { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 60000, ErrorMessage = "Geçerli bir ücret giriniz.")]
        public decimal Ucret { get; set; }

        public ICollection<VeterinerHizmet> VeterinerHizmetleri { get; set; } = new List<VeterinerHizmet>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}