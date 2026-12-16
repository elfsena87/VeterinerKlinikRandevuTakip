using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Entities;
using VeterinerKlinikSistemi.Services;
using VeterinerKlinikSistemi.Settings;
using VeterinerKlinikSistemi.Endpoints;
using VeterinerKlinikSistemi.Mcp;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

if (args.Contains("--mcp-stdio"))
{
    builder.Logging.ClearProviders();
}

builder.Services.Configure<KlinikAyarlari>(
    builder.Configuration.GetSection(KlinikAyarlari.BolumAdi));

   builder.Services.AddKlinikMcpSunucusu(); 

builder.Services.AddDbContext<VetKlinikDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
{
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
    options.User.AllowedUserNameCharacters =
    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+çÇğĞıİöÖşŞüÜ";
})
.AddEntityFrameworkStores<VetKlinikDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddSingleton<ILookupNormalizer, TurkceLookupNormalizer>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/hesap/giris";
    options.AccessDeniedPath = "/hesap/erisimyok";
});

builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddScoped<IHayvanServisi, HayvanServisi>();
builder.Services.AddScoped<IKlinikYonetimServisi, KlinikYonetimServisi>();
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IKlinikOturumSaglayici, KlinikOturumSaglayici>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

await DbSeeder.SeedAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Use(async (context, next) =>
{
    if (HttpMethods.IsGet(context.Request.Method)
        && context.Request.Path.StartsWithSegments("/api/v1/klinik", out PathString kalanYol)
        && context.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase))
    {
        string sekme = kalanYol.Value?.Trim('/') is { Length: > 0 } parca ? parca : "analitik";
        context.Response.Redirect($"/KlinikAnalitik?sekme={Uri.EscapeDataString(sekme)}");
        return;
    }

    await next();
});

app.MapKlinikRestApi();

app.MapKlinikMcpSunucusu();

if (args.Contains("--mcp-stdio"))
{
    await app.CalistirStdioMcpSunucusuAsync();
    return;
}

app.Run();