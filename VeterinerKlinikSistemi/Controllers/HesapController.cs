using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinikSistemi.Controllers
{
    public class HesapController : Controller
    {
        [HttpGet]
        public IActionResult Giris()
        {
            return View();
        }

        [HttpGet]
        public IActionResult KayitOl()
        {
            return View();
        }
    }
}