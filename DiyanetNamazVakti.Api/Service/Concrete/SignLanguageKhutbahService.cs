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
        var cacheKey = typeof(SignLanguageKhutbahService).FullName + ".ByDate." + date.ToString("yyyy-MM-dd");
        var result = await _cacheService.GetOrCreateAsync(cacheKey,
            async () => await _awqatSalahApiService.CallService<SignLanguageKhutbahModel>(
                "/api/SignLanguageKhutbahs/ByDate?date=" + date.ToString("yyyy-MM-dd"),
                MethodOption.Get, null, new CancellationToken()),
            DateTime.Now.ResetTimeToEndOfDay());

        if (result is null)
            _cacheService.Remove(cacheKey);

        return result;
    }
}
