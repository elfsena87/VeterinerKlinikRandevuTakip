using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Entities;
using VeterinerKlinikSistemi.ViewModels;

namespace VeterinerKlinikSistemi.Services
{
    public sealed class RandevuServisi(VetKlinikDbContext db) : IRandevuServisi
    {
        private readonly record struct DoluAralik(DateTime Baslangic, DateTime Bitis);

        public async Task<RandevuListeViewModel> RandevulariGetirAsync(
            OturumBaglami oturum,
            string filtre = "tumu",
            CancellationToken ct = default)
        {
            var kayitlar = await db.Randevular
                .AsNoTracking()
                .Include(r => r.Hayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .Where(RolFiltresiOlustur(oturum))
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync(ct);

            var sahipIdKumesi = kayitlar
                .Select(r => r.Hayvan?.SahipId)
                .Where(id => !string.IsNullOrEmpty(id))
                .ToHashSet();

            var sahipAdlari = await db.Users
                .AsNoTracking()
                .Where(u => sahipIdKumesi.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => $"{u.Ad} {u.Soyad}".Trim(), ct);

            Func<Randevu, bool> durumKriteri = filtre.ToLowerInvariant() switch
            {
                "bekliyor" => r => r.Durum == RandevuDurumu.Bekliyor,
                "onaylandi" => r => r.Durum == RandevuDurumu.Onaylandi,
                "tamamlandi" => r => r.Durum == RandevuDurumu.Tamamlandi,
                "iptal" => r => r.Durum == RandevuDurumu.Reddedildi,
                _ => _ => true
            };

            var satirlar = kayitlar
                .Where(durumKriteri)
                .Select(r => new RandevuSatirItem
                {
                    Id = r.Id,
                    HayvanAd = r.Hayvan?.Ad ?? "-",
                    HayvanTur = r.Hayvan?.Tur ?? string.Empty,
                    SahipAdSoyad = r.Hayvan is not null && sahipAdlari.TryGetValue(r.Hayvan.SahipId, out var ad)
                        ? ad
                        : "Kayıtlı Üye",
                    VeterinerAdSoyad = r.Veteriner?.AdSoyad ?? "-",
                    HizmetAdi = r.Hizmet?.HizmetAdi ?? "-",
                    RandevuTarihi = r.RandevuTarihi,
                    BitisTarihi = r.BitisTarihi,
                    SureDakika = r.SureDakika,
                    ToplamUcret = r.ToplamUcret,
                    Durum = r.Durum,
                    Sikayet = r.Sikayet,
                    MuayeneNotu = r.MuayeneNotu
                })
                .ToList();

            return new RandevuListeViewModel
            {
                KullaniciRolu = oturum.RolAdi,
                SeciliFiltre = filtre,
                Randevular = satirlar
            };
        }

        public async Task<RandevuOlusturViewModel> OlusturFormHazirlaAsync(
            string sahipId,
            int? hizmetId = null,
            int? veterinerId = null,
            DateTime? tarih = null,
            CancellationToken ct = default)
        {
            var hayvanlar = await db.Hayvanlar
                .AsNoTracking()
                .Where(h => h.SahipId == sahipId)
                .OrderBy(h => h.Ad)
                .Select(h => new HayvanSecenekItem(h.Id, h.Ad, h.Tur, h.Irk))
                .ToListAsync(ct);

            var hizmetler = await db.Hizmetler
                .AsNoTracking()
                .OrderBy(h => h.HizmetAdi)
                .Select(h => new HizmetKartItem(h.Id, h.HizmetAdi, h.Aciklama, h.SureDakika, h.Ucret))
                .ToListAsync(ct);

            int seciliHizmetId = hizmetId is > 0 && hizmetler.Any(h => h.Id == hizmetId.Value)
                ? hizmetId.Value
                : hizmetler.FirstOrDefault()?.Id ?? 0;

            var uygunHekimler = seciliHizmetId > 0
                ? await HizmeteGoreVeterinerleriGetirAsync(seciliHizmetId, ct)
                : [];

            int seciliVetId = veterinerId is > 0 && uygunHekimler.Any(v => v.Id == veterinerId.Value)
                ? veterinerId.Value
                : uygunHekimler.FirstOrDefault()?.Id ?? 0;

            DateTime seciliTarih = tarih?.Date >= DateTime.Today
                ? tarih.Value.Date
                : DateTime.Today.AddDays(1);

            var bosSlotlar = seciliHizmetId > 0 && seciliVetId > 0
                ? await BosSlotlariHesaplaAsync(new SlotSorgusu(seciliVetId, seciliHizmetId, seciliTarih), ct)
                : [];

            return new RandevuOlusturViewModel
            {
                HayvanId = hayvanlar.FirstOrDefault()?.Id ?? 0,
                HizmetId = seciliHizmetId,
                VeterinerId = seciliVetId,
                Tarih = seciliTarih,
                Hayvanlar = hayvanlar,
                Hizmetler = hizmetler,
                UygunVeterinerler = uygunHekimler,
                BosSlotlar = bosSlotlar
            };
        }

        public async Task<IReadOnlyList<VeterinerSecenekItem>> HizmeteGoreVeterinerleriGetirAsync(
            int hizmetId,
            CancellationToken ct = default)
        {
            return await db.VeterinerHizmetler
                .AsNoTracking()
                .Where(vh => vh.HizmetId == hizmetId && vh.Veteriner != null && vh.Veteriner.AktifMi)
                .OrderBy(vh => vh.Veteriner!.AdSoyad)
                .Select(vh => new VeterinerSecenekItem(
                    vh.Veteriner!.Id,
                    vh.Veteriner.AdSoyad,
                    vh.Veteriner.UzmanlikAlani))
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<MusaitSlotItem>> BosSlotlariHesaplaAsync(
            SlotSorgusu sorgu,
            CancellationToken ct = default)
        {
            if (sorgu.Tarih.Date < DateTime.Today)
                return [];

            int? sureDakika = await db.Hizmetler
                .AsNoTracking()
                .Where(h => h.Id == sorgu.HizmetId && h.SureDakika > 0)
                .Select(h => (int?)h.SureDakika)
                .FirstOrDefaultAsync(ct);

            if (sureDakika is null)
                return [];

            bool yetkiliHekim = await db.VeterinerHizmetler
                .AsNoTracking()
                .AnyAsync(vh => vh.VeterinerId == sorgu.VeterinerId
                                && vh.HizmetId == sorgu.HizmetId
                                && vh.Veteriner != null
                                && vh.Veteriner.AktifMi, ct);

            if (!yetkiliHekim)
                return [];

            var vardiyalar = await db.Musaitlikler
                .AsNoTracking()
                .Where(m => m.VeterinerId == sorgu.VeterinerId && m.Gun == sorgu.Tarih.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati)
                .ToListAsync(ct);

            if (vardiyalar.Count == 0)
                return [];

            DateTime gunBas = sorgu.Tarih.Date;
            DateTime gunBit = gunBas.AddDays(1);

            var doluAraliklar = await db.Randevular
                .AsNoTracking()
                .Where(r => r.VeterinerId == sorgu.VeterinerId
                            && r.Durum != RandevuDurumu.Reddedildi
                            && r.RandevuTarihi < gunBit
                            && r.BitisTarihi > gunBas)
                .Select(r => new DoluAralik(r.RandevuTarihi, r.BitisTarihi))
                .ToListAsync(ct);

            var periyot = TimeSpan.FromMinutes(sureDakika.Value);
            DateTime minimumBaslangic = DateTime.Now.AddMinutes(15);

            return vardiyalar
                .SelectMany(v => VardiyaSlotlariUret(v.BaslangicSaati, v.BitisSaati, periyot))
                .Where(slot =>
                {
                    DateTime adayBas = gunBas.Add(slot.Baslangic);
                    DateTime adayBit = gunBas.Add(slot.Bitis);
                    return adayBas > minimumBaslangic
                           && !doluAraliklar.Any(d => AraliklarKesisiyorMu(adayBas, adayBit, d.Baslangic, d.Bitis));
                })
                .ToList();
        }

        public async Task<IReadOnlyList<HekimGunlukMusaitlikBilgisi>> GunlukHekimMusaitlikleriniGetirAsync(
            DateTime tarih,
            int? hizmetId = null,
            string? uzmanlikFiltresi = null,
            int? sureDakika = null,
            CancellationToken ct = default)
        {
            DateTime gun = tarih.Date;
            if (gun < DateTime.Today)
                return [];

            int periyotDakika = 30;
            if (hizmetId is > 0)
            {
                int? hizmetSuresi = await db.Hizmetler
                    .AsNoTracking()
                    .Where(h => h.Id == hizmetId.Value && h.SureDakika > 0)
                    .Select(h => (int?)h.SureDakika)
                    .FirstOrDefaultAsync(ct);

                if (hizmetSuresi is null)
                    return [];

                periyotDakika = hizmetSuresi.Value;
            }
            else if (sureDakika is > 0)
            {
                periyotDakika = Math.Clamp(sureDakika.Value, 10, 260);
            }

            IQueryable<Veteriner> hekimSorgu = db.Veterinerler
                .AsNoTracking()
                .Where(v => v.AktifMi);

            if (hizmetId is > 0)
                hekimSorgu = hekimSorgu.Where(v => v.VeterinerHizmetleri.Any(vh => vh.HizmetId == hizmetId.Value));

            if (!string.IsNullOrWhiteSpace(uzmanlikFiltresi))
            {
                string uzmanlik = uzmanlikFiltresi.Trim();
                hekimSorgu = hekimSorgu.Where(v => v.UzmanlikAlani.Contains(uzmanlik));
            }

            var hekimler = await hekimSorgu
                .OrderBy(v => v.AdSoyad)
                .Select(v => new { v.Id, v.AdSoyad, v.UzmanlikAlani })
                .ToListAsync(ct);

            if (hekimler.Count == 0)
                return [];

            int[] hekimIdleri = [.. hekimler.Select(h => h.Id)];
            DateTime gunBit = gun.AddDays(1);

            var vardiyalar = await db.Musaitlikler
                .AsNoTracking()
                .Where(m => hekimIdleri.Contains(m.VeterinerId) && m.Gun == gun.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati)
                .ToListAsync(ct);

            var doluRandevular = await db.Randevular
                .AsNoTracking()
                .Where(r => hekimIdleri.Contains(r.VeterinerId)
                            && r.Durum != RandevuDurumu.Reddedildi
                            && r.RandevuTarihi < gunBit
                            && r.BitisTarihi > gun)
                .Select(r => new { r.VeterinerId, r.RandevuTarihi, r.BitisTarihi })
                .ToListAsync(ct);

            var periyot = TimeSpan.FromMinutes(periyotDakika);
            DateTime minimumBaslangic = DateTime.Now.AddMinutes(15);

            return hekimler.Select(hekim =>
            {
                var hekimVardiyalari = vardiyalar
                    .Where(v => v.VeterinerId == hekim.Id)
                    .ToList();

                var hekimDolu = doluRandevular
                    .Where(r => r.VeterinerId == hekim.Id)
                    .ToList();

                var uygunSlotlar = hekimVardiyalari
                    .SelectMany(v => VardiyaSlotlariUret(v.BaslangicSaati, v.BitisSaati, periyot))
                    .Where(slot =>
                    {
                        DateTime adayBas = gun.Add(slot.Baslangic);
                        DateTime adayBit = gun.Add(slot.Bitis);
                        return adayBas > minimumBaslangic
                               && !hekimDolu.Any(d => AraliklarKesisiyorMu(adayBas, adayBit, d.RandevuTarihi, d.BitisTarihi));
                    })
                    .Select(s => $"{s.Baslangic:hh\\:mm} - {s.Bitis:hh\\:mm}")
                    .ToList();

                var vardiyaEtiketleri = hekimVardiyalari
                    .Select(v => $"{v.BaslangicSaati:hh\\:mm} - {v.BitisSaati:hh\\:mm}")
                    .ToList();

                return new HekimGunlukMusaitlikBilgisi(
                    hekim.Id,
                    hekim.AdSoyad,
                    hekim.UzmanlikAlani,
                    vardiyaEtiketleri,
                    hekimDolu.Count,
                    uygunSlotlar.Count > 0,
                    uygunSlotlar);
            }).ToList();
        }

        public async Task<IslemSonucu> RandevuOlusturAsync(
            string sahipId,
            RandevuOlusturViewModel model,
            CancellationToken ct = default)
        {
            if (!TimeSpan.TryParse(model.SecilenSaat, out var baslangicSaati))
                return IslemSonucu.Hata("Geçersiz randevu saati seçildi.");

            var sonuc = await OrtakRandevuOlusturAsync(
                new OturumBaglami(sahipId, AdminMi: false, VeterinerMi: false),
                new OrtakRandevuTalebi(
                    model.HayvanId,
                    model.VeterinerId,
                    model.HizmetId,
                    model.Tarih,
                    baslangicSaati,
                    model.Sikayet),
                ct);

            return sonuc.Basarili ? IslemSonucu.Tamam() : IslemSonucu.Hata(sonuc.Mesaj);
        }

        public async Task<OrtakRandevuSonucu> OrtakRandevuOlusturAsync(
            OturumBaglami oturum,
            OrtakRandevuTalebi talep,
            CancellationToken ct = default)
        {
            var hayvan = await db.Hayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == talep.HayvanId, ct);

            if (hayvan is null)
                return new OrtakRandevuSonucu(false, "Belirtilen ID numarasına sahip evcil hayvan bulunamadı.");

            if (!oturum.AdminMi && !oturum.VeterinerMi && hayvan.SahipId != oturum.KullaniciId)
                return new OrtakRandevuSonucu(false, "Yetki hatası: Yalnızca kendi hesabınıza kayıtlı evcil hayvanlar için randevu oluşturabilirsiniz.");

            var veteriner = await db.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == talep.VeterinerId && v.AktifMi, ct);

            if (veteriner is null)
                return new OrtakRandevuSonucu(false, "Seçilen veteriner hekim bulunamadı veya şu anda aktif değil.");

            var hizmet = await db.Hizmetler
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == talep.HizmetId && h.SureDakika > 0, ct);

            if (hizmet is null)
                return new OrtakRandevuSonucu(false, "Seçilen hizmet kaydı bulunamadı.");

            bool hizmetYetkisiVar = await db.VeterinerHizmetler
                .AsNoTracking()
                .AnyAsync(vh => vh.VeterinerId == talep.VeterinerId && vh.HizmetId == talep.HizmetId, ct);

            if (!hizmetYetkisiVar)
                return new OrtakRandevuSonucu(false, $"Hizmet uyumsuzluğu: {veteriner.AdSoyad} '{hizmet.HizmetAdi}' hizmetini vermemektedir.");

            DateTime baslangic = talep.Tarih.Date.Add(talep.BaslangicSaati);
            DateTime bitis = baslangic.AddMinutes(hizmet.SureDakika);

            if (baslangic <= DateTime.Now.AddMinutes(15))
                return new OrtakRandevuSonucu(false, "Geçmiş bir tarihe veya en az 15 dakika sonrasından daha yakın bir saate randevu oluşturulamaz.");

            var gunVardiyalari = await db.Musaitlikler
                .AsNoTracking()
                .Where(m => m.VeterinerId == talep.VeterinerId && m.Gun == talep.Tarih.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati)
                .ToListAsync(ct);

            if (gunVardiyalari.Count == 0)
                return new OrtakRandevuSonucu(false, $"Çalışma takvimi uyumsuzluğu: {veteriner.AdSoyad}, {talep.Tarih:yyyy-MM-dd} tarihinde ({talep.Tarih.DayOfWeek}) çalışmamaktadır.");

            TimeSpan bitisSaati = bitis.TimeOfDay == TimeSpan.Zero ? TimeSpan.FromHours(24) : bitis.TimeOfDay;
            bool vardiyaIcindeMi = gunVardiyalari.Any(v =>
                talep.BaslangicSaati >= v.BaslangicSaati && bitisSaati <= v.BitisSaati);

            if (!vardiyaIcindeMi)
            {
                string tanimliSaatler = string.Join(", ", gunVardiyalari.Select(v => $"{v.BaslangicSaati:hh\\:mm}-{v.BitisSaati:hh\\:mm}"));
                return new OrtakRandevuSonucu(
                    false,
                    $"Mesai dışı talep: Seçilen {baslangic:HH:mm}-{bitis:HH:mm} aralığı ({hizmet.SureDakika} dk), hekimin tanımlı çalışma saatleri ({tanimliSaatler}) dışındadır.");
            }

            var cakisanRandevu = await db.Randevular
                .AsNoTracking()
                .Where(r => r.VeterinerId == talep.VeterinerId
                            && r.Durum != RandevuDurumu.Reddedildi
                            && baslangic < r.BitisTarihi
                            && r.RandevuTarihi < bitis)
                .OrderBy(r => r.RandevuTarihi)
                .FirstOrDefaultAsync(ct);

            if (cakisanRandevu is not null)
            {
                return new OrtakRandevuSonucu(
                    false,
                    $"Randevu çakışması: {veteriner.AdSoyad} için {cakisanRandevu.RandevuTarihi:HH:mm} - {cakisanRandevu.BitisTarihi:HH:mm} saatleri arasında mevcut bir randevu bulunuyor ({hizmet.HizmetAdi} süresi: {hizmet.SureDakika} dk).");
            }

            var yeniRandevu = new Randevu
            {
                HayvanId = talep.HayvanId,
                VeterinerId = talep.VeterinerId,
                HizmetId = talep.HizmetId,
                RandevuTarihi = baslangic,
                BitisTarihi = bitis,
                SureDakika = hizmet.SureDakika,
                ToplamUcret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                Sikayet = talep.Sikayet?.Trim()
            };

            db.Randevular.Add(yeniRandevu);
            await db.SaveChangesAsync(ct);

            return new OrtakRandevuSonucu(
                true,
                $"Randevu '{RandevuDurumu.Bekliyor}' durumunda başarıyla oluşturuldu.",
                yeniRandevu.Id,
                hayvan.Ad,
                veteriner.AdSoyad,
                hizmet.HizmetAdi,
                baslangic,
                bitis,
                hizmet.Ucret,
                RandevuDurumu.Bekliyor.ToString());
        }

        public async Task<IslemSonucu> DurumGuncelleAsync(
            OturumBaglami oturum,
            DurumDegisiklikTalebi talep,
            CancellationToken ct = default)
        {
            var randevu = await db.Randevular
                .Include(r => r.Hayvan)
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == talep.RandevuId, ct);

            if (randevu is null)
                return IslemSonucu.Hata("Randevu kaydı bulunamadı.");

            switch (oturum.AdminMi, oturum.VeterinerMi)
            {
                case (false, false):
                    if (randevu.Hayvan?.SahipId != oturum.KullaniciId)
                        return IslemSonucu.Hata("Bu randevu üzerinde işlem yetkiniz yok.");

                    if (talep.YeniDurum != RandevuDurumu.Reddedildi || randevu.Durum != RandevuDurumu.Bekliyor)
                        return IslemSonucu.Hata("Yalnızca onay bekleyen randevularınızı iptal edebilirsiniz.");

                    randevu.Durum = RandevuDurumu.Reddedildi;
                    randevu.MuayeneNotu = "Hasta sahibi tarafından iptal edildi.";
                    break;

                case (false, true) when randevu.Veteriner?.UserId != oturum.KullaniciId:
                    return IslemSonucu.Hata("Yalnızca size atanan randevuları yönetebilirsiniz.");

                default:
                    randevu.Durum = talep.YeniDurum;
                    if (!string.IsNullOrWhiteSpace(talep.MuayeneNotu))
                        randevu.MuayeneNotu = talep.MuayeneNotu.Trim();
                    break;
            }

            await db.SaveChangesAsync(ct);
            return IslemSonucu.Tamam();
        }

        private static Expression<Func<Randevu, bool>> RolFiltresiOlustur(OturumBaglami oturum) =>
            (oturum.AdminMi, oturum.VeterinerMi) switch
            {
                (true, _) => _ => true,
                (false, true) => r => r.Veteriner != null && r.Veteriner.UserId == oturum.KullaniciId,
                _ => r => r.Hayvan != null && r.Hayvan.SahipId == oturum.KullaniciId
            };

        private static IEnumerable<MusaitSlotItem> VardiyaSlotlariUret(
            TimeSpan vardiyaBas,
            TimeSpan vardiyaBit,
            TimeSpan periyot)
        {
            for (var imlec = vardiyaBas; imlec + periyot <= vardiyaBit; imlec += periyot)
                yield return new MusaitSlotItem(imlec, imlec + periyot);
        }

        private static bool AraliklarKesisiyorMu(DateTime a1, DateTime a2, DateTime b1, DateTime b2) =>
            a1 < b2 && b1 < a2;
    }
}