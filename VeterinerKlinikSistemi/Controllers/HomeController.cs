using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Entities;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;
using VeterinerKlinikSistemi.Settings;
using VeterinerKlinikSistemi.ViewModels;

namespace VeterinerKlinikSistemi.Controllers;

public sealed class HomeController(
    VetKlinikDbContext db,
    UserManager<Kullanici> userManager,
    IOptions<KlinikAyarlari> klinikAyarlari) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct = default)
    {
        OturumBaglami? oturum = User.Identity?.IsAuthenticated == true
            ? new OturumBaglami(
                userManager.GetUserId(User) ?? string.Empty,
                User.IsInRole("Admin"),
                User.IsInRole("Veteriner"))
            : null;

        bool uyeModu = oturum is { AdminMi: false, VeterinerMi: false } o && o.KullaniciId.Length > 0;
        var hayvanSorgu = oturum is { } aktif ? db.ErisilebilirHayvanlar(aktif) : db.Hayvanlar.AsNoTracking();
        var asiSorgu = oturum is { } aktifAsi ? db.ErisilebilirAsilar(aktifAsi) : db.Asilar.AsNoTracking();
        var randevuSorgu = db.ErisilebilirRandevular(oturum);

        DateTime bugun = DateTime.Today;
        DateTime yarin = bugun.AddDays(1);
        DateTime ikiHaftaSonra = bugun.AddDays(14);
        DateTime simdi = DateTime.Now;

        var hayvanOzet = await hayvanSorgu
            .OrderByDescending(h => h.Id)
            .Select(h => new
            {
                h.Ad,
                h.Tur,
                h.Kilo,
                SiradakiAsi = h.Asilar
                    .Where(a => a.SonrakiDozTarihi != null)
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .Select(a => new { a.AsiAdi, Tarih = a.SonrakiDozTarihi!.Value })
                    .FirstOrDefault()
            })
            .ToListAsync(ct);

        var takipAsilari = await asiSorgu
            .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi <= ikiHaftaSonra)
            .Select(a => a.SonrakiDozTarihi!.Value)
            .ToListAsync(ct);

        var bugunkuRandevular = await randevuSorgu
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.RandevuTarihi >= bugun && r.RandevuTarihi < yarin)
            .OrderBy(r => r.RandevuTarihi)
            .Select(r => new
            {
                r.RandevuTarihi,
                r.BitisTarihi,
                r.Durum,
                HayvanAd = r.Hayvan != null ? r.Hayvan.Ad : "Hasta",
                Tur = r.Hayvan != null ? r.Hayvan.Tur : "-",
                Irk = r.Hayvan != null ? r.Hayvan.Irk : "-",
                Hizmet = r.Hizmet != null ? r.Hizmet.HizmetAdi : "Muayene",
                Hekim = r.Veteriner != null ? r.Veteriner.AdSoyad : ""
            })
            .ToListAsync(ct);

        var kadro = await db.Veterinerler.AsNoTracking()
            .Where(v => v.AktifMi)
            .Select(v => v.UzmanlikAlani)
            .ToListAsync(ct);

        int geciken = takipAsilari.Count(t => t.Date < bugun);
        int yaklasan = takipAsilari.Count - geciken;
        int bitenRandevu = bugunkuRandevular.Count(r => r.Durum == RandevuDurumu.Tamamlandi);

        var turOzet = hayvanOzet
            .GroupBy(h => h.Tur)
            .OrderByDescending(g => g.Count())
            .Take(3)
            .Select(g => $"{g.Count()} {g.Key}")
            .ToList();

        var model = new AnaSayfaViewModel
        {
            Klinik = klinikAyarlari.Value,
            OzetKartlar =
            [
                new OzetKartItem
                {
                    UstBaslik = uyeModu ? "Dostlarım" : "Kayıtlı Hastalar",
                    AnaDeger = $"{hayvanOzet.Count} Hasta",
                    AltAciklama = turOzet.Count > 0 ? string.Join(" • ", turOzet) : "Henüz kayıt yok",
                    DolulukYuzdesi = Math.Min(100, hayvanOzet.Count * 12),
                    TemaRengi = "mor"
                },
                new OzetKartItem
                {
                    UstBaslik = "Aşı Takibi",
                    AnaDeger = $"{takipAsilari.Count} Doz",
                    AltAciklama = takipAsilari.Count == 0
                        ? "Geciken doz bulunmuyor"
                        : $"{geciken} gecikmiş • {yaklasan} yaklaşan",
                    DolulukYuzdesi = Math.Min(100, takipAsilari.Count * 15),
                    TemaRengi = "pembe"
                },
                new OzetKartItem
                {
                    UstBaslik = "Bugünkü Akış",
                    AnaDeger = $"{bugunkuRandevular.Count} Randevu",
                    AltAciklama = $"{bitenRandevu} tamamlandı • {bugunkuRandevular.Count - bitenRandevu} sırada",
                    DolulukYuzdesi = bugunkuRandevular.Count == 0
                        ? 0
                        : (int)Math.Round(bitenRandevu * 100.0 / bugunkuRandevular.Count),
                    TemaRengi = "orkide"
                },
                new OzetKartItem
                {
                    UstBaslik = "Aktif Hekimler",
                    AnaDeger = $"{kadro.Count} Veteriner",
                    AltAciklama = kadro.Count > 0 ? string.Join(" • ", kadro.Distinct().Take(3)) : "Kadro tanımlanıyor",
                    DolulukYuzdesi = Math.Min(100, kadro.Count * 25),
                    TemaRengi = "gul"
                }
            ],
            BugunkuAkis = bugunkuRandevular.Select(r =>
            {
                var (durumText, css) = r.Durum switch
                {
                    RandevuDurumu.Tamamlandi => ("Tamamlandı", "durum-tamamlandi"),
                    RandevuDurumu.Onaylandi when r.RandevuTarihi <= simdi && simdi <= r.BitisTarihi => ("Muayenede", "durum-muayenede"),
                    RandevuDurumu.Onaylandi => ("Onaylı", "durum-siradaki"),
                    _ => ("Bekliyor", "durum-bekliyor")
                };

                string basHarf = string.IsNullOrWhiteSpace(r.HayvanAd) ? "H" : r.HayvanAd[..1].ToUpperInvariant();

                return new RandevuAkisItem
                {
                    Saat = r.RandevuTarihi.ToString("HH:mm"),
                    BasHarf = basHarf,
                    HayvanAdi = r.HayvanAd,
                    TurVeIrk = $"{r.Tur} ({r.Irk})",
                    IslemAciklamasi = oturum?.AdminMi == true && r.Hekim.Length > 0 ? $"{r.Hizmet} • {r.Hekim}" : r.Hizmet,
                    Durum = durumText,
                    DurumSinifi = css
                };
            }).ToList(),
            TurBakimListesi = hayvanOzet.Take(4).Select(h => new TurBakimItem
            {
                HayvanVeTur = $"{h.Ad} ({h.Tur})",
                DetayBilgisi = h.SiradakiAsi is null
                    ? $"{h.Kilo:0.##} kg • Planlı ek doz yok"
                    : $"{h.Kilo:0.##} kg • Sıradaki: {h.SiradakiAsi.AsiAdi} ({h.SiradakiAsi.Tarih:dd.MM.yyyy})"
            }).ToList(),
            ProtokolMaddeleri =
            [
                "Randevu saatleri hekim vardiyası ve işlem süresine göre çakışma kontrollüdür.",
                "Onaylı aşı kayıtları yalnızca klinik personeli tarafından düzenlenip silinebilir.",
                "Tamamlanan muayeneler hasta sahibinin geçmiş kayıtlarında arşivlenir."
            ]
        };

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}