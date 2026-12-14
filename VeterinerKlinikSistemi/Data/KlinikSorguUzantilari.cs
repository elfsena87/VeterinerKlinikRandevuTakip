using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Entities;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Data;

public static class KlinikSorguUzantilari
{
    public static IQueryable<Hayvan> ErisilebilirHayvanlar(this VetKlinikDbContext db, OturumBaglami oturum) =>
        oturum.AdminMi || oturum.VeterinerMi
            ? db.Hayvanlar.AsNoTracking()
            : db.Hayvanlar.AsNoTracking().Where(h => h.SahipId == oturum.KullaniciId);

    public static IQueryable<Asi> ErisilebilirAsilar(this VetKlinikDbContext db, OturumBaglami oturum) =>
        oturum.AdminMi || oturum.VeterinerMi
            ? db.Asilar.AsNoTracking()
            : db.Asilar.AsNoTracking().Where(a => a.Hayvan != null && a.Hayvan.SahipId == oturum.KullaniciId);

    public static IQueryable<Randevu> ErisilebilirRandevular(this VetKlinikDbContext db, OturumBaglami? oturum) =>
        oturum switch
        {
            null => db.Randevular.AsNoTracking(),
            { AdminMi: true } => db.Randevular.AsNoTracking(),
            { VeterinerMi: true } o => db.Randevular.AsNoTracking()
                .Where(r => r.Veteriner != null && r.Veteriner.UserId == o.KullaniciId),
            { } o => db.Randevular.AsNoTracking()
                .Where(r => r.Hayvan != null && r.Hayvan.SahipId == o.KullaniciId)
        };
}