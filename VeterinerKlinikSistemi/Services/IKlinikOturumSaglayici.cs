using System.Security.Claims;

namespace VeterinerKlinikSistemi.Services;

public interface IKlinikOturumSaglayici
{
    bool HttpIstegiVarMi { get; }
    bool OturumAcikMi { get; }
    OturumBaglami MevcutOturumuGetir();
}

public sealed class KlinikOturumSaglayici(IHttpContextAccessor httpContextAccessor) : IKlinikOturumSaglayici
{
    public bool HttpIstegiVarMi => httpContextAccessor.HttpContext is not null;

    public bool OturumAcikMi =>
        httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;

    public OturumBaglami MevcutOturumuGetir()
    {
        ClaimsPrincipal? user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return new OturumBaglami(string.Empty, false, false);

        string kullaniciId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        bool adminMi = user.IsInRole("Admin");
        bool veterinerMi = user.IsInRole("Veteriner");

        return new OturumBaglami(kullaniciId, adminMi, veterinerMi);
    }
}