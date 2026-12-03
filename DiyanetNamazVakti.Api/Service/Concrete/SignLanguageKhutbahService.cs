using DiyanetNamazVakti.Api.Service.Interfaces;

namespace DiyanetNamazVakti.Api.Service.Concrete;

public class SignLanguageKhutbahService : ISignLanguageKhutbahService
{
    private readonly ICacheService _cacheService;
    private readonly IAwqatSalahConnectService _awqatSalahApiService;

    public SignLanguageKhutbahService(ICacheService cacheService, IAwqatSalahConnectService awqatSalahApiService)
    {
        _cacheService = cacheService;
        _awqatSalahApiService = awqatSalahApiService;
    }

    public async Task<SignLanguageKhutbahModel> ByDate(DateTime date)
    {
        // Uç haftalık (Pazartesi-Pazar) çalıştığı için hafta başına yuvarlanır; rastgele geçmiş tarihlerle kota tüketilmesi engellenir.
        var targetMonday = StartOfWeekMonday(date.Date);
        var currentMonday = StartOfWeekMonday(DateTimeHelper.TurkeyToday());
        if (targetMonday < currentMonday.AddDays(-21) || targetMonday > currentMonday.AddDays(7))
            throw new InvalidTransactionException(Dictionary.StartDateNotAvailable);

        var weekKey = targetMonday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var cacheKey = "AwqatSalah.SignLanguageKhutbahs.ByDate." + weekKey;
        var result = await _cacheService.GetOrCreateAsync(cacheKey,
            async () => await _awqatSalahApiService.CallService<SignLanguageKhutbahModel>(
                "/api/SignLanguageKhutbahs/ByDate?date=" + weekKey,
                MethodOption.Get, null, new CancellationToken()),
            DateTimeHelper.EndOfTurkeyDay());


        return result;
    }

    private static DateTime StartOfWeekMonday(DateTime date)
    {
        var diff = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-diff);
    }
}
