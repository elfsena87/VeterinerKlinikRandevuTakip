using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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

            string temizEmail = model.Email.Trim();
            string normTr = temizEmail.ToUpper(CultureInfo.GetCultureInfo("tr-TR"));
            string normInv = temizEmail.ToUpperInvariant();

            var kullanici = await _userManager.FindByEmailAsync(temizEmail)
                ?? await _userManager.Users.FirstOrDefaultAsync(u =>
                    u.NormalizedEmail == normTr || u.NormalizedEmail == normInv);

            if (kullanici?.UserName is not null)
            {
                var sonuc = await _signInManager.PasswordSignInAsync(
                    kullanici.UserName,
                    model.Password,
                    model.RememberMe,
                    lockoutOnFailure: false);

                if (sonuc.Succeeded)
                    return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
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

            string temizEmail = model.Email.Trim();

            var yeniUye = new Kullanici
            {
                UserName = temizEmail,
                Email = temizEmail,
                Ad = model.Ad.Trim(),
                Soyad = model.Soyad.Trim()
            };

            var sonuc = await _userManager.CreateAsync(yeniUye, model.Password);
            if (sonuc.Succeeded)
            {
                await _userManager.AddToRoleAsync(yeniUye, "Uye");
                await _signInManager.SignInAsync(yeniUye, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }

            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);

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