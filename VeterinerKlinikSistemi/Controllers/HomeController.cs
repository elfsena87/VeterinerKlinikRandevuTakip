using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Settings;
using VeterinerKlinikSistemi.ViewModels;

namespace VeterinerKlinikSistemi.Controllers;

public class HomeController : Controller
{
    private readonly KlinikAyarlari _klinikAyarlari;

    public HomeController(IOptions<KlinikAyarlari> klinikAyarlari)
    {
        _klinikAyarlari = klinikAyarlari.Value;
    }

    public IActionResult Index()
    {
        var model = new AnaSayfaViewModel
        {
            Klinik = _klinikAyarlari,
            OzetKartlar =
            [
                new OzetKartItem
                {
                    UstBaslik = "Evcil Hayvan Kaydı",
                    AnaDeger = "22 Aktif Hasta",
                    AltAciklama = "12 Kedi • 10 Köpek • Rutin & Takip",
                    DolulukYuzdesi = 78,
                    TemaRengi = "mor"
                },
                new OzetKartItem
                {
                    UstBaslik = "Aşı Takvimi",
                    AnaDeger = "11 Yaklaşan Doz",
                    AltAciklama = "Karma • Kuduz • İç-Dış Parazit",
                    DolulukYuzdesi = 64,
                    TemaRengi = "pembe"
                },
                new OzetKartItem
                {
                    UstBaslik = "Bugünkü Randevular",
                    AnaDeger = "16 Randevu",
                    AltAciklama = "7 Tamamlandı • 9 Bekleyen",
                    DolulukYuzdesi = 85,
                    TemaRengi = "orkide"
                },
                new OzetKartItem
                {
                    UstBaslik = "Uzman Kadro",
                    AnaDeger = "4 Veteriner Hekim",
                    AltAciklama = "Cerrahi • Dahiliye • Egzotik",
                    DolulukYuzdesi = 92,
                    TemaRengi = "gul"
                }
            ],
            BugunkuAkis =
            [
                new RandevuAkisItem
                {
                    Saat = "09:30",
                    BasHarf = "P",
                    HayvanAdi = "Pamuk",
                    TurVeIrk = "Kedi (British Shorthair)",
                    IslemAciklamasi = "Rutin Aşı & Genel Muayene",
                    Durum = "Tamamlandı",
                    DurumSinifi = "durum-tamamlandi"
                },
                new RandevuAkisItem
                {
                    Saat = "10:15",
                    BasHarf = "Ç",
                    HayvanAdi = "Çakıl",
                    TurVeIrk = "Köpek (Golden Retriever)",
                    IslemAciklamasi = "Post-Op Kontrol & Pansuman",
                    Durum = "Muayenede",
                    DurumSinifi = "durum-muayenede"
                },
                new RandevuAkisItem
                {
                    Saat = "11:00",
                    BasHarf = "Z",
                    HayvanAdi = "Zıpzıp",
                    TurVeIrk = "Cüce Tavşan (Hollanda Lop)",
                    IslemAciklamasi = "Dental Tarama & Lifli Beslenme",
                    Durum = "Sıradaki",
                    DurumSinifi = "durum-siradaki"
                },
                new RandevuAkisItem
                {
                    Saat = "11:45",
                    BasHarf = "M",
                    HayvanAdi = "Miko",
                    TurVeIrk = "Egzotik Tür",
                    IslemAciklamasi = "Genel Sağlık & Kilo Kontrolü",
                    Durum = "Bekliyor",
                    DurumSinifi = "durum-bekliyor"
                },
                new RandevuAkisItem
                {
                    Saat = "12:30",
                    BasHarf = "L",
                    HayvanAdi = "Limon",
                    TurVeIrk = "Sultan Papağanı",
                    IslemAciklamasi = "Kanat & Solunum Muayenesi",
                    Durum = "Bekliyor",
                    DurumSinifi = "durum-bekliyor"
                }
            ],
            TurBakimListesi =
            [
                new TurBakimItem
                {
                    HayvanVeTur = "Pamuk (Kedi)",
                    DetayBilgisi = "Kilo: 4.2 kg • Sonraki Karma Aşı: 14 Gün Sonra • Durum Stabil"
                },
                new TurBakimItem
                {
                    HayvanVeTur = "Zıpzıp (Cüce Tavşan)",
                    DetayBilgisi = "Diş Durumu: İyi • Kilo: 1.45 kg • Kontrol Tamamlandı"
                },
                new TurBakimItem
                {
                    HayvanVeTur = "Limon (Papağan)",
                    DetayBilgisi = "Solunum: Normal • Vitamin Takviyesi: Eklendi"
                }
            ],
            ProtokolMaddeleri =
            [
                "Ameliyathane ve muayene üniteleri sterilizasyonu: Onaylı",
                "Soğuk zincir ilaç ve aşı dolabı sıcaklık kontrolü: Güvenli (3.8°C)",
                "Randevu saatleri hekim müsaitliği ve hizmet süresine göre çakışma kontrollüdür",
                "Tamamlanan her randevu sonrası hekim muayene notu sisteme işlenir",
                "Hayvan sahipleri yalnızca kendi evcil hayvan ve randevu kayıtlarını görüntüler"
            ]
        };

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}