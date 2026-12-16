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

    public sealed record OrtakRandevuTalebi(
        int HayvanId,
        int VeterinerId,
        int HizmetId,
        DateTime Tarih,
        TimeSpan BaslangicSaati,
        string? Sikayet = null);

    public sealed record OrtakRandevuSonucu(
        bool Basarili,
        string Mesaj,
        int? RandevuId = null,
        string? HastaAdi = null,
        string? VeterinerAdi = null,
        string? HizmetAdi = null,
        DateTime? Baslangic = null,
        DateTime? Bitis = null,
        decimal? ToplamUcret = null,
        string? Durum = null);

    public sealed record HekimGunlukMusaitlikBilgisi(
        int VeterinerId,
        string AdSoyad,
        string UzmanlikAlani,
        IReadOnlyList<string> VardiyaSaatleri,
        int DoluRandevuSayisi,
        bool MusaitMi,
        IReadOnlyList<string> UygunSaatSlotlari);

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

        Task<IReadOnlyList<HekimGunlukMusaitlikBilgisi>> GunlukHekimMusaitlikleriniGetirAsync(
            DateTime tarih,
            int? hizmetId = null,
            string? uzmanlikFiltresi = null,
            int? sureDakika = null,
            CancellationToken ct = default);

        Task<IslemSonucu> RandevuOlusturAsync(
            string sahipId,
            RandevuOlusturViewModel model,
            CancellationToken ct = default);

        Task<OrtakRandevuSonucu> OrtakRandevuOlusturAsync(
            OturumBaglami oturum,
            OrtakRandevuTalebi talep,
            CancellationToken ct = default);

        Task<IslemSonucu> DurumGuncelleAsync(
            OturumBaglami oturum,
            DurumDegisiklikTalebi talep,
            CancellationToken ct = default);
    }
}