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
        var cacheKey = "AwqatSalah.IslamicReligiousDays.ByDay." + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var result = await _cacheService.GetOrCreateAsync(cacheKey,
            async () => await _awqatSalahApiService.CallService<List<IslamicReligiousDayModel>>(
                "/api/IslamicReligiousDays/ByDay?date=" + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                MethodOption.Get, null, new CancellationToken()),
            DateTimeHelper.EndOfTurkeyDay());


        return result;
    }

    public async Task<List<IslamicReligiousDayModel>> ByYear(int year)
    {
        var cacheKey = "AwqatSalah.IslamicReligiousDays.ByYear." + year;
        var result = await _cacheService.GetOrCreateAsync(cacheKey,
            async () => await _awqatSalahApiService.CallService<List<IslamicReligiousDayModel>>(
                "/api/IslamicReligiousDays/ByYear?year=" + year,
                MethodOption.Get, null, new CancellationToken()),
            DateTimeHelper.EndOfTurkeyDay());


        return result;
    }
}
