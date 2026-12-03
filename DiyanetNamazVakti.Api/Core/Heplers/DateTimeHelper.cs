namespace DiyanetNamazVakti.Api.Core.Heplers;

public static class DateTimeHelper
{
    private static readonly TimeZoneInfo TurkeyTimeZone = FindTurkeyTimeZone();

    private static TimeZoneInfo FindTurkeyTimeZone()
    {
        foreach (var id in new[] { "Europe/Istanbul", "Turkey Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }

        return TimeZoneInfo.CreateCustomTimeZone("TR", TimeSpan.FromHours(3), "Turkey", "Turkey");
    }

    /// <summary>Türkiye saatiyle şu an (sunucu saat diliminden bağımsız).</summary>
    public static DateTime TurkeyNow()
    {
        return TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TurkeyTimeZone).DateTime;
    }

    /// <summary>Türkiye saatiyle bugünün tarihi (saat kısmı 00:00).</summary>
    public static DateTime TurkeyToday()
    {
        return TurkeyNow().Date;
    }

    /// <summary>
    /// Türkiye saatiyle bugünün bittiği anı, sunucunun yerel saatine çevrilmiş olarak döner.
    /// Önbellek ömrü için kullanılır; böylece sunucu UTC olsa bile günlük veri Türkiye gece yarısında yenilenir.
    /// </summary>
    public static DateTime EndOfTurkeyDay()
    {
        var endLocal = TurkeyToday().AddDays(1);
        var offset = TurkeyTimeZone.GetUtcOffset(endLocal);
        return new DateTimeOffset(endLocal, offset).LocalDateTime;
    }

    /// <summary>
    /// <see cref="EndOfTurkeyDay()"/> + 0 ile <paramref name="maxJitter"/> arasında rastgele bir gecikme.
    /// Gün sonunda tüm kayıtların aynı anda düşüp yukarı akışa toplu istek gitmesini yayar. Yalnızca gün içinde
    /// birkaç dakika bayat kalmasının sakıncası olmayan veriler için kullanın (günlük vakitler için kullanmayın).
    /// </summary>
    public static DateTime EndOfTurkeyDay(TimeSpan maxJitter)
    {
        return EndOfTurkeyDay().AddSeconds(Random.Shared.NextDouble() * maxJitter.TotalSeconds);
    }

    public static DateTime FirstOfCurrentYear(this DateTime dateTime)
    {
        return new DateTime(DateTime.Now.Year, 1, 1, 0, 0, 0, 0);
    }

    public static DateTime LastOfCurrentYear(this DateTime dateTime)
    {
        return new DateTime(DateTime.Now.Year, 12, 31, 23, 59, 59, 999);
    }

    public static DateTime ResetTimeToStartOfDay(this DateTime dateTime)
    {
        return new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, 0, 0, 0, 0);
    }

    public static DateTime ResetTimeToEndOfDay(this DateTime dateTime)
    {
        return new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, 23, 59, 59, 999);
    }

    public static DateTime ResetTimeToStartOfWeek(this DateTime dateTime)
    {
        var weekStart = DateTime.Today.AddDays(-(int)dateTime.DayOfWeek);
        return new DateTime(weekStart.Year, weekStart.Month, weekStart.Day, 0, 0, 0, 0);
    }

    public static DateTime ResetTimeToEndOfWeek(this DateTime dateTime)
    {
        var startOfWeek = dateTime.ResetTimeToStartOfWeek();
        var endOfWeek = startOfWeek.AddDays(7).AddTicks(-1);
        return new DateTime(endOfWeek.Year, endOfWeek.Month, endOfWeek.Day, 23, 59, 59, 999);
    }

    public static DateTime ResetTimeToStartOfMonth(this DateTime dateTime)
    {
        return new DateTime(dateTime.Year, dateTime.Month, 1, 0, 0, 0, 0);
    }

    public static DateTime ResetTimeToEndOfMonth(this DateTime dateTime)
    {
        return dateTime.ResetTimeToStartOfMonth().AddMonths(1).AddTicks(-1);
    }

    //public static DateTime FirstOfCurrentMonth(this DateTime dateTime)
    //{
    //    return new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1, 0, 0, 0, 0);
    //}

}
