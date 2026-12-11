using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Entities;
using VeterinerKlinikSistemi.ViewModels;

namespace VeterinerKlinikSistemi.Services
{
    public class HayvanServisi(VetKlinikDbContext db, IWebHostEnvironment env) : IHayvanServisi
    {
        private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];
        private const long MaksimumDosyaBoyutu = 5 * 1024 * 1024; // 5 MB

        public async Task<List<HayvanKartViewModel>> ListeleAsync(string kullaniciId, bool personelMi, string? arama)
        {
            var sorgu = from h in db.Hayvanlar.AsNoTracking()
                        join u in db.Users.AsNoTracking() on h.SahipId equals u.Id
                        where personelMi || h.SahipId == kullaniciId
                        select new HayvanKartViewModel
                        {
                            Id = h.Id,
                            Ad = h.Ad,
                            Tur = h.Tur,
                            Irk = h.Irk,
                            DogumTarihi = h.DogumTarihi,
                            Kilo = h.Kilo,
                            FotoUrl = h.FotoUrl,
                            SahipAdSoyad = u.Ad + " " + u.Soyad
                        };

            if (!string.IsNullOrWhiteSpace(arama))
            {
                string terim = arama.Trim().ToLower();
                sorgu = sorgu.Where(x =>
                    x.Ad.ToLower().Contains(terim) ||
                    x.Tur.ToLower().Contains(terim) ||
                    x.Irk.ToLower().Contains(terim) ||
                    (personelMi && x.SahipAdSoyad.ToLower().Contains(terim)));
            }

            return await sorgu.OrderByDescending(x => x.Id).ToListAsync();
        }

        public async Task<HayvanFormViewModel?> FormIcinGetirAsync(int id, string kullaniciId, bool personelMi)
        {
            var hayvan = await db.Hayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
            if (hayvan == null || (!personelMi && hayvan.SahipId != kullaniciId))
                return null;

            return new HayvanFormViewModel
            {
                Id = hayvan.Id,
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                DogumTarihi = hayvan.DogumTarihi,
                Kilo = hayvan.Kilo,
                MevcutFotoUrl = hayvan.FotoUrl
            };
        }

        public async Task<(bool Basarili, string? HataMesaji)> OlusturAsync(HayvanFormViewModel model, string sahipId)
        {
            var (fotoYolu, hata) = await FotografIsleAsync(model.Fotograf);
            if (hata != null)
                return (false, hata);

            var yeniKayit = new Hayvan
            {
                SahipId = sahipId,
                Ad = model.Ad.Trim(),
                Tur = model.Tur.Trim(),
                Irk = model.Irk.Trim(),
                DogumTarihi = model.DogumTarihi,
                Kilo = model.Kilo,
                FotoUrl = fotoYolu
            };

            db.Hayvanlar.Add(yeniKayit);
            await db.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool Basarili, string? HataMesaji)> GuncelleAsync(HayvanFormViewModel model, string kullaniciId, bool personelMi)
        {
            var mevcut = await db.Hayvanlar.FirstOrDefaultAsync(h => h.Id == model.Id);
            if (mevcut == null || (!personelMi && mevcut.SahipId != kullaniciId))
                return (false, "Kayıt bulunamadı veya bu işlem için yetkiniz yok.");

            if (model.Fotograf != null)
            {
                var (yeniYol, hata) = await FotografIsleAsync(model.Fotograf);
                if (hata != null)
                    return (false, hata);

                EskiFotografiSil(mevcut.FotoUrl);
                mevcut.FotoUrl = yeniYol;
            }

            mevcut.Ad = model.Ad.Trim();
            mevcut.Tur = model.Tur.Trim();
            mevcut.Irk = model.Irk.Trim();
            mevcut.DogumTarihi = model.DogumTarihi;
            mevcut.Kilo = model.Kilo;

            await db.SaveChangesAsync();
            return (true, null);
        }

        public async Task<bool> SilAsync(int id, string kullaniciId, bool personelMi)
        {
            var mevcut = await db.Hayvanlar.FirstOrDefaultAsync(h => h.Id == id);
            if (mevcut == null || (!personelMi && mevcut.SahipId != kullaniciId))
                return false;

            EskiFotografiSil(mevcut.FotoUrl);
            db.Hayvanlar.Remove(mevcut);
            await db.SaveChangesAsync();
            return true;
        }

        private async Task<(string? Yol, string? Hata)> FotografIsleAsync(IFormFile? dosya)
        {
            if (dosya == null || dosya.Length == 0)
                return (null, null);

            if (dosya.Length > MaksimumDosyaBoyutu)
                return (null, "Fotoğraf boyutu en fazla 5 MB olabilir.");

            string uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                return (null, "Yalnızca JPG, PNG veya WEBP formatında görsel yüklenebilir.");

            string hedefKlasor = Path.Combine(env.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(hedefKlasor);

            string dosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
            string tamYol = Path.Combine(hedefKlasor, dosyaAdi);

            await using var akis = new FileStream(tamYol, FileMode.Create);
            await dosya.CopyToAsync(akis);

            return ($"/uploads/hayvanlar/{dosyaAdi}", null);
        }

        private void EskiFotografiSil(string? fotoUrl)
        {
            if (string.IsNullOrWhiteSpace(fotoUrl))
                return;

            string goreliYol = fotoUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            string fizikselYol = Path.Combine(env.WebRootPath, goreliYol);

            if (File.Exists(fizikselYol))
                File.Delete(fizikselYol);
        }
    }
}