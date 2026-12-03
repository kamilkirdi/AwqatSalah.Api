using DiyanetNamazVakti.Api.Service.Interfaces;

namespace DiyanetNamazVakti.Api.Service.Concrete;

public class AwqatSalahService : IAwqatSalahService
{
    /// <summary>Tarih aralığı sorgusunda izin verilen en fazla gün farkı.</summary>
    private const int MaxDateRangeDays = 366;

    /// <summary>Aylık vakitler bu süreden eskiyse yukarı akıştan yenilenir (gün sonunda silinmez).</summary>
    private static readonly TimeSpan MonthlyMaxAge = TimeSpan.FromDays(7);

    /// <summary>Yenileme başarısız olsa bile bayat verinin en fazla bu kadar sunulacağı kesin sınır.</summary>
    private static readonly TimeSpan MonthlyHardExpiry = TimeSpan.FromDays(14);

    /// <summary>Bayram vakitlerinin gün sonu yenilemesi, tüm şehirler aynı anda düşmesin diye bu süreye yayılır.</summary>
    private static readonly TimeSpan EidRefreshJitter = TimeSpan.FromMinutes(30);

    private readonly IAwqatSalahSettings _namazVaktiSettings;
    private readonly ICacheService _cacheService;
    private readonly IAwqatSalahConnectService _awqatSalahApiService;
    private readonly IPlaceService _placeService;
    private readonly PrayerTimeSettings _prayerTimeSettings;

    public AwqatSalahService(IAwqatSalahSettings namazVaktiSettings, ICacheService cacheService, IAwqatSalahConnectService awqatSalahApiService,
        IPlaceService placeService, IOptions<PrayerTimeSettings> prayerTimeSettings)
    {
        _namazVaktiSettings = namazVaktiSettings;
        _cacheService = cacheService;
        _awqatSalahApiService = awqatSalahApiService;
        _placeService = placeService;
        _prayerTimeSettings = prayerTimeSettings.Value;
    }

    /// <summary>
    /// Geçersiz (ya da kapsam dışı) şehir kimliği yukarı akış kotasını tüketmesin diye, yukarı akışa çıkmadan önce doğrulanır.
    /// </summary>
    private async Task EnsureCityAllowed(int cityId)
    {
        if (!await _placeService.IsCityAllowed(cityId))
            throw new InvalidTransactionException(Dictionary.InvalidCityId);
    }

    public async Task<List<AwqatSalahModel>> DailyAwqatSalah(int cityId)
    {
        await EnsureCityAllowed(cityId);

        // Önce aylık kayıttan türet: ek bellek ve yukarı akış isteği gerekmez.
        if (_prayerTimeSettings.DeriveDailyAndWeeklyFromMonthly)
        {
            var derived = PrayerTimeWindow.Derive(await GetMonthly(cityId), DateTimeHelper.TurkeyToday(), 1);
            if (derived is not null)
                return derived;
        }

        return await _cacheService.GetOrCreateAsync("AwqatSalah.Daily." + cityId,
            async () => await _awqatSalahApiService.CallService<List<AwqatSalahModel>>("/api/PrayerTime/Daily/" + cityId,
            MethodOption.Get, null, new CancellationToken()),
        DateTimeHelper.EndOfTurkeyDay());
    }

    public async Task<List<AwqatSalahModel>> MonthlyAwqatSalah(int cityId)
    {
        await EnsureCityAllowed(cityId);
        return await GetMonthly(cityId);
    }

    private async Task<List<AwqatSalahModel>?> GetMonthly(int cityId)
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
        return PrayerTimeWindow.From(days, DateTimeHelper.TurkeyToday().AddDays(-1));
    }

    public async Task<List<AwqatSalahModel>> YearlyAwqatSalah(DateRangeFilter dateRange)
    {
        await EnsureCityAllowed(dateRange.CityId);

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
        await EnsureCityAllowed(cityId);

        // Bugünden başlayan 7 gün, aylık kayıttan türetilir; gün eksikse yukarı akışa gidilir.
        if (_prayerTimeSettings.DeriveDailyAndWeeklyFromMonthly)
        {
            var derived = PrayerTimeWindow.Derive(await GetMonthly(cityId), DateTimeHelper.TurkeyToday(), 7);
            if (derived is not null)
                return derived;
        }

        return await _cacheService.GetOrCreateAsync("AwqatSalah.Weekly." + cityId,
             async () => await _awqatSalahApiService.CallService<List<AwqatSalahModel>>("/api/PrayerTime/Weekly/" + cityId,
             MethodOption.Get, null, new CancellationToken()),
        DateTimeHelper.EndOfTurkeyDay());
    }

    public async Task<List<AwqatSalahModel>> RamadanAwqatSalah(int cityId)
    {
        await EnsureCityAllowed(cityId);

        var result = await _cacheService.GetOrCreateAsync("AwqatSalah.Ramadan." + cityId,
             async () => await _awqatSalahApiService.CallService<List<AwqatSalahModel>>("/api/PrayerTime/Ramadan/" + cityId,
             MethodOption.Get, null, new CancellationToken()));

        return result;
    }

    public async Task<EidAwqatSalahModel> EidAwqatSalah(int cityId)
    {
        await EnsureCityAllowed(cityId);

        var result = await _cacheService.GetOrCreateAsync("AwqatSalah.Eid." + cityId,
             async () => await _awqatSalahApiService.CallService<EidAwqatSalahModel>("/api/PrayerTime/Eid/" + cityId,
             MethodOption.Get, null, new CancellationToken()),
        DateTimeHelper.EndOfTurkeyDay(EidRefreshJitter));

        return result;
    }
}
