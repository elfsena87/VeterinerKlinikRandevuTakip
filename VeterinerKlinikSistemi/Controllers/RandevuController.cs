using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Entities;
using VeterinerKlinikSistemi.Services;
using VeterinerKlinikSistemi.ViewModels;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize]
    public sealed class RandevuController(
        IRandevuServisi randevuServisi,
        UserManager<Kullanici> userManager) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index(string filtre = "tumu", CancellationToken ct = default)
        {
            var model = await randevuServisi.RandevulariGetirAsync(OturumGetir(), filtre, ct);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Olustur(
            int? hizmetId = null,
            int? veterinerId = null,
            DateTime? tarih = null,
            CancellationToken ct = default)
        {
            string sahipId = userManager.GetUserId(User)!;
            var model = await randevuServisi.OlusturFormHazirlaAsync(sahipId, hizmetId, veterinerId, tarih, ct);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> HekimVeSlotGetir(
            int hizmetId,
            int? veterinerId,
            DateTime tarih,
            CancellationToken ct = default)
        {
            var veterinerler = await randevuServisi.HizmeteGoreVeterinerleriGetirAsync(hizmetId, ct);
            int seciliVetId = veterinerId is > 0 && veterinerler.Any(v => v.Id == veterinerId.Value)
                ? veterinerId.Value
                : veterinerler.FirstOrDefault()?.Id ?? 0;

            var slotlar = seciliVetId > 0
                ? await randevuServisi.BosSlotlariHesaplaAsync(new SlotSorgusu(seciliVetId, hizmetId, tarih), ct)
                : [];

            return Json(new
            {
                veterinerler = veterinerler.Select(v => new
                {
                    id = v.Id,
                    adSoyad = v.AdSoyad,
                    uzmanlikAlani = v.UzmanlikAlani
                }),
                seciliVeterinerId = seciliVetId,
                slotlar = slotlar.Select(s => new
                {
                    deger = s.Deger,
                    etiket = s.Etiket
                })
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur(RandevuOlusturViewModel model, CancellationToken ct = default)
        {
            string sahipId = userManager.GetUserId(User)!;

            if (!ModelState.IsValid)
            {
                var doluModel = await FormSecenekleriniTazeleAsync(sahipId, model, ct);
                return View(doluModel);
            }

            var sonuc = await randevuServisi.RandevuOlusturAsync(sahipId, model, ct);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
                var doluModel = await FormSecenekleriniTazeleAsync(sahipId, model, ct);
                return View(doluModel);
            }

            TempData["Mesaj"] = "Randevu talebiniz oluşturuldu. Hekim onayı sonrasında takviminizde aktifleşecektir.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DurumDegistir(
            int id,
            RandevuDurumu yeniDurum,
            string? muayeneNotu = null,
            string filtre = "tumu",
            CancellationToken ct = default)
        {
            var talep = new DurumDegisiklikTalebi(id, yeniDurum, muayeneNotu);
            var sonuc = await randevuServisi.DurumGuncelleAsync(OturumGetir(), talep, ct);

            if (sonuc.Basarili)
                TempData["Mesaj"] = "Randevu durumu güncellendi.";
            else
                TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction(nameof(Index), new { filtre });
        }

        private OturumBaglami OturumGetir() => new(
            userManager.GetUserId(User) ?? string.Empty,
            User.IsInRole("Admin"),
            User.IsInRole("Veteriner"));

        private async Task<RandevuOlusturViewModel> FormSecenekleriniTazeleAsync(
            string sahipId,
            RandevuOlusturViewModel mevcut,
            CancellationToken ct)
        {
            var taze = await randevuServisi.OlusturFormHazirlaAsync(
                sahipId, mevcut.HizmetId, mevcut.VeterinerId, mevcut.Tarih, ct);

            taze.HayvanId = mevcut.HayvanId;
            taze.SecilenSaat = mevcut.SecilenSaat;
            taze.Sikayet = mevcut.Sikayet;
            return taze;
        }
    }
}