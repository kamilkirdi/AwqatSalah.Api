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
        var cacheKey = typeof(IslamicReligiousDayService).FullName + ".ByDay." + date.ToString("yyyy-MM-dd");
        var result = await _cacheService.GetOrCreateAsync(cacheKey,
            async () => await _awqatSalahApiService.CallService<List<IslamicReligiousDayModel>>(
                "/api/IslamicReligiousDays/ByDay?date=" + date.ToString("yyyy-MM-dd"),
                MethodOption.Get, null, new CancellationToken()),
            DateTime.Now.ResetTimeToEndOfDay());

        if (result is null)
            _cacheService.Remove(cacheKey);

        return result;
    }

    public async Task<List<IslamicReligiousDayModel>> ByYear(int year)
    {
        var cacheKey = typeof(IslamicReligiousDayService).FullName + ".ByYear." + year;
        var result = await _cacheService.GetOrCreateAsync(cacheKey,
            async () => await _awqatSalahApiService.CallService<List<IslamicReligiousDayModel>>(
                "/api/IslamicReligiousDays/ByYear?year=" + year,
                MethodOption.Get, null, new CancellationToken()),
            DateTime.Now.ResetTimeToEndOfDay());

        if (result is null)
            _cacheService.Remove(cacheKey);

        return result;
    }
}
