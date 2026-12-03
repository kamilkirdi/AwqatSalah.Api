using DiyanetNamazVakti.Api.Service.Interfaces;

namespace DiyanetNamazVakti.Api.Service.Concrete;

public class IslamicReligiousDayService : IIslamicReligiousDayService
{
    private readonly ICacheService _cacheService;
    private readonly IAwqatSalahConnectService _awqatSalahApiService;

    public IslamicReligiousDayService(ICacheService cacheService, IAwqatSalahConnectService awqatSalahApiService)
    {
        _cacheService = cacheService;
        _awqatSalahApiService = awqatSalahApiService;
    }

    public async Task<List<IslamicReligiousDayModel>> ByDay(DateTime date)
    {
        // Yıllık listeden türetilir: farklı tarihler için Diyanet ByDay kotası tüketilmez.
        var yearly = await ByYear(date.Year);
        return yearly?.Where(x => x.GregorianDate.Date == date.Date).ToList() ?? new List<IslamicReligiousDayModel>();
    }

    public async Task<List<IslamicReligiousDayModel>> ByYear(int year)
    {
        var currentYear = DateTimeHelper.TurkeyToday().Year;
        if (year < currentYear - 1 || year > currentYear + 1)
            throw new InvalidTransactionException(Dictionary.StartDateNotAvailable);

        var cacheKey = "AwqatSalah.IslamicReligiousDays.ByYear." + year;
        var result = await _cacheService.GetOrCreateAsync(cacheKey,
            async () => await _awqatSalahApiService.CallService<List<IslamicReligiousDayModel>>(
                "/api/IslamicReligiousDays/ByYear?year=" + year,
                MethodOption.Get, null, new CancellationToken()),
            DateTimeHelper.EndOfTurkeyDay());


        return result;
    }
}
