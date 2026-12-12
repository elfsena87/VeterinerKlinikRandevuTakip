using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Services;
using VeterinerKlinikSistemi.ViewModels;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class YonetimController(IKlinikYonetimServisi yonetimServisi) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ozet = await yonetimServisi.OzetGetirAsync();
            return View(ozet);
        }

        [HttpGet]
        public IActionResult HizmetEkle()
        {
            return View("HizmetForm", new HizmetFormViewModel());
        }

        [HttpGet]
        public async Task<IActionResult> HizmetDuzenle(int id)
        {
            var model = await yonetimServisi.HizmetFormGetirAsync(id);
            if (model == null)
                return NotFound();

            return View("HizmetForm", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetKaydet(HizmetFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View("HizmetForm", model);

            var (basarili, hata) = await yonetimServisi.HizmetKaydetAsync(model);
            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hata!);
                return View("HizmetForm", model);
            }

            TempData["Mesaj"] = "Hizmet bilgileri kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetSil(int id)
        {
            var (basarili, hata) = await yonetimServisi.HizmetSilAsync(id);
            if (!basarili)
                TempData["Hata"] = hata;
            else
                TempData["Mesaj"] = "Hizmet silindi.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> VeterinerEkle()
        {
            var model = await yonetimServisi.VeterinerFormGetirAsync(null);
            return View("VeterinerForm", model);
        }

        [HttpGet]
        public async Task<IActionResult> VeterinerDuzenle(int id)
        {
            var model = await yonetimServisi.VeterinerFormGetirAsync(id);
            if (model == null)
                return NotFound();

            return View("VeterinerForm", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerKaydet(VeterinerFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var doluForm = await yonetimServisi.VeterinerFormGetirAsync(model.Id == 0 ? null : model.Id);
                model.TumHizmetler = doluForm?.TumHizmetler ?? [];
                return View("VeterinerForm", model);
            }

            var (basarili, hata) = await yonetimServisi.VeterinerKaydetAsync(model);
            if (!basarili)
            {
                ModelState.AddModelError(string.Empty, hata!);
                var doluForm = await yonetimServisi.VeterinerFormGetirAsync(model.Id == 0 ? null : model.Id);
                model.TumHizmetler = doluForm?.TumHizmetler ?? [];
                return View("VeterinerForm", model);
            }

            TempData["Mesaj"] = "Veteriner hekim kaydı güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerDurumDegistir(int id)
        {
            await yonetimServisi.VeterinerDurumDegistirAsync(id);
            TempData["Mesaj"] = "Hekim çalışma durumu güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Musaitlik(int id)
        {
            var model = await yonetimServisi.MusaitlikSayfasiGetirAsync(id);
            if (model == null)
                return NotFound();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikEkle(MusaitlikFormViewModel model)
        {
            var (basarili, hata) = await yonetimServisi.MusaitlikEkleAsync(model);
            if (!basarili)
                TempData["Hata"] = hata;
            else
                TempData["Mesaj"] = "Çalışma saati eklendi.";

            return RedirectToAction(nameof(Musaitlik), new { id = model.VeterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikSil(int id)
        {
            int? vetId = await yonetimServisi.MusaitlikSilAsync(id);
            if (vetId == null)
                return NotFound();

            TempData["Mesaj"] = "Çalışma saati kaldırıldı.";
            return RedirectToAction(nameof(Musaitlik), new { id = vetId.Value });
        }
    }
}