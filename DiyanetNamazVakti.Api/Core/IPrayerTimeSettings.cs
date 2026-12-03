namespace DiyanetNamazVakti.Api.Core
{
    public interface IPrayerTimeSettings
    {
        public bool DeriveDailyAndWeeklyFromMonthly { get; set; }
        public bool EnableYearlyEndpoint { get; set; }
    }
}
