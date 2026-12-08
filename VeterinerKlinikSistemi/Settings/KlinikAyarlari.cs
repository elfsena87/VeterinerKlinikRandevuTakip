namespace VeterinerKlinikSistemi.Settings;

public class KlinikAyarlari
{
    public const string BolumAdi = "KlinikAyarlari";

    public string KlinikAdi { get; set; } = string.Empty;
    public string SubeBilgisi { get; set; } = string.Empty;
    public string HaftaIciSaatleri { get; set; } = string.Empty;
    public string CumartesiSaatleri { get; set; } = string.Empty;
    public string AcilDestekHatti { get; set; } = string.Empty;
}