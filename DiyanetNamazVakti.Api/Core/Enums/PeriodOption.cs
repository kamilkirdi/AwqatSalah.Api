namespace DiyanetNamazVakti.Api.Core.Enums;

/// <summary>
/// Kota periyotları.
/// </summary>
public enum PeriodOption
{
    [Display(Name = nameof(Dictionary.Daily), ResourceType = typeof(Dictionary))]
    Daily = 1,

    [Display(Name = nameof(Dictionary.Weekly), ResourceType = typeof(Dictionary))]
    Weekly = 2,

    [Display(Name = nameof(Dictionary.Monthly), ResourceType = typeof(Dictionary))]
    Monthly = 3,

    [Display(Name = nameof(Dictionary.Yearly), ResourceType = typeof(Dictionary))]
    Yearly = 4
}
