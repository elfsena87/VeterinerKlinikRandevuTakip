using VeterinerKlinikSistemi.ViewModels;

namespace VeterinerKlinikSistemi.Services
{
    public interface IHayvanServisi
    {
        Task<List<HayvanKartViewModel>> ListeleAsync(string kullaniciId, bool personelMi, string? arama);
        Task<HayvanFormViewModel?> FormIcinGetirAsync(int id, string kullaniciId, bool personelMi);
        Task<(bool Basarili, string? HataMesaji)> OlusturAsync(HayvanFormViewModel model, string sahipId);
        Task<(bool Basarili, string? HataMesaji)> GuncelleAsync(HayvanFormViewModel model, string kullaniciId, bool personelMi);
        Task<bool> SilAsync(int id, string kullaniciId, bool personelMi);
    }
}