using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Contracts;
using VeterinerKlinikSistemi.Entities;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Data;

public static class KlinikLinqProjeksiyonlari
{
    public static async Task<SayfaliYanit<HastaKartDto>> HastaSayfalaAsync(
        this VetKlinikDbContext db,
        OturumBaglami oturum,
        HastaSorguParametreleri parametreler,
        CancellationToken ct = default)
    {
        DateTime bugun = DateTime.Today;
        var (sayfa, boyut) = parametreler.SayfalamaNormalizeEt();

        IQueryable<Hayvan> sorgu = db.ErisilebilirHayvanlar(oturum);

        if (!string.IsNullOrWhiteSpace(parametreler.Tur))
        {
            string tur = parametreler.Tur.Trim();
            sorgu = sorgu.Where(h => h.Tur == tur);
        }

        if (!string.IsNullOrWhiteSpace(parametreler.Arama))
        {
            string aranan = parametreler.Arama.Trim();
            sorgu = sorgu.Where(h => h.Ad.Contains(aranan) || h.Irk.Contains(aranan));
        }

        if (parametreler.GecikmisAsi.HasValue)
        {
            sorgu = parametreler.GecikmisAsi.Value
                ? sorgu.Where(h => h.Asilar.Any(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi < bugun))
                : sorgu.Where(h => !h.Asilar.Any(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi < bugun));
        }

        int toplamKayit = await sorgu.CountAsync(ct);

        var hamListe = await (
            from h in sorgu
            join u in db.Users.AsNoTracking() on h.SahipId equals u.Id into sahipGrup
            from sahip in sahipGrup.DefaultIfEmpty()
            orderby h.Ad, h.Id
            select new
            {
                h.Id,
                h.Ad,
                h.Tur,
                h.Irk,
                Kilo = (double)h.Kilo,
                SahipAdSoyad = sahip != null ? (sahip.Ad + " " + sahip.Soyad).Trim() : "Üye",
                ToplamAsiSayisi = h.Asilar.Count,
                SiradakiAsi = h.Asilar
                    .Where(a => a.SonrakiDozTarihi != null)
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .Select(a => new { a.AsiAdi, Tarih = a.SonrakiDozTarihi!.Value })
                    .FirstOrDefault()
            }
        )
        .Skip((sayfa - 1) * boyut)
        .Take(boyut)
        .ToListAsync(ct);

        var veriler = hamListe
            .Select(x => new HastaKartDto(
                x.Id,
                x.Ad,
                x.Tur,
                x.Irk,
                Math.Round(x.Kilo, 2),
                x.SahipAdSoyad,
                x.ToplamAsiSayisi,
                x.SiradakiAsi?.AsiAdi,
                x.SiradakiAsi?.Tarih))
            .ToList();

        return new SayfaliYanit<HastaKartDto>(toplamKayit, sayfa, boyut, veriler);
    }

    public static async Task<HastaKartDto?> HastaDetayGetirAsync(
        this VetKlinikDbContext db,
        OturumBaglami oturum,
        int hayvanId,
        CancellationToken ct = default)
    {
        var ham = await (
            from h in db.ErisilebilirHayvanlar(oturum)
            where h.Id == hayvanId
            join u in db.Users.AsNoTracking() on h.SahipId equals u.Id into sahipGrup
            from sahip in sahipGrup.DefaultIfEmpty()
            select new
            {
                h.Id,
                h.Ad,
                h.Tur,
                h.Irk,
                Kilo = (double)h.Kilo,
                SahipAdSoyad = sahip != null ? (sahip.Ad + " " + sahip.Soyad).Trim() : "Üye",
                ToplamAsiSayisi = h.Asilar.Count,
                SiradakiAsi = h.Asilar
                    .Where(a => a.SonrakiDozTarihi != null)
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .Select(a => new { a.AsiAdi, Tarih = a.SonrakiDozTarihi!.Value })
                    .FirstOrDefault()
            }
        ).FirstOrDefaultAsync(ct);

        return ham is null
            ? null
            : new HastaKartDto(
                ham.Id,
                ham.Ad,
                ham.Tur,
                ham.Irk,
                Math.Round(ham.Kilo, 2),
                ham.SahipAdSoyad,
                ham.ToplamAsiSayisi,
                ham.SiradakiAsi?.AsiAdi,
                ham.SiradakiAsi?.Tarih);
    }

    public static async Task<IReadOnlyList<AsiTakipDto>> AsiListesiProjeksiyonAsync(
        this VetKlinikDbContext db,
        OturumBaglami oturum,
        string? durumFiltre = null,
        int? hayvanId = null,
        CancellationToken ct = default)
    {
        DateTime bugun = DateTime.Today;
        IQueryable<Asi> sorgu = db.ErisilebilirAsilar(oturum);

        if (hayvanId is > 0)
            sorgu = sorgu.Where(a => a.HayvanId == hayvanId.Value);

        var hamSatirlar = await sorgu
            .OrderBy(a => a.SonrakiDozTarihi == null)
            .ThenBy(a => a.SonrakiDozTarihi)
            .ThenByDescending(a => a.YapildigiTarih)
            .Select(a => new
            {
                a.Id,
                a.HayvanId,
                HayvanAd = a.Hayvan != null ? a.Hayvan.Ad : "Hasta",
                HayvanTur = a.Hayvan != null ? a.Hayvan.Tur : "-",
                a.AsiAdi,
                a.YapildigiTarih,
                a.SonrakiDozTarihi,
                HekimAdSoyad = a.Veteriner != null ? a.Veteriner.AdSoyad : "Bireysel / Dış Klinik"
            })
            .ToListAsync(ct);

        IEnumerable<AsiTakipDto> projeksiyon = hamSatirlar.Select(x =>
        {
            int? kalanGun = x.SonrakiDozTarihi.HasValue
                ? (x.SonrakiDozTarihi.Value.Date - bugun).Days
                : null;

            string durum = kalanGun switch
            {
                null => "tamamlandi",
                < 0 => "gecikmis",
                <= 14 => "yaklasan",
                _ => "planli"
            };

            return new AsiTakipDto(
                x.Id,
                x.HayvanId,
                x.HayvanAd,
                x.HayvanTur,
                x.AsiAdi,
                x.YapildigiTarih,
                x.SonrakiDozTarihi,
                kalanGun,
                durum,
                x.HekimAdSoyad);
        });

        if (!string.IsNullOrWhiteSpace(durumFiltre) && durumFiltre != "tumu")
        {
            string kod = durumFiltre.Trim().ToLowerInvariant();
            projeksiyon = projeksiyon.Where(x => x.Durum == kod);
        }

        return projeksiyon.ToList();
    }

    public static async Task<IReadOnlyList<RandevuOzetDto>> RandevuAkisiProjeksiyonAsync(
        this VetKlinikDbContext db,
        OturumBaglami oturum,
        DateTime? tarih = null,
        CancellationToken ct = default)
    {
        IQueryable<Randevu> sorgu = db.ErisilebilirRandevular(oturum);

        if (tarih.HasValue)
        {
            DateTime gunBaslangic = tarih.Value.Date;
            DateTime gunBitis = gunBaslangic.AddDays(1);
            sorgu = sorgu.Where(r => r.RandevuTarihi >= gunBaslangic && r.RandevuTarihi < gunBitis);
        }

        return await sorgu
            .OrderByDescending(r => r.RandevuTarihi)
            .Select(r => new RandevuOzetDto(
                r.Id,
                r.RandevuTarihi,
                r.BitisTarihi,
                r.Durum.ToString(),
                r.Hayvan != null ? r.Hayvan.Ad : "Hasta",
                r.Hayvan != null ? r.Hayvan.Tur : "-",
                r.Hizmet != null ? r.Hizmet.HizmetAdi : "Muayene",
                r.Veteriner != null ? r.Veteriner.AdSoyad : "Atanmadı",
                r.Veteriner != null ? r.Veteriner.UzmanlikAlani : "-"))
            .ToListAsync(ct);
    }

    public static async Task<KlinikAnalitikDto> KlinikAnalitikGetirAsync(
        this VetKlinikDbContext db,
        OturumBaglami oturum,
        CancellationToken ct = default)
    {
        DateTime bugun = DateTime.Today;
        DateTime yarin = bugun.AddDays(1);
        DateTime ikiHaftaSonra = bugun.AddDays(14);

        IQueryable<Hayvan> hayvanSorgu = db.ErisilebilirHayvanlar(oturum);
        IQueryable<Asi> asiSorgu = db.ErisilebilirAsilar(oturum);
        IQueryable<Randevu> randevuSorgu = db.ErisilebilirRandevular(oturum);

        int toplamHasta = await hayvanSorgu.CountAsync(ct);

        int gecikmisAsi = await asiSorgu.CountAsync(
            a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi < bugun, ct);

        int yaklasanAsi = await asiSorgu.CountAsync(
            a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi >= bugun && a.SonrakiDozTarihi <= ikiHaftaSonra, ct);

        int bugunkuRandevu = await randevuSorgu.CountAsync(
            r => r.Durum != RandevuDurumu.Reddedildi && r.RandevuTarihi >= bugun && r.RandevuTarihi < yarin, ct);

        var hamTurDagilimi = await hayvanSorgu
            .GroupBy(h => h.Tur)
            .Select(g => new
            {
                Tur = g.Key,
                HastaSayisi = g.Count(),
                OrtalamaKilo = g.Average(x => (double)x.Kilo)
            })
            .OrderByDescending(x => x.HastaSayisi)
            .ToListAsync(ct);

        var turDagilimi = hamTurDagilimi
            .Select(x => new TurIstatistikDto(
                x.Tur,
                x.HastaSayisi,
                Math.Round(x.OrtalamaKilo, 2)))
            .ToList();

     var randevuSayilari = await db.Randevular.AsNoTracking()
            .Where(r => r.VeterinerId > 0 && r.Durum != RandevuDurumu.Reddedildi)
            .GroupBy(r => r.VeterinerId)
            .Select(g => new
            {
                VeterinerId = g.Key,
                Toplam = g.Count(),
                Tamamlanan = g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? 1 : 0)
            })
            .ToDictionaryAsync(x => x.VeterinerId, ct);
            
        var aktifHekimler = await db.Veterinerler.AsNoTracking()
            .Where(v => v.AktifMi)
            .OrderBy(v => v.AdSoyad)
            .Select(v => new { v.Id, v.AdSoyad, v.UzmanlikAlani })
            .ToListAsync(ct);

        var hekimYogunlugu = aktifHekimler
            .Select(h =>
            {
                randevuSayilari.TryGetValue(h.Id, out var istatistik);
                return new HekimYogunlukDto(
                    h.Id,
                    h.AdSoyad,
                    h.UzmanlikAlani,
                    istatistik?.Toplam ?? 0,
                    istatistik?.Tamamlanan ?? 0);
            })
            .ToList();

        return new KlinikAnalitikDto(
            DateTime.Now,
            toplamHasta,
            gecikmisAsi,
            yaklasanAsi,
            bugunkuRandevu,
            turDagilimi,
            hekimYogunlugu);
    }
}