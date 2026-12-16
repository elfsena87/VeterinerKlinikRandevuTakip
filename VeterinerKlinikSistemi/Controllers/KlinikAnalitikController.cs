using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize]
public sealed class KlinikAnalitikController : Controller
{
    [HttpGet]
    public IActionResult Index(string? sekme = "analitik")
    {
        ViewData["AktifSekme"] = string.IsNullOrWhiteSpace(sekme)
            ? "analitik"
            : sekme.Trim().ToLowerInvariant();

        return View();
    }
}