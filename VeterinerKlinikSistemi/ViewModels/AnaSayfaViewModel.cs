using VeterinerKlinikSistemi.Settings;

namespace VeterinerKlinikSistemi.ViewModels;

public class AnaSayfaViewModel
{
    public KlinikAyarlari Klinik { get; set; } = new();
    public List<OzetKartItem> OzetKartlar { get; set; } = [];
    public List<RandevuAkisItem> BugunkuAkis { get; set; } = [];
    public List<TurBakimItem> TurBakimListesi { get; set; } = [];
    public List<string> ProtokolMaddeleri { get; set; } = [];
}

public class OzetKartItem
{
    public string UstBaslik { get; set; } = string.Empty;
    public string AnaDeger { get; set; } = string.Empty;
    public string AltAciklama { get; set; } = string.Empty;
    public int DolulukYuzdesi { get; set; }
    public string TemaRengi { get; set; } = "mor";
}

public class RandevuAkisItem
{
    public string Saat { get; set; } = string.Empty;
    public string BasHarf { get; set; } = string.Empty;
    public string HayvanAdi { get; set; } = string.Empty;
    public string TurVeIrk { get; set; } = string.Empty;
    public string IslemAciklamasi { get; set; } = string.Empty;
    public string Durum { get; set; } = string.Empty;
    public string DurumSinifi { get; set; } = string.Empty;
}

public class TurBakimItem
{
    public string HayvanVeTur { get; set; } = string.Empty;
    public string DetayBilgisi { get; set; } = string.Empty;
}