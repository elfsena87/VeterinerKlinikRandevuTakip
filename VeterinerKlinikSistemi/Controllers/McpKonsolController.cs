using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Mcp;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize]
public sealed class McpKonsolController(McpAracKayitDefteri kayitDefteri) : Controller
{
    private static readonly JsonSerializerOptions OnizlemeJsonAyarlari = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var aracListesiIstegi = new McpJsonRpcIstek("2.0", null, "tools/list", null);
        var yanit = await kayitDefteri.MesajIsleAsync(aracListesiIstegi, HttpContext.RequestServices, ct);

        ViewData["AracSemaJson"] = JsonSerializer.Serialize(yanit?.Result, OnizlemeJsonAyarlari);
        return View();
    }
}