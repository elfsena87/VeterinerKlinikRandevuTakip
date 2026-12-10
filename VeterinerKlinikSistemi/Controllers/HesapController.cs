using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Entities;
using VeterinerKlinikSistemi.ViewModels;

namespace VeterinerKlinikSistemi.Controllers
{
    public class HesapController : Controller
    {
        private readonly UserManager<Kullanici> _userManager;
        private readonly SignInManager<Kullanici> _signInManager;

        public HesapController(UserManager<Kullanici> userManager, SignInManager<Kullanici> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        public IActionResult Giris()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Giris(GirisViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var sonuc = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, false);
            if (sonuc.Succeeded)
                return RedirectToAction("Index", "Home");

            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            return View(model);
        }

        [HttpGet]
        public IActionResult KayitOl()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KayitOl(KayitOlViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var yeniUye = new Kullanici
            {
                UserName = model.Email,
                Email = model.Email,
                Ad = model.Ad,
                Soyad = model.Soyad
            };

            var sonuc = await _userManager.CreateAsync(yeniUye, model.Password);
            if (sonuc.Succeeded)
            {
                await _userManager.AddToRoleAsync(yeniUye, "Uye");
                await _signInManager.SignInAsync(yeniUye, false);
                return RedirectToAction("Index", "Home");
            }

            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError("", hata.Description);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult ErisimYok()
        {
            return Content("Bu sayfaya erişim yetkiniz bulunmamaktadır.");
        }
    }
}