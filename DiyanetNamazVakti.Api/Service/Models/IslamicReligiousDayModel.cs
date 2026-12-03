namespace DiyanetNamazVakti.Api.Service.Models;

public class IslamicReligiousDayModel
{
    [Display(Name = nameof(Dictionary.Id), ResourceType = typeof(Dictionary))]
    public int Id { get; set; }

    [Display(Name = nameof(Dictionary.Name), ResourceType = typeof(Dictionary))]
    public string ReligiousDayName { get; set; } = string.Empty;

    /// <summary>true = Dini gün (Kandil, Bayram vb.), false = Ay başlangıcı</summary>
    public bool IsSpecialReligiousDay { get; set; }

    [Display(Name = nameof(Dictionary.GregorianDate), ResourceType = typeof(Dictionary))]
    public DateTime GregorianDate { get; set; }

    public int HijriDay { get; set; }

    public string HijriMonthName { get; set; } = string.Empty;

    public int HijriMonth { get; set; }

    public int HijriYear { get; set; }

    /// <summary>Ay safhası görsel dosya adı (örn. "r1.gif"). Tam URL için <see cref="MoonPhaseUrl"/>.</summary>
    public string MoonPhase { get; set; } = string.Empty;

    /// <summary>Ay safhası görselinin tam adresi. Namaz vakti API'siyle (ShapeMoonUrl) aynı kaynak.</summary>
    public string MoonPhaseUrl => string.IsNullOrEmpty(MoonPhase) ? null : "https://awqatsalah.diyanet.gov.tr/images/" + MoonPhase;

    /// <summary>Sayısal hicri tarih (örn. "26.7.1447").</summary>
    [Display(Name = nameof(Dictionary.HijriDate), ResourceType = typeof(Dictionary))]
    public string HijriDate => $"{HijriDay}.{HijriMonth}.{HijriYear}";

    /// <summary>Ay adıyla hicri tarih (örn. "26 Recep 1447").</summary>
    [Display(Name = nameof(Dictionary.HijriDate), ResourceType = typeof(Dictionary))]
    public string HijriDateLong => $"{HijriDay} {HijriMonthName} {HijriYear}";
}
