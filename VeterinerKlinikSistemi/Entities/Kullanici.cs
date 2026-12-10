using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinikSistemi.Entities
{
    public class Kullanici : IdentityUser
    {
        [Required(ErrorMessage = "Ad alanı boş bırakılamaz.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        public string Ad { get; set; }

        [Required(ErrorMessage = "Soyad alanı boş bırakılamaz.")]
        [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
        public string Soyad { get; set; }

        [NotMapped]
        public string AdSoyad => Ad + " " + Soyad;

        [ForeignKey("SahipId")]
        public ICollection<Hayvan> Hayvanlar { get; set; } = new List<Hayvan>();
    }
}