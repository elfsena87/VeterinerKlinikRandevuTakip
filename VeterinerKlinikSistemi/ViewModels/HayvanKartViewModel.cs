namespace VeterinerKlinikSistemi.ViewModels
{
    public class HayvanKartViewModel
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string Irk { get; set; } = string.Empty;
        public DateTime DogumTarihi { get; set; }
        public double Kilo { get; set; }
        public string? FotoUrl { get; set; }
        public string SahipAdSoyad { get; set; } = string.Empty;

        public int Yas => Math.Max(0, DateTime.Today.Year - DogumTarihi.Year);
    }
}