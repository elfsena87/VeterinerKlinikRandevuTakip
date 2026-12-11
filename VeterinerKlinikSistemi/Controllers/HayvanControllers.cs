using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Services;
using VeterinerKlinikSistemi.ViewModels;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize]
    public class HayvanController(IHayvanServisi hayvanServisi) : Controller
    {
        private string AktifKullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        private bool PersonelMi => User.IsInRole("Admin") || User.IsInRole("Veteriner");

        [HttpGet]
        public async Task<IActionResult> Index(string? arama)
        {
            ViewBag.Arama = arama;
            var hastalar = await hayvanServisi.ListeleAsync(AktifKullaniciId, PersonelMi, arama);
            return View(hastalar);
        }

        [HttpGet]
        public IActionResult Ekle()
        {
            return View(new HayvanFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(HayvanFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var (basarili, hata) = await hayvanServisi.OlusturAsync(model, AktifKullaniciId);
            if (!basarili)
            {
                ModelState.AddModelError(nameof(model.Fotograf), hata!);
                return View(model);
            }

            TempData["Mesaj"] = $"{model.Ad} hasta kayıtlarına eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var model = await hayvanServisi.FormIcinGetirAsync(id, AktifKullaniciId, PersonelMi);
            if (model == null)
                return RedirectToAction("ErisimYok", "Hesap");

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, HayvanFormViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            var (basarili, hata) = await hayvanServisi.GuncelleAsync(model, AktifKullaniciId, PersonelMi);
            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hata!);
                return View(model);
            }

            TempData["Mesaj"] = $"{model.Ad} bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            bool silindi = await hayvanServisi.SilAsync(id, AktifKullaniciId, PersonelMi);
            if (!silindi)
                return RedirectToAction("ErisimYok", "Hesap");

            TempData["Mesaj"] = "Hasta kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}