using DiyanetNamazVakti.Api.Service.Interfaces;

namespace DiyanetNamazVakti.Api.Service.Concrete;

public class DailyContentService : IDailyContentService
{
    private readonly ICacheService _cacheService;
    private readonly IAwqatSalahConnectService _awqatSalahApiService;

    public DailyContentService(ICacheService cacheService, IAwqatSalahConnectService awqatSalahApiService)
    {
        _cacheService = cacheService;
        _awqatSalahApiService = awqatSalahApiService;
    }

    public async Task<DailyContentModel> DailyContent()
    {
        var result = await _cacheService.GetOrCreateAsync("AwqatSalah.DailyContent",
            async () => await _awqatSalahApiService.CallService<DailyContentModel>("/api/DailyContent",
            MethodOption.Get, null, new CancellationToken()),
        DateTimeHelper.EndOfTurkeyDay());


        return result;
    }
}