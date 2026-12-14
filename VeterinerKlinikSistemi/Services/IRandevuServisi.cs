using VeterinerKlinikSistemi.Entities;
using VeterinerKlinikSistemi.ViewModels;

namespace VeterinerKlinikSistemi.Services
{
    public readonly record struct OturumBaglami(string KullaniciId, bool AdminMi, bool VeterinerMi)
    {
        public string RolAdi => AdminMi ? "Admin" : VeterinerMi ? "Veteriner" : "Uye";
    }

    public readonly record struct SlotSorgusu(int VeterinerId, int HizmetId, DateTime Tarih);

    public readonly record struct DurumDegisiklikTalebi(
        int RandevuId,
        RandevuDurumu YeniDurum,
        string? MuayeneNotu = null);

    public interface IRandevuServisi
    {
        Task<RandevuListeViewModel> RandevulariGetirAsync(
            OturumBaglami oturum,
            string filtre = "tumu",
            CancellationToken ct = default);

        Task<RandevuOlusturViewModel> OlusturFormHazirlaAsync(
            string sahipId,
            int? hizmetId = null,
            int? veterinerId = null,
            DateTime? tarih = null,
            CancellationToken ct = default);

        Task<IReadOnlyList<VeterinerSecenekItem>> HizmeteGoreVeterinerleriGetirAsync(
            int hizmetId,
            CancellationToken ct = default);

        Task<IReadOnlyList<MusaitSlotItem>> BosSlotlariHesaplaAsync(
            SlotSorgusu sorgu,
            CancellationToken ct = default);

        Task<IslemSonucu> RandevuOlusturAsync(
            string sahipId,
            RandevuOlusturViewModel model,
            CancellationToken ct = default);

        Task<IslemSonucu> DurumGuncelleAsync(
            OturumBaglami oturum,
            DurumDegisiklikTalebi talep,
            CancellationToken ct = default);
    }
}