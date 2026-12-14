using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Entities;
using VeterinerKlinikSistemi.Services;
using VeterinerKlinikSistemi.ViewModels;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize]
public sealed class AsiController(
    VetKlinikDbContext db,
    UserManager<Kullanici> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string filtre = "tumu", int? hayvanId = null, CancellationToken ct = default)
    {
        var oturum = AktifOturum();
        DateTime bugun = DateTime.Today;

        var dostlar = await (
            from h in db.ErisilebilirHayvanlar(oturum)
            join u in db.Users.AsNoTracking() on h.SahipId equals u.Id into sahipGrup
            from sahip in sahipGrup.DefaultIfEmpty()
            orderby h.Ad
            select new DostSekmesi(
                h.Id,
                h.Ad,
                h.Tur,
                sahip != null ? (sahip.Ad + " " + sahip.Soyad).Trim() : "Üye",
                h.Asilar.Count)
        ).ToListAsync(ct);

        var asiSorgu = db.ErisilebilirAsilar(oturum);
        if (hayvanId is > 0)
            asiSorgu = asiSorgu.Where(a => a.HayvanId == hayvanId.Value);

        var hamSatirlar = await (
            from a in asiSorgu
            join u in db.Users.AsNoTracking() on a.Hayvan!.SahipId equals u.Id into sahipGrup
            from sahip in sahipGrup.DefaultIfEmpty()
            orderby a.SonrakiDozTarihi == null, a.SonrakiDozTarihi, a.YapildigiTarih descending
            select new
            {
                a.Id,
                a.HayvanId,
                HayvanAd = a.Hayvan!.Ad,
                HayvanTur = a.Hayvan!.Tur,
                SahipAd = sahip != null ? (sahip.Ad + " " + sahip.Soyad).Trim() : "Üye",
                HekimAd = a.Veteriner != null ? a.Veteriner.AdSoyad : null,
                a.AsiAdi,
                a.YapildigiTarih,
                a.SonrakiDozTarihi,
                a.Aciklama
            }
        ).ToListAsync(ct);

        var tumSatirlar = hamSatirlar
            .Select(x => new AsiDefterSatiri(
                x.Id,
                x.HayvanId,
                x.HayvanAd,
                x.HayvanTur,
                x.SahipAd,
                x.HekimAd,
                x.AsiAdi,
                x.YapildigiTarih,
                x.SonrakiDozTarihi,
                x.Aciklama,
                DozDurumu.Hesapla(x.SonrakiDozTarihi, bugun)))
            .ToList();

        var filtrelenmis = filtre switch
        {
            "gecikmis" or "yaklasan" or "planli" or "tamamlandi" =>
                tumSatirlar.Where(s => s.Durum.Kod == filtre).ToList(),
            _ => tumSatirlar
        };

        return View(new AsiDefteriViewModel(
            oturum.AdminMi || oturum.VeterinerMi,
            oturum.AdminMi,
            filtre,
            hayvanId,
            dostlar,
            filtrelenmis));
    }

    [HttpGet]
    public async Task<IActionResult> Ekle(int? hayvanId = null, CancellationToken ct = default)
    {
        var form = await FormDoldurAsync(AktifOturum(), new AsiIslemeFormu { HayvanId = hayvanId ?? 0 }, ct);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiIslemeFormu form, CancellationToken ct = default)
    {
        var oturum = AktifOturum();
        if (!ModelState.IsValid)
            return View(await FormDoldurAsync(oturum, form, ct));

        bool yetkiliMi = await db.ErisilebilirHayvanlar(oturum).AnyAsync(h => h.Id == form.HayvanId, ct);
        if (!yetkiliMi)
        {
            ModelState.AddModelError(string.Empty, "Seçilen hasta için kayıt yetkiniz yok.");
            return View(await FormDoldurAsync(oturum, form, ct));
        }

        int? hekimId = oturum switch
        {
            { VeterinerMi: true, AdminMi: false } => await db.Veterinerler
                .Where(v => v.UserId == oturum.KullaniciId)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync(ct),
            { AdminMi: true } when form.VeterinerId is > 0 => form.VeterinerId,
            _ => null
        };

        db.Asilar.Add(new Asi
        {
            HayvanId = form.HayvanId,
            VeterinerId = hekimId,
            AsiAdi = form.AsiAdi!.Trim(),
            YapildigiTarih = form.YapildigiTarih.Date,
            SonrakiDozTarihi = form.SonrakiDozTarihi?.Date,
            Aciklama = form.Aciklama?.Trim()
        });

        await db.SaveChangesAsync(ct);
        TempData["Mesaj"] = "Aşı kaydı karneye işlendi.";
        return RedirectToAction(nameof(Index), new { hayvanId = form.HayvanId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id, string filtre = "tumu", int? hayvanId = null, CancellationToken ct = default)
    {
        var oturum = AktifOturum();
        var kayit = await db.Asilar
            .Include(a => a.Hayvan)
            .Include(a => a.Veteriner)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (kayit is null)
        {
            TempData["Hata"] = "Kayıt bulunamadı.";
            return RedirectToAction(nameof(Index), new { filtre, hayvanId });
        }

        bool silebilir = oturum.AdminMi
            || (oturum.VeterinerMi && (kayit.Veteriner is null || kayit.Veteriner.UserId == oturum.KullaniciId))
            || (!oturum.VeterinerMi && kayit.Hayvan?.SahipId == oturum.KullaniciId && kayit.VeterinerId is null);

        if (!silebilir)
        {
            TempData["Hata"] = "Klinik onaylı aşı kayıtları yalnızca hekim veya yönetici tarafından silinebilir.";
            return RedirectToAction(nameof(Index), new { filtre, hayvanId });
        }

        db.Asilar.Remove(kayit);
        await db.SaveChangesAsync(ct);
        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index), new { filtre, hayvanId });
    }

    private OturumBaglami AktifOturum() => new(
        userManager.GetUserId(User) ?? string.Empty,
        User.IsInRole("Admin"),
        User.IsInRole("Veteriner"));

    private async Task<AsiIslemeFormu> FormDoldurAsync(OturumBaglami oturum, AsiIslemeFormu form, CancellationToken ct)
    {
        var dostlar = await (
            from h in db.ErisilebilirHayvanlar(oturum)
            join u in db.Users.AsNoTracking() on h.SahipId equals u.Id into sahipGrup
            from sahip in sahipGrup.DefaultIfEmpty()
            orderby h.Ad
            select new DostSekmesi(
                h.Id,
                h.Ad,
                h.Tur,
                sahip != null ? (sahip.Ad + " " + sahip.Soyad).Trim() : "Üye",
                0)
        ).ToListAsync(ct);

        var hekimler = oturum.AdminMi
            ? (await db.Veterinerler.AsNoTracking()
                .Where(v => v.AktifMi)
                .OrderBy(v => v.AdSoyad)
                .Select(v => new { v.Id, v.AdSoyad, v.UzmanlikAlani })
                .ToListAsync(ct))
                .Select(v => (v.Id, $"{v.AdSoyad} ({v.UzmanlikAlani})"))
                .ToList()
            : [];

        form.KlinikYetkiliMi = oturum.AdminMi || oturum.VeterinerMi;
        form.AdminMi = oturum.AdminMi;
        form.DostSecenekleri = dostlar;
        form.HekimSecenekleri = hekimler;
        if (form.HayvanId <= 0 && dostlar.Count > 0)
            form.HayvanId = dostlar[0].Id;

        return form;
    }
}