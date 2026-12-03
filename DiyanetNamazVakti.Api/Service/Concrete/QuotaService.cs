using DiyanetNamazVakti.Api.Service.Interfaces;

namespace DiyanetNamazVakti.Api.Service.Concrete;

public class QuotaService : IQuotaService
{
    private readonly IAwqatSalahConnectService _awqatSalahApiService;

    public QuotaService(IAwqatSalahConnectService awqatSalahApiService)
    {
        _awqatSalahApiService = awqatSalahApiService;
    }

    // Kullanım sayacı anlık olduğu için önbelleğe alınmaz.
    public async Task<UserQuotaSummaryModel> MyQuotaUsage(bool includeUnused)
    {
        return await _awqatSalahApiService.CallService<UserQuotaSummaryModel>(
            "/api/Quota/My?includeUnused=" + (includeUnused ? "true" : "false"),
            MethodOption.Get, null, new CancellationToken());
    }
}
