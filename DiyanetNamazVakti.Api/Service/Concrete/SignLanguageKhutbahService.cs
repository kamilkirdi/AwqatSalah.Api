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
        var cacheKey = "AwqatSalah.SignLanguageKhutbahs.ByDate." + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var result = await _cacheService.GetOrCreateAsync(cacheKey,
            async () => await _awqatSalahApiService.CallService<SignLanguageKhutbahModel>(
                "/api/SignLanguageKhutbahs/ByDate?date=" + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                MethodOption.Get, null, new CancellationToken()),
            DateTimeHelper.EndOfTurkeyDay());


        return result;
    }
}
