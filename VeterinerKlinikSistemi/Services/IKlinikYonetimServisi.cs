using VeterinerKlinikSistemi.ViewModels;

namespace VeterinerKlinikSistemi.Services
{
    public readonly record struct IslemSonucu(bool Basarili, string? Mesaj = null)
    {
        public static IslemSonucu Tamam(string? mesaj = null) => new(true, mesaj);
        public static IslemSonucu Hata(string mesaj) => new(false, mesaj);
    }

    public interface IKlinikYonetimServisi
    {
        Task<KlinikYonetimIndexViewModel> OzetGetirAsync(CancellationToken ct = default);

        // Hizmet işlemleri
        Task<HizmetFormViewModel?> HizmetFormGetirAsync(int id, CancellationToken ct = default);
        Task<IslemSonucu> HizmetKaydetAsync(HizmetFormViewModel model, CancellationToken ct = default);
        Task<IslemSonucu> HizmetSilAsync(int id, CancellationToken ct = default);

        // Hekim işlemleri
        Task<VeterinerFormViewModel?> VeterinerFormGetirAsync(int? id, CancellationToken ct = default);
        Task<IslemSonucu> VeterinerKaydetAsync(VeterinerFormViewModel model, CancellationToken ct = default);
        Task<bool> VeterinerDurumDegistirAsync(int id, CancellationToken ct = default);

        // Çalışma saati işlemleri
        Task<MusaitlikFormViewModel?> MusaitlikSayfasiGetirAsync(int veterinerId, CancellationToken ct = default);
        Task<IslemSonucu> MusaitlikEkleAsync(MusaitlikFormViewModel model, CancellationToken ct = default);
        Task<int?> MusaitlikSilAsync(int musaitlikId, CancellationToken ct = default);
    }
}