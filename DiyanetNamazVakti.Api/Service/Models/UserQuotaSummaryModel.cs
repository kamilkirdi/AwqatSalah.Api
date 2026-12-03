using System.Text.Json.Serialization;

namespace DiyanetNamazVakti.Api.Service.Models;

/// <summary>
/// Oturum acan kullanicinin kota kullanim ozeti. Kotalar periyoduna gore gruplanir.
/// </summary>
public class UserQuotaSummaryModel
{
    /// <summary>
    /// Ozetin uretildigi an.
    /// </summary>
    [Display(Name = nameof(Dictionary.TransactionDate), ResourceType = typeof(Dictionary))]
    public DateTime Date { get; set; }

    [Display(Name = nameof(Dictionary.Role), ResourceType = typeof(Dictionary))]
    public string Role { get; set; } = string.Empty;

    public List<UserQuotaUsageModel> Daily { get; set; } = new();

    public List<UserQuotaUsageModel> Weekly { get; set; } = new();

    public List<UserQuotaUsageModel> Monthly { get; set; } = new();

    public List<UserQuotaUsageModel> Yearly { get; set; } = new();
}

/// <summary>
/// Tek bir endpoint icin kota tanimi ve mevcut periyottaki kullanim.
/// </summary>
public class UserQuotaUsageModel
{
    [Display(Name = nameof(Dictionary.ControllerName), ResourceType = typeof(Dictionary))]
    public string ControllerName { get; set; } = string.Empty;

    [Display(Name = nameof(Dictionary.ResultName), ResourceType = typeof(Dictionary))]
    public string ResultName { get; set; } = string.Empty;

    [Display(Name = nameof(Dictionary.Period), ResourceType = typeof(Dictionary))]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public PeriodOption Period { get; set; }

    /// <summary>
    /// Periyot basina taninan kullanim hakki. Endpoint parametre aliyorsa
    /// (ornegin cityId) bu hak her parametre degeri icin ayri ayri gecerlidir.
    /// </summary>
    [Display(Name = nameof(Dictionary.Benefit), ResourceType = typeof(Dictionary))]
    public int Benefit { get; set; }

    /// <summary>
    /// Icinde bulunulan periyodun baslangici.
    /// </summary>
    public DateTime PeriodStart { get; set; }

    /// <summary>
    /// Icinde bulunulan periyodun bitisi. Kota bu andan sonra sifirlanir.
    /// </summary>
    public DateTime PeriodEnd { get; set; }

    /// <summary>
    /// Mevcut periyotta tum parametre degerleri icin toplam kullanim.
    /// Kalan hak parametre bazinda degistigi icin bu seviyede kalan bilgisi verilmez.
    /// </summary>
    [Display(Name = nameof(Dictionary.Used), ResourceType = typeof(Dictionary))]
    public int TotalUsed { get; set; }

    /// <summary>
    /// Mevcut periyotta kota asimi nedeniyle reddedilen (HTTP 406) toplam istek sayisi.
    /// Sinirsiz kotalarda (Benefit &lt; 0) hep 0'dir.
    /// </summary>
    public int TotalExceeded { get; set; }

    /// <summary>
    /// Parametre bazinda kullanim kirilimi.
    /// </summary>
    public List<UserQuotaUsageLineModel> Lines { get; set; } = new();
}

/// <summary>
/// Bir endpointin tek bir parametre degeri icin kullanim satiri.
/// </summary>
public class UserQuotaUsageLineModel
{
    /// <summary>
    /// Kotanin tutuldugu parametre kirilimi (ornegin "cityId:9146").
    /// Parametresiz endpointlerde null doner.
    /// </summary>
    [Display(Name = nameof(Dictionary.Parameters), ResourceType = typeof(Dictionary))]
    public string? Parameter { get; set; }

    [Display(Name = nameof(Dictionary.Used), ResourceType = typeof(Dictionary))]
    public int Used { get; set; }

    [Display(Name = nameof(Dictionary.RemainingUse), ResourceType = typeof(Dictionary))]
    public int RemainingUse { get; set; }

    /// <summary>
    /// Bu parametre kirilimi icin kota asimi nedeniyle reddedilen istek sayisi.
    /// </summary>
    public int ExceededCount { get; set; }
}
