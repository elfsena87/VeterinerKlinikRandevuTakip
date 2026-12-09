using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinikSistemi.Entities
{
    public enum RandevuDurumu
    {
        Bekliyor,
        Onaylandi,
        Reddedildi,
        Tamamlandi
    }

    public class Randevu
    {
        [Key]
        public int Id { get; set; }

        public int HayvanId { get; set; }
        public Hayvan? Hayvan { get; set; }

        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        public DateTime RandevuTarihi { get; set; }
        public DateTime BitisTarihi { get; set; }

        public int SureDakika { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal ToplamUcret { get; set; }

        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [MaxLength(350)]
        public string? Sikayet { get; set; }

        [MaxLength(1000)]
        public string? MuayeneNotu { get; set; }
    }
}