using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Entities;
using VeterinerKlinikSistemi.ViewModels;

namespace VeterinerKlinikSistemi.Services
{
    public sealed class KlinikYonetimServisi(
        VetKlinikDbContext db,
        UserManager<Kullanici> userManager) : IKlinikYonetimServisi
    {
        public async Task<KlinikYonetimIndexViewModel> OzetGetirAsync(CancellationToken ct = default)
        {
            var hizmetler = await db.Hizmetler
                .AsNoTracking()
                .OrderBy(h => h.HizmetAdi)
                .ToListAsync(ct);

            var veterinerler = await db.Veterinerler
                .AsNoTracking()
                .Include(v => v.Musaitlikler)
                .OrderByDescending(v => v.AktifMi)
                .ThenBy(v => v.AdSoyad)
                .ToListAsync(ct);

            var eslesmeListesi = await (from vh in db.VeterinerHizmetler.AsNoTracking()
                                        join h in db.Hizmetler.AsNoTracking() on vh.HizmetId equals h.Id
                                        orderby h.HizmetAdi
                                        select new { vh.VeterinerId, h.HizmetAdi })
                                       .ToListAsync(ct);

            var hizmetSozlugu = eslesmeListesi.ToLookup(x => x.VeterinerId, x => x.HizmetAdi);

            var hekimOzetleri = veterinerler
                .Select(v => new VeterinerOzetItem
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    AktifMi = v.AktifMi,
                    HizmetAdlari = hizmetSozlugu[v.Id].ToList(),
                    MusaitlikGunSayisi = v.Musaitlikler.Select(m => m.Gun).Distinct().Count()
                })
                .ToList();

            return new KlinikYonetimIndexViewModel
            {
                Hizmetler = hizmetler,
                Veterinerler = hekimOzetleri
            };
        }

        public async Task<HizmetFormViewModel?> HizmetFormGetirAsync(int id, CancellationToken ct = default)
        {
            return await db.Hizmetler
                .AsNoTracking()
                .Where(h => h.Id == id)
                .Select(h => new HizmetFormViewModel
                {
                    Id = h.Id,
                    HizmetAdi = h.HizmetAdi,
                    Aciklama = h.Aciklama,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret
                })
                .FirstOrDefaultAsync(ct);
        }

        public async Task<IslemSonucu> HizmetKaydetAsync(HizmetFormViewModel model, CancellationToken ct = default)
        {
            string temizAd = model.HizmetAdi!.Trim();
            string kucukAd = temizAd.ToLower();

            bool cakisanAd = await db.Hizmetler.AnyAsync(
                h => h.Id != model.Id && h.HizmetAdi.ToLower() == kucukAd, ct);

            if (cakisanAd)
                return IslemSonucu.Hata("Bu isimde bir hizmet zaten kayıtlı.");

            if (model.Id == 0)
            {
                db.Hizmetler.Add(new Hizmet
                {
                    KlinikId = await KlinikIdGetirVeyaOlusturAsync(ct),
                    HizmetAdi = temizAd,
                    Aciklama = model.Aciklama?.Trim(),
                    SureDakika = model.SureDakika,
                    Ucret = model.Ucret
                });
            }
            else
            {
                var mevcut = await db.Hizmetler.FindAsync([model.Id], ct);
                if (mevcut is null)
                    return IslemSonucu.Hata("Güncellenecek hizmet bulunamadı.");

                mevcut.HizmetAdi = temizAd;
                mevcut.Aciklama = model.Aciklama?.Trim();
                mevcut.SureDakika = model.SureDakika;
                mevcut.Ucret = model.Ucret;
            }

            await db.SaveChangesAsync(ct);
            return IslemSonucu.Tamam();
        }

        public async Task<IslemSonucu> HizmetSilAsync(int id, CancellationToken ct = default)
        {
            var hizmet = await db.Hizmetler.FindAsync([id], ct);
            if (hizmet is null)
                return IslemSonucu.Hata("Hizmet kaydı bulunamadı.");

            if (await db.Randevular.AnyAsync(r => r.HizmetId == id, ct))
                return IslemSonucu.Hata("Bu hizmete ait randevu kayıtları bulunduğu için silinemez.");

            var bagliHekimler = await db.VeterinerHizmetler
                .Where(vh => vh.HizmetId == id)
                .ToListAsync(ct);

            db.VeterinerHizmetler.RemoveRange(bagliHekimler);
            db.Hizmetler.Remove(hizmet);

            await db.SaveChangesAsync(ct);
            return IslemSonucu.Tamam();
        }

        public async Task<VeterinerFormViewModel?> VeterinerFormGetirAsync(int? id, CancellationToken ct = default)
        {
            var tumHizmetler = await db.Hizmetler
                .AsNoTracking()
                .OrderBy(h => h.HizmetAdi)
                .Select(h => new HizmetSecenekItem
                {
                    Id = h.Id,
                    HizmetAdi = h.HizmetAdi,
                    Ucret = h.Ucret
                })
                .ToListAsync(ct);

            if (id is null)
                return new VeterinerFormViewModel { TumHizmetler = tumHizmetler };

            var hekim = await db.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == id.Value, ct);

            if (hekim is null)
                return null;

            var seciliIdler = await db.VeterinerHizmetler
                .AsNoTracking()
                .Where(vh => vh.VeterinerId == hekim.Id)
                .Select(vh => vh.HizmetId)
                .ToListAsync(ct);

            return new VeterinerFormViewModel
            {
                Id = hekim.Id,
                AdSoyad = hekim.AdSoyad,
                UzmanlikAlani = hekim.UzmanlikAlani,
                AktifMi = hekim.AktifMi,
                SeciliHizmetIdler = seciliIdler,
                TumHizmetler = tumHizmetler
            };
        }

        public async Task<IslemSonucu> VeterinerKaydetAsync(VeterinerFormViewModel model, CancellationToken ct = default)
        {
            await using var islem = await db.Database.BeginTransactionAsync(ct);

            Veteriner hekim;

            if (model.Id == 0)
            {
                string temizMail = model.Email!.Trim();
                if (await userManager.FindByEmailAsync(temizMail) is not null)
                    return IslemSonucu.Hata("Bu e-posta adresi sistemde zaten kayıtlı.");

                var (ad, soyad) = IsimParcala(model.AdSoyad!);
                var kullanici = new Kullanici
                {
                    UserName = temizMail,
                    Email = temizMail,
                    Ad = ad,
                    Soyad = soyad,
                    EmailConfirmed = true
                };

                var olusturmaSonucu = await userManager.CreateAsync(kullanici, model.Sifre ?? "123");
                if (!olusturmaSonucu.Succeeded)
                    return IslemSonucu.Hata(string.Join(" ", olusturmaSonucu.Errors.Select(e => e.Description)));

                await userManager.AddToRoleAsync(kullanici, "Veteriner");

                hekim = new Veteriner
                {
                    KlinikId = await KlinikIdGetirVeyaOlusturAsync(ct),
                    UserId = kullanici.Id,
                    AdSoyad = model.AdSoyad!.Trim(),
                    UzmanlikAlani = model.UzmanlikAlani!.Trim(),
                    AktifMi = model.AktifMi
                };

                db.Veterinerler.Add(hekim);
                await db.SaveChangesAsync(ct);
            }
            else
            {
                var mevcut = await db.Veterinerler.FindAsync([model.Id], ct);
                if (mevcut is null)
                    return IslemSonucu.Hata("Veteriner kaydı bulunamadı.");

                mevcut.AdSoyad = model.AdSoyad!.Trim();
                mevcut.UzmanlikAlani = model.UzmanlikAlani!.Trim();
                mevcut.AktifMi = model.AktifMi;
                hekim = mevcut;
            }

            await HekimHizmetleriniEsitleAsync(hekim.Id, model.SeciliHizmetIdler, ct);
            await db.SaveChangesAsync(ct);
            await islem.CommitAsync(ct);

            return IslemSonucu.Tamam();
        }

        public async Task<bool> VeterinerDurumDegistirAsync(int id, CancellationToken ct = default)
        {
            var hekim = await db.Veterinerler.FindAsync([id], ct);
            if (hekim is null)
                return false;

            hekim.AktifMi = !hekim.AktifMi;
            await db.SaveChangesAsync(ct);
            return true;
        }

        public async Task<MusaitlikFormViewModel?> MusaitlikSayfasiGetirAsync(int veterinerId, CancellationToken ct = default)
        {
            var hekim = await db.Veterinerler
                .AsNoTracking()
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId, ct);

            if (hekim is null)
                return null;

            return new MusaitlikFormViewModel
            {
                VeterinerId = hekim.Id,
                VeterinerAdSoyad = hekim.AdSoyad,
                MevcutSaatler = hekim.Musaitlikler
                    .OrderBy(m => ((int)m.Gun + 6) % 7)
                    .ThenBy(m => m.BaslangicSaati)
                    .ToList()
            };
        }

        public async Task<IslemSonucu> MusaitlikEkleAsync(MusaitlikFormViewModel model, CancellationToken ct = default)
        {
            if (model.BitisSaati <= model.BaslangicSaati)
                return IslemSonucu.Hata("Bitiş saati başlangıç saatinden ileri olmalıdır.");

            bool aralikCakisiyor = await db.Musaitlikler.AnyAsync(m =>
                m.VeterinerId == model.VeterinerId &&
                m.Gun == model.Gun &&
                m.BaslangicSaati < model.BitisSaati &&
                model.BaslangicSaati < m.BitisSaati, ct);

            if (aralikCakisiyor)
                return IslemSonucu.Hata("Seçilen saat aralığı mevcut çalışma programıyla çakışıyor.");

            db.Musaitlikler.Add(new Musaitlik
            {
                VeterinerId = model.VeterinerId,
                Gun = model.Gun,
                BaslangicSaati = model.BaslangicSaati,
                BitisSaati = model.BitisSaati
            });

            await db.SaveChangesAsync(ct);
            return IslemSonucu.Tamam();
        }

        public async Task<int?> MusaitlikSilAsync(int musaitlikId, CancellationToken ct = default)
        {
            var kayit = await db.Musaitlikler.FindAsync([musaitlikId], ct);
            if (kayit is null)
                return null;

            int hekimId = kayit.VeterinerId;
            db.Musaitlikler.Remove(kayit);
            await db.SaveChangesAsync(ct);
            return hekimId;
        }

        private async Task HekimHizmetleriniEsitleAsync(int veterinerId, IEnumerable<int> seciliIdler, CancellationToken ct)
        {
            var hedefSet = seciliIdler.ToHashSet();
            var mevcutBaglantilar = await db.VeterinerHizmetler
                .Where(vh => vh.VeterinerId == veterinerId)
                .ToListAsync(ct);

            var mevcutSet = mevcutBaglantilar.Select(vh => vh.HizmetId).ToHashSet();

            var silinecekler = mevcutBaglantilar.Where(vh => !hedefSet.Contains(vh.HizmetId));
            db.VeterinerHizmetler.RemoveRange(silinecekler);

            foreach (int yeniHizmetId in hedefSet.Except(mevcutSet))
            {
                db.VeterinerHizmetler.Add(new VeterinerHizmet
                {
                    VeterinerId = veterinerId,
                    HizmetId = yeniHizmetId
                });
            }
        }

        private async Task<int> KlinikIdGetirVeyaOlusturAsync(CancellationToken ct)
        {
            int mevcutId = await db.Klinikler.Select(k => k.Id).FirstOrDefaultAsync(ct);
            if (mevcutId != 0)
                return mevcutId;

            var klinik = new Klinik
            {
                KlinikAdi = "Şefkat Vet Polikliniği",
                Adres = "Serdivan, Sakarya",
                Telefon = "0264 444 0 540"
            };

            db.Klinikler.Add(klinik);
            await db.SaveChangesAsync(ct);
            return klinik.Id;
        }

        private static (string Ad, string Soyad) IsimParcala(string adSoyad)
        {
            var parcalar = adSoyad.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parcalar.Length switch
            {
                0 => ("Veteriner", "Hekim"),
                1 => (parcalar[0], "Hekim"),
                _ => (string.Join(" ", parcalar[..^1]), parcalar[^1])
            };
        }
    }
}