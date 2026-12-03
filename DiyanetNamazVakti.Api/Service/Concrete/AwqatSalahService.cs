using DiyanetNamazVakti.Api.Service.Interfaces;

namespace DiyanetNamazVakti.Api.Service.Concrete;

public class AwqatSalahService : IAwqatSalahService
{
    /// <summary>Tarih aralığı sorgusunda izin verilen en fazla gün farkı.</summary>
    private const int MaxDateRangeDays = 366;

    private readonly IAwqatSalahSettings _namazVaktiSettings;
    private readonly ICacheService _cacheService;
    private readonly IAwqatSalahConnectService _awqatSalahApiService;

    public AwqatSalahService(IAwqatSalahSettings namazVaktiSettings, ICacheService cacheService, IAwqatSalahConnectService awqatSalahApiService)
    {
        _namazVaktiSettings = namazVaktiSettings;
        _cacheService = cacheService;
        _awqatSalahApiService = awqatSalahApiService;
    }

    public async Task<List<AwqatSalahModel>> DailyAwqatSalah(int cityId)
    {
        var result = await _cacheService.GetOrCreateAsync("AwqatSalah.Daily." + cityId,
            async () => await _awqatSalahApiService.CallService<List<AwqatSalahModel>>("/api/PrayerTime/Daily/" + cityId,
            MethodOption.Get, null, new CancellationToken()),
        DateTimeHelper.EndOfTurkeyDay());


        return result;
    }

    /// <summary>Aylık vakitler bu süreden eskiyse yukarı akıştan yenilenir (gün sonunda silinmez).</summary>
    private static readonly TimeSpan MonthlyMaxAge = TimeSpan.FromDays(7);

    /// <summary>Yenileme başarısız olsa bile bayat verinin en fazla bu kadar sunulacağı kesin sınır.</summary>
    private static readonly TimeSpan MonthlyHardExpiry = TimeSpan.FromDays(14);

    public async Task<List<AwqatSalahModel>> MonthlyAwqatSalah(int cityId)
    {
        var cached = await _cacheService.GetOrCreateAsync("AwqatSalah.Monthly." + cityId,
            async () =>
            {
                var data = await _awqatSalahApiService.CallService<List<AwqatSalahModel>>("/api/PrayerTime/Monthly/" + cityId,
                    MethodOption.Get, null, new CancellationToken());
                return data is null ? null! : new TimestampedValue<List<AwqatSalahModel>>(data, DateTime.UtcNow);
            },
            DateTime.Now.Add(MonthlyHardExpiry),
            isStale: entry => DateTime.UtcNow - entry.FetchedAtUtc > MonthlyMaxAge);

        return cached is null ? null : FromYesterday(cached.Value);
    }

    /// <summary>
    /// Önbellekteki aylık liste birkaç gün öncesinden kalmış olabilir; yukarı akışın penceresi gibi
    /// (dünden itibaren) yalnızca geçmemiş günleri döndürür. Tarih okunamayan kayıtlar korunur.
    /// </summary>
    private static List<AwqatSalahModel> FromYesterday(List<AwqatSalahModel> days)
    {
        var from = DateTimeHelper.TurkeyToday().AddDays(-1);
        return days.Where(d =>
            !DateTime.TryParse(d.GregorianDateShortIso8601, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            || date.Date >= from).ToList();
    }

    public async Task<List<AwqatSalahModel>> YearlyAwqatSalah(DateRangeFilter dateRange)
    {
        if (dateRange.StartDate > dateRange.EndDate)
            throw new InvalidTransactionException(Dictionary.StartDateNotAvailable);

        // Anahtar yalnızca tarihi içerdiği için yukarı akışa da yalnızca tarih gönderilir (saat kısmı tutarsızlık yaratmasın).
        var filter = new DateRangeFilter { CityId = dateRange.CityId, StartDate = dateRange.StartDate.Date, EndDate = dateRange.EndDate.Date };

        // İstemci keyfi uzunlukta aralık seçerek önbelleği şişirmesin.
        if ((filter.EndDate - filter.StartDate).TotalDays > MaxDateRangeDays)
            throw new InvalidTransactionException(Dictionary.DateRangeTooLong);

        var cacheKey = "AwqatSalah.Yearly." + filter.CityId + "." + filter.StartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "." + filter.EndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        // Geçmişte kalan aralıkların verisi değişmez: gün sonunda değil, uzun süre saklanır.
        var expires = filter.EndDate.ResetTimeToEndOfDay();
        if (expires <= DateTime.Now)
            expires = DateTime.Now.AddDays(30);

        var result = await _cacheService.GetOrCreateAsync(cacheKey,
            async () => await _awqatSalahApiService.CallService<List<AwqatSalahModel>>("/api/PrayerTime/DateRange",
                   MethodOption.Post, filter, new CancellationToken()),
        expires);


        return result;
    }

    public async Task<List<AwqatSalahModel>> WeeklyAwqatSalah(int cityId)
    {
        var result = await _cacheService.GetOrCreateAsync("AwqatSalah.Weekly." + cityId,
             async () => await _awqatSalahApiService.CallService<List<AwqatSalahModel>>("/api/PrayerTime/Weekly/" + cityId,
             MethodOption.Get, null, new CancellationToken()),
        DateTimeHelper.EndOfTurkeyDay());


        return result;
    }
    public async Task<List<AwqatSalahModel>> RamadanAwqatSalah(int cityId)
    {
        var result = await _cacheService.GetOrCreateAsync("AwqatSalah.Ramadan." + cityId,
             async () => await _awqatSalahApiService.CallService<List<AwqatSalahModel>>("/api/PrayerTime/Ramadan/" + cityId,
             MethodOption.Get, null, new CancellationToken()));

        return result;
    }

    public async Task<EidAwqatSalahModel> EidAwqatSalah(int cityId)
    {
        var result = await _cacheService.GetOrCreateAsync("AwqatSalah.Eid." + cityId,
             async () => await _awqatSalahApiService.CallService<EidAwqatSalahModel>("/api/PrayerTime/Eid/" + cityId,
             MethodOption.Get, null, new CancellationToken()),
        DateTimeHelper.EndOfTurkeyDay());


        return result;
    }
}