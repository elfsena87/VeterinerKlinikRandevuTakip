using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Entities;

namespace VeterinerKlinikSistemi.Mcp;

public sealed record HastaKarnesiIstegi
{
    [AracParametre("Hasta ID numarası (biliniyorsa doğrudan eşleştirme için kullanılır).")]
    public int? HayvanId { get; init; }

    [AracParametre("Hasta adı veya ırkı üzerinden arama metni.")]
    public string? Arama { get; init; }
}

public sealed record AsiRiskTaramaIstegi
{
    [AracParametre("Yaklaşan aşılar için ileriye dönük taranacak gün sayısı (varsayılan: 14).")]
    public int? UfukGunSayisi { get; init; }

    [AracParametre("İsteğe bağlı tür filtresi (örn. Kedi, Köpek).")]
    public string? Tur { get; init; }
}

public sealed record HekimMusaitlikIstegi
{
    [AracParametre("Kontrol edilecek tarih (YYYY-AA-GG formatında, örn. 2026-12-18).")]
    public string Tarih { get; init; } = string.Empty;

    [AracParametre("Planlanan randevu süresi dakika cinsinden (varsayılan: 30).")]
    public int? SureDakika { get; init; }

    [AracParametre("İsteğe bağlı uzmanlık alanı filtresi (örn. Cerrahi, İç Hastalıkları).")]
    public string? UzmanlikFiltresi { get; init; }
}

public sealed class KlinikYapayZekaAraclari(VetKlinikDbContext db)
{
    [KlinikMcpAraci(
        "hasta_saglik_karnesi_ozetle",
        "Belirtilen hasta ID'si veya adı/ırkı ile hastanın kimlik kartını, aşı geçmişini, yaklaşan dozlarını ve son randevularını özetler.")]
    public async Task<object> HastaSaglikKarnesiOzetleAsync(HastaKarnesiIstegi istek)
    {
        if (istek.HayvanId is null && string.IsNullOrWhiteSpace(istek.Arama))
            throw new ArgumentException("Arama yapabilmek için 'hayvanId' veya 'arama' alanlarından en az biri verilmelidir.");

        DateTime bugun = DateTime.Today;
        IQueryable<Hayvan> sorgu = db.Hayvanlar.AsNoTracking();

        if (istek.HayvanId is > 0)
        {
            sorgu = sorgu.Where(h => h.Id == istek.HayvanId.Value);
        }
        else
        {
            string aranan = istek.Arama!.Trim();
            sorgu = sorgu.Where(h => h.Ad.Contains(aranan) || h.Irk.Contains(aranan));
        }

        var eslesenHastalar = await (
            from h in sorgu
            join u in db.Users.AsNoTracking() on h.SahipId equals u.Id into sahipGrup
            from sahip in sahipGrup.DefaultIfEmpty()
            orderby h.Id
            select new
            {
                h.Id,
                h.Ad,
                h.Tur,
                h.Irk,
                Kilo = (double)h.Kilo,
                Sahip = sahip != null ? (sahip.Ad + " " + sahip.Soyad).Trim() : "Kayıtsız Sahip",
                SahipEmail = sahip != null ? sahip.Email : null
            }
        )
        .Take(5)
        .ToListAsync();

        if (eslesenHastalar.Count == 0)
        {
            return new
            {
                bulundu = false,
                mesaj = "Kriterlere uygun hasta kaydı bulunamadı."
            };
        }

        int[] hastaIdleri = [.. eslesenHastalar.Select(h => h.Id)];

        var asilar = await db.Asilar.AsNoTracking()
            .Where(a => hastaIdleri.Contains(a.HayvanId))
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new
            {
                a.HayvanId,
                a.AsiAdi,
                a.YapildigiTarih,
                a.SonrakiDozTarihi,
                Hekim = a.Veteriner != null ? a.Veteriner.AdSoyad : "Bireysel / Dış Klinik",
                a.Aciklama
            })
            .ToListAsync();

        var sonRandevular = await db.Randevular.AsNoTracking()
            .Where(r => hastaIdleri.Contains(r.HayvanId))
            .OrderByDescending(r => r.RandevuTarihi)
            .Select(r => new
            {
                r.HayvanId,
                Tarih = r.RandevuTarihi,
                Durum = r.Durum.ToString(),
                Hizmet = r.Hizmet != null ? r.Hizmet.HizmetAdi : "Muayene",
                Hekim = r.Veteriner != null ? r.Veteriner.AdSoyad : "Atanmadı"
            })
            .ToListAsync();

        var karneler = eslesenHastalar.Select(h =>
        {
            var hastaAsilari = asilar
                .Where(a => a.HayvanId == h.Id)
                .Select(a =>
                {
                    int? kalanGun = a.SonrakiDozTarihi.HasValue
                        ? (a.SonrakiDozTarihi.Value.Date - bugun).Days
                        : null;

                    string durum = kalanGun switch
                    {
                        null => "tamamlandi",
                        < 0 => "gecikmis",
                        <= 14 => "yaklasan",
                        _ => "planli"
                    };

                    return new
                    {
                        a.AsiAdi,
                        yapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                        sonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
                        kalanGun,
                        durum,
                        a.Hekim,
                        a.Aciklama
                    };
                })
                .ToList();

            int gecikmisSayisi = hastaAsilari.Count(x => x.durum == "gecikmis");
            int yaklasanSayisi = hastaAsilari.Count(x => x.durum == "yaklasan");

            string klinikUyari = (gecikmisSayisi, yaklasanSayisi) switch
            {
                (> 0, _) => $"DİKKAT: {gecikmisSayisi} adet gecikmiş aşı dozu mevcut.",
                (0, > 0) => $"Hatırlatma: Önümüzdeki 14 gün içinde {yaklasanSayisi} aşı randevusu var.",
                _ => "Aşı takvimi güncel, gecikmiş doz bulunmuyor."
            };

            return new
            {
                hastaId = h.Id,
                ad = h.Ad,
                tur = h.Tur,
                irk = h.Irk,
                kiloKg = Math.Round(h.Kilo, 2),
                sahip = h.Sahip,
                sahipEmail = h.SahipEmail,
                klinikUyari,
                asilar = hastaAsilari,
                sonRandevular = sonRandevular
                    .Where(r => r.HayvanId == h.Id)
                    .Take(5)
                    .Select(r => new
                    {
                        tarih = r.Tarih.ToString("yyyy-MM-dd HH:mm"),
                        r.Durum,
                        r.Hizmet,
                        r.Hekim
                    })
            };
        });

        return new
        {
            bulundu = true,
            toplamEslesme = eslesenHastalar.Count,
            karneler
        };
    }

    [KlinikMcpAraci(
        "asi_risk_taramasi_yap",
        "Klinik genelinde gecikmiş ve belirtilen gün ufku içinde yaklaşan aşıları tarayarak öncelikli takip listesi çıkarır.")]
    public async Task<object> AsiRiskTaramasiYapAsync(AsiRiskTaramaIstegi istek)
    {
        DateTime bugun = DateTime.Today;
        int ufukGun = Math.Clamp(istek.UfukGunSayisi ?? 14, 1, 90);
        DateTime sinirTarih = bugun.AddDays(ufukGun);

        IQueryable<Asi> sorgu = db.Asilar.AsNoTracking()
            .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi <= sinirTarih);

        if (!string.IsNullOrWhiteSpace(istek.Tur))
        {
            string tur = istek.Tur.Trim();
            sorgu = sorgu.Where(a => a.Hayvan != null && a.Hayvan.Tur == tur);
        }

        var hamListe = await sorgu
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new
            {
                a.Id,
                a.HayvanId,
                HastaAd = a.Hayvan != null ? a.Hayvan.Ad : "Hasta",
                HastaTur = a.Hayvan != null ? a.Hayvan.Tur : "-",
                a.AsiAdi,
                SonrakiDoz = a.SonrakiDozTarihi!.Value,
                Hekim = a.Veteriner != null ? a.Veteriner.AdSoyad : "Bireysel / Dış Klinik"
            })
            .ToListAsync();

        var taramaSonuclari = hamListe.Select(x =>
        {
            int gunFarki = (x.SonrakiDoz.Date - bugun).Days;
            string oncelik = gunFarki switch
            {
                < -7 => "Kritik (7+ gün gecikmiş)",
                < 0 => "Yuksek (Gecikmiş)",
                <= 3 => "Yuksek (3 gün içinde)",
                _ => "Orta (Yaklaşan)"
            };

            return new
            {
                asiId = x.Id,
                x.HayvanId,
                x.HastaAd,
                x.HastaTur,
                x.AsiAdi,
                planlananTarih = x.SonrakiDoz.ToString("yyyy-MM-dd"),
                gunFarki,
                oncelik,
                x.Hekim
            };
        }).ToList();

        return new
        {
            raporTarihi = bugun.ToString("yyyy-MM-dd"),
            ufukGunSayisi = ufukGun,
            toplamRiskliKayit = taramaSonuclari.Count,
            gecikmisSayisi = taramaSonuclari.Count(x => x.gunFarki < 0),
            yaklasanSayisi = taramaSonuclari.Count(x => x.gunFarki >= 0),
            kayitlar = taramaSonuclari
        };
    }

    [KlinikMcpAraci(
        "hekim_musaitlik_analiz_et",
        "Belirtilen tarihte aktif veteriner hekimlerin dolu randevu bloklarını analiz edip 09:00-18:00 arasındaki uygun saat aralıklarını hesaplar.")]
    public async Task<object> HekimMusaitlikAnalizEtAsync(HekimMusaitlikIstegi istek)
    {
        if (!DateTime.TryParse(istek.Tarih, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime secilenTarih))
            throw new ArgumentException("Geçerli bir tarih giriniz (örn. '2026-12-18').");

        DateTime gun = secilenTarih.Date;
        DateTime mesaiBaslangic = gun.AddHours(9);
        DateTime mesaiBitis = gun.AddHours(18);
        int gerekenDakika = Math.Clamp(istek.SureDakika ?? 30, 15, 180);

        IQueryable<Veteriner> hekimSorgu = db.Veterinerler.AsNoTracking().Where(v => v.AktifMi);
        if (!string.IsNullOrWhiteSpace(istek.UzmanlikFiltresi))
        {
            string uzmanlik = istek.UzmanlikFiltresi.Trim();
            hekimSorgu = hekimSorgu.Where(v => v.UzmanlikAlani.Contains(uzmanlik));
        }

        var hekimler = await hekimSorgu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new { v.Id, v.AdSoyad, v.UzmanlikAlani })
            .ToListAsync();

        var gunRandevulari = await db.Randevular.AsNoTracking()
            .Where(r => r.RandevuTarihi >= mesaiBaslangic
                        && r.RandevuTarihi < mesaiBitis
                        && r.Durum != RandevuDurumu.Reddedildi)
            .OrderBy(r => r.RandevuTarihi)
            .Select(r => new
            {
                r.VeterinerId,
                r.RandevuTarihi,
                r.BitisTarihi
            })
            .ToListAsync();

        var hekimProgramlari = hekimler.Select(hekim =>
        {
            var doluBloklar = gunRandevulari
                .Where(r => r.VeterinerId == hekim.Id)
                .ToList();

            var bosAraliklar = new List<string>();
            DateTime imlec = mesaiBaslangic;

            foreach (var blok in doluBloklar)
            {
                DateTime blokBas = blok.RandevuTarihi < mesaiBaslangic ? mesaiBaslangic : blok.RandevuTarihi;
                DateTime blokBit = blok.BitisTarihi > mesaiBitis ? mesaiBitis : blok.BitisTarihi;

                if ((blokBas - imlec).TotalMinutes >= gerekenDakika)
                    bosAraliklar.Add($"{imlec:HH:mm} - {blokBas:HH:mm}");

                if (blokBit > imlec)
                    imlec = blokBit;
            }

            if ((mesaiBitis - imlec).TotalMinutes >= gerekenDakika)
                bosAraliklar.Add($"{imlec:HH:mm} - {mesaiBitis:HH:mm}");

            return new
            {
                veterinerId = hekim.Id,
                hekim.AdSoyad,
                hekim.UzmanlikAlani,
                doluRandevuSayisi = doluBloklar.Count,
                musaitMi = bosAraliklar.Count > 0,
                uygunSaatAraliklari = bosAraliklar
            };
        }).ToList();

        return new
        {
            tarih = gun.ToString("yyyy-MM-dd"),
            istenenSureDakika = gerekenDakika,
            mesaiSaatleri = "09:00 - 18:00",
            hekimProgramlari
        };
    }

    [KlinikMcpAraci(
        "klinik_durum_panosu_getir",
        "Klinikteki toplam hasta sayısını, tür dağılımını, ortalama kiloları, gecikmiş/yaklaşan aşı sayısını ve hekim yoğunluğunu canlı raporlar.")]
    public async Task<object> KlinikDurumPanosuGetirAsync()
    {
        DateTime bugun = DateTime.Today;
        DateTime yarin = bugun.AddDays(1);
        DateTime ikiHaftaSonra = bugun.AddDays(14);

        int toplamHasta = await db.Hayvanlar.AsNoTracking().CountAsync();
        int gecikmisAsi = await db.Asilar.AsNoTracking()
            .CountAsync(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi < bugun);
        int yaklasanAsi = await db.Asilar.AsNoTracking()
            .CountAsync(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi >= bugun && a.SonrakiDozTarihi <= ikiHaftaSonra);
        int bugunkuRandevu = await db.Randevular.AsNoTracking()
            .CountAsync(r => r.Durum != RandevuDurumu.Reddedildi && r.RandevuTarihi >= bugun && r.RandevuTarihi < yarin);

        var hamTur = await db.Hayvanlar.AsNoTracking()
            .GroupBy(h => h.Tur)
            .Select(g => new
            {
                Tur = g.Key,
                Sayi = g.Count(),
                OrtKilo = g.Average(x => (double)x.Kilo)
            })
            .OrderByDescending(x => x.Sayi)
            .ToListAsync();

        var hekimYogunluk = await db.Veterinerler.AsNoTracking()
            .Where(v => v.AktifMi)
            .Select(v => new
            {
                v.Id,
                v.AdSoyad,
                v.UzmanlikAlani,
                AktifRandevu = db.Randevular.Count(r => r.VeterinerId == v.Id && r.Durum != RandevuDurumu.Reddedildi),
                Tamamlanan = db.Randevular.Count(r => r.VeterinerId == v.Id && r.Durum == RandevuDurumu.Tamamlandi)
            })
            .OrderByDescending(x => x.AktifRandevu)
            .ToListAsync();

        return new
        {
            raporZamani = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            ozet = new
            {
                toplamHasta,
                gecikmisAsiSayisi = gecikmisAsi,
                yaklasanAsiSayisi = yaklasanAsi,
                bugunkuRandevuSayisi = bugunkuRandevu
            },
            turDagilimi = hamTur.Select(t => new
            {
                t.Tur,
                hastaSayisi = t.Sayi,
                ortalamaKiloKg = Math.Round(t.OrtKilo, 2)
            }),
            hekimYogunluk
        };
    }
}