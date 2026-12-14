using System.Globalization;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinikSistemi.Services;

public sealed class TurkceLookupNormalizer : ILookupNormalizer
{
    private static readonly CultureInfo TrKultur = CultureInfo.GetCultureInfo("tr-TR");

    public string? NormalizeName(string? name) =>
        name?.Trim().ToUpper(TrKultur);

    public string? NormalizeEmail(string? email) =>
        email?.Trim().ToUpper(TrKultur);
}