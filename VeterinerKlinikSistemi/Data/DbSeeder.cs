using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Entities;

namespace VeterinerKlinikSistemi.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<VetKlinikDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Kullanici>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                    await roleManager.CreateAsync(new IdentityRole(rol));
            }

            string adminMail = "b241210078@sakarya.edu.tr";
            if (await userManager.FindByEmailAsync(adminMail) == null)
            {
                var admin = new Kullanici
                {
                    UserName = adminMail,
                    Email = adminMail,
                    Ad = "Elif Sena",
                    Soyad = "Sönmez",
                    EmailConfirmed = true
                };

                var sonuc = await userManager.CreateAsync(admin, "sau");
                if (sonuc.Succeeded)
                    await userManager.AddToRoleAsync(admin, "Admin");
            }

            if (!await db.Klinikler.AnyAsync())
            {
                var klinik = new Klinik
                {
                    KlinikAdi = "Şefkat Vet Polikliniği",
                    Adres = "Serdivan, Sakarya",
                    Telefon = "0264 444 0 540"
                };
                db.Klinikler.Add(klinik);
                await db.SaveChangesAsync();

                string vetMail = "dr.selen@sefkatvet.com";
                if (await userManager.FindByEmailAsync(vetMail) == null)
                {
                    var vetUser = new Kullanici
                    {
                        UserName = vetMail,
                        Email = vetMail,
                        Ad = "Selen",
                        Soyad = "Yılmaz",
                        EmailConfirmed = true
                    };

                    var vetSonuc = await userManager.CreateAsync(vetUser, "123");
                    if (vetSonuc.Succeeded)
                    {
                        await userManager.AddToRoleAsync(vetUser, "Veteriner");
                        db.Veterinerler.Add(new Veteriner
                        {
                            KlinikId = klinik.Id,
                            UserId = vetUser.Id,
                            AdSoyad = "Dr. Selen Yılmaz",
                            UzmanlikAlani = "İç Hastalıkları ve Aşı Takibi"
                        });
                        await db.SaveChangesAsync();
                    }
                }
            }
        }
    }
}