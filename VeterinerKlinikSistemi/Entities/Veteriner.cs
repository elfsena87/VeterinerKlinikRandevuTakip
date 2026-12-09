using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Entities
{
    public class Veteriner
    {
        [Key]
        public int Id { get; set; }

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        public string? UserId { get; set; }

        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [MaxLength(100)]
        public string AdSoyad { get; set; }

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [MaxLength(100)]
        public string UzmanlikAlani { get; set; }

        public bool AktifMi { get; set; } = true;

        public ICollection<VeterinerHizmet> VeterinerHizmetleri { get; set; } = new List<VeterinerHizmet>();
        public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}