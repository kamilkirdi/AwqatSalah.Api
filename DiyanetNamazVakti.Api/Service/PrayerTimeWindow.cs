namespace DiyanetNamazVakti.Api.Service;

/// <summary>
/// Aylık vakit listesinden gün aralığı süzme ve türetme yardımcıları.
/// Tarihler yalnızca <c>GregorianDateShortIso8601</c> alanından, katı ISO biçiminde (yyyy-MM-dd[...]) okunur;
/// başka biçimde tahmin yürütülmez (yanlış güne denk gelmesindense yukarı akışa gidilir).
/// </summary>
public static class PrayerTimeWindow
{
    /// <summary>Alandan tarih okur. İlk 10 karakter yyyy-MM-dd olmalıdır (saat kısmı varsa yok sayılır).</summary>
    public static bool TryGetDate(string? isoDate, out DateTime date)
    {
        date = default;
        return isoDate is { Length: >= 10 }
               && DateTime.TryParseExact(isoDate.AsSpan(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    /// <summary>
    /// <paramref name="from"/> tarihinden önceki günleri çıkarır. Tarihi okunamayan kayıtlar korunur.
    /// </summary>
    public static List<AwqatSalahModel> From(IEnumerable<AwqatSalahModel> days, DateTime from)
    {
        return days.Where(d => !TryGetDate(d.GregorianDateShortIso8601, out var date) || date >= from.Date).ToList();
    }

    /// <summary>
    /// <paramref name="monthly"/> içinden <paramref name="start"/> gününden başlayan ardışık <paramref name="days"/> günü
    /// sırasıyla döndürür. Bu günlerden biri listede yoksa veya tarihler okunamıyorsa <c>null</c> döner;
    /// çağıran taraf bu durumda yukarı akışa gitmelidir.
    /// </summary>
    public static List<AwqatSalahModel>? Derive(IEnumerable<AwqatSalahModel>? monthly, DateTime start, int days)
    {
        if (monthly is null || days <= 0)
            return null;

        var byDate = new Dictionary<DateTime, AwqatSalahModel>();
        foreach (var item in monthly)
        {
            if (TryGetDate(item.GregorianDateShortIso8601, out var date))
                byDate.TryAdd(date.Date, item);
        }

        var result = new List<AwqatSalahModel>(days);
        for (var i = 0; i < days; i++)
        {
            if (!byDate.TryGetValue(start.Date.AddDays(i), out var item))
                return null;

            result.Add(item);
        }

        return result;
    }
}
