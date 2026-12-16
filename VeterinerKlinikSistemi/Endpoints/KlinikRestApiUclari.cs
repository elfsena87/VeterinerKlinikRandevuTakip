using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Contracts;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Entities;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Endpoints;

public sealed record ApiRandevuOlusturIstegi(
    [property: Required] int HayvanId,
    [property: Required] int VeterinerId,
    [property: Required] int HizmetId,
    [property: Required] DateTime Tarih,
    [property: Required] string Saat,
    [property: MaxLength(350)] string? Sikayet = null);

public static class KlinikRestApiUclari
{
    public static IEndpointRouteBuilder MapKlinikRestApi(this IEndpointRouteBuilder app)
    {
        var grup = app.MapGroup("/api/v1/klinik")
            .WithTags("Şefkat Vet REST API v1")
            .RequireAuthorization();

        grup.MapGet("/analitik", async (
            VetKlinikDbContext db,
            UserManager<Kullanici> userManager,
            ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            var oturum = OturumCoz(userManager, user);
            var rapor = await db.KlinikAnalitikGetirAsync(oturum, ct);
            return TypedResults.Ok(rapor);
        });

        grup.MapGet("/hastalar", async (
            [AsParameters] HastaSorguParametreleri sorgu,
            VetKlinikDbContext db,
            UserManager<Kullanici> userManager,
            ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            var oturum = OturumCoz(userManager, user);
            var sonuc = await db.HastaSayfalaAsync(oturum, sorgu, ct);
            return TypedResults.Ok(sonuc);
        });

        grup.MapGet("/hastalar/{id:int}", async Task<Results<Ok<HastaKartDto>, NotFound<ProblemDetails>>> (
            int id,
            VetKlinikDbContext db,
            UserManager<Kullanici> userManager,
            ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            var oturum = OturumCoz(userManager, user);
            var kart = await db.HastaDetayGetirAsync(oturum, id, ct);

            return kart is not null
                ? TypedResults.Ok(kart)
                : TypedResults.NotFound(new ProblemDetails
                {
                    Title = "Hasta bulunamadı",
                    Detail = $"#{id} numaralı hasta kaydı bulunamadı veya erişim yetkiniz yok.",
                    Status = StatusCodes.Status404NotFound
                });
        });

        grup.MapGet("/asilar", async (
            string? durum,
            int? hayvanId,
            VetKlinikDbContext db,
            UserManager<Kullanici> userManager,
            ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            var oturum = OturumCoz(userManager, user);
            var liste = await db.AsiListesiProjeksiyonAsync(oturum, durum, hayvanId, ct);
            return TypedResults.Ok(liste);
        });

        grup.MapPost("/asilar", async Task<Results<Created<AsiTakipDto>, ValidationProblem, ForbidHttpResult>> (
            ApiAsiOlusturIstegi istek,
            VetKlinikDbContext db,
            UserManager<Kullanici> userManager,
            ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            var oturum = OturumCoz(userManager, user);

            if (istek.YapildigiTarih.Date > DateTime.Today)
            {
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    [nameof(istek.YapildigiTarih)] = ["Uygulama tarihi bugünden ileri olamaz."]
                });
            }

            if (istek.SonrakiDozTarihi.HasValue && istek.SonrakiDozTarihi.Value.Date <= istek.YapildigiTarih.Date)
            {
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    [nameof(istek.SonrakiDozTarihi)] = ["Sonraki doz tarihi uygulama tarihinden sonra olmalıdır."]
                });
            }

            var hasta = await db.ErisilebilirHayvanlar(oturum)
                .Where(h => h.Id == istek.HayvanId)
                .Select(h => new { h.Id, h.Ad, h.Tur })
                .FirstOrDefaultAsync(ct);

            if (hasta is null)
                return TypedResults.Forbid();

            var hekimBilgi = oturum switch
            {
                { VeterinerMi: true, AdminMi: false } => await db.Veterinerler.AsNoTracking()
                    .Where(v => v.UserId == oturum.KullaniciId)
                    .Select(v => new { Id = (int?)v.Id, v.AdSoyad })
                    .FirstOrDefaultAsync(ct),
                { AdminMi: true } when istek.VeterinerId is > 0 => await db.Veterinerler.AsNoTracking()
                    .Where(v => v.Id == istek.VeterinerId.Value && v.AktifMi)
                    .Select(v => new { Id = (int?)v.Id, v.AdSoyad })
                    .FirstOrDefaultAsync(ct),
                _ => null
            };

            var yeniKayit = new Asi
            {
                HayvanId = hasta.Id,
                VeterinerId = hekimBilgi?.Id,
                AsiAdi = istek.AsiAdi.Trim(),
                YapildigiTarih = istek.YapildigiTarih.Date,
                SonrakiDozTarihi = istek.SonrakiDozTarihi?.Date,
                Aciklama = istek.Aciklama?.Trim()
            };

            db.Asilar.Add(yeniKayit);
            await db.SaveChangesAsync(ct);

            int? kalanGun = yeniKayit.SonrakiDozTarihi.HasValue
                ? (yeniKayit.SonrakiDozTarihi.Value.Date - DateTime.Today).Days
                : null;

            string durum = kalanGun switch
            {
                null => "tamamlandi",
                < 0 => "gecikmis",
                <= 14 => "yaklasan",
                _ => "planli"
            };

            var dto = new AsiTakipDto(
                yeniKayit.Id,
                hasta.Id,
                hasta.Ad,
                hasta.Tur,
                yeniKayit.AsiAdi,
                yeniKayit.YapildigiTarih,
                yeniKayit.SonrakiDozTarihi,
                kalanGun,
                durum,
                hekimBilgi?.AdSoyad ?? "Bireysel / Dış Klinik");

            return TypedResults.Created($"/api/v1/klinik/asilar?hayvanId={hasta.Id}", dto);
        })
        .AddEndpointFilter<DtoDogrulamaFiltresi<ApiAsiOlusturIstegi>>();

        grup.MapGet("/musaitlikler", async (
            DateTime? tarih,
            int? hizmetId,
            string? uzmanlik,
            int? sureDakika,
            IRandevuServisi randevuServisi,
            CancellationToken ct) =>
        {
            DateTime hedefTarih = tarih?.Date ?? DateTime.Today.AddDays(1);
            var hekimler = await randevuServisi.GunlukHekimMusaitlikleriniGetirAsync(
                hedefTarih, hizmetId, uzmanlik, sureDakika, ct);

            return TypedResults.Ok(new
            {
                tarih = hedefTarih.ToString("yyyy-MM-dd"),
                gun = hedefTarih.DayOfWeek.ToString(),
                hekimler
            });
        });

        grup.MapGet("/randevular", async (
            DateTime? tarih,
            VetKlinikDbContext db,
            UserManager<Kullanici> userManager,
            ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            var oturum = OturumCoz(userManager, user);
            var akis = await db.RandevuAkisiProjeksiyonAsync(oturum, tarih, ct);
            return TypedResults.Ok(akis);
        });

        grup.MapPost("/randevular", async Task<Results<Created<OrtakRandevuSonucu>, BadRequest<ProblemDetails>, ValidationProblem>> (
            ApiRandevuOlusturIstegi istek,
            IRandevuServisi randevuServisi,
            UserManager<Kullanici> userManager,
            ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            if (!TimeSpan.TryParse(istek.Saat, out TimeSpan baslangicSaati))
            {
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    [nameof(istek.Saat)] = ["Saat bilgisi 'SS:dd' formatında olmalıdır (örn. 10:30)."]
                });
            }

            var oturum = OturumCoz(userManager, user);
            var sonuc = await randevuServisi.OrtakRandevuOlusturAsync(
                oturum,
                new OrtakRandevuTalebi(
                    istek.HayvanId,
                    istek.VeterinerId,
                    istek.HizmetId,
                    istek.Tarih.Date,
                    baslangicSaati,
                    istek.Sikayet),
                ct);

            if (!sonuc.Basarili)
            {
                return TypedResults.BadRequest(new ProblemDetails
                {
                    Title = "Randevu oluşturulamadı",
                    Detail = sonuc.Mesaj,
                    Status = StatusCodes.Status400BadRequest
                });
            }

            return TypedResults.Created($"/api/v1/klinik/randevular?tarih={istek.Tarih:yyyy-MM-dd}", sonuc);
        })
        .AddEndpointFilter<DtoDogrulamaFiltresi<ApiRandevuOlusturIstegi>>();

        return app;
    }

    private static OturumBaglami OturumCoz(UserManager<Kullanici> userManager, ClaimsPrincipal user) => new(
        userManager.GetUserId(user) ?? string.Empty,
        user.IsInRole("Admin"),
        user.IsInRole("Veteriner"));

    private sealed class DtoDogrulamaFiltresi<T> : IEndpointFilter where T : class
    {
        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            var dto = context.Arguments.OfType<T>().FirstOrDefault();
            if (dto is null)
                return TypedResults.BadRequest("İstek gövdesi boş olamaz.");

            var sonuclar = new List<ValidationResult>();
            var baglam = new ValidationContext(dto);

            if (!Validator.TryValidateObject(dto, baglam, sonuclar, validateAllProperties: true))
            {
                var hatalar = sonuclar
                    .GroupBy(s => s.MemberNames.FirstOrDefault() ?? string.Empty)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(x => x.ErrorMessage ?? "Geçersiz değer.").ToArray());

                return TypedResults.ValidationProblem(hatalar);
            }

            return await next(context);
        }
    }
}