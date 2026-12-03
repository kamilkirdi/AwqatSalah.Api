namespace DiyanetNamazVakti.Api.Service.Interfaces;

public interface IQuotaService
{
    Task<UserQuotaSummaryModel> MyQuotaUsage(bool includeUnused);
}
