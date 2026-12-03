using DiyanetNamazVakti.Api.Service.Interfaces;
using DiyanetNamazVakti.Api.WebCommon.Security;
using Microsoft.AspNetCore.Mvc;

namespace DiyanetNamazVakti.Api.Controllers;

// Hız sınırı: RateLimitSettings (Program.cs'te UseConfiguredRateLimiter). Varsayılan kategori "Read"; pahalı uçlar "Heavy" işaretlidir.
[Route("api/[controller]")]
[ApiController]
public class AwqatSalahController : ControllerBase
{
    private readonly IAwqatSalahService _awqatSalahService;
    private readonly IPrayerTimeSettings _prayerTimeSettings;

    public AwqatSalahController(IAwqatSalahService awqatSalahService, IPrayerTimeSettings prayerTimeSettings)
    {
        _awqatSalahService = awqatSalahService;
        _prayerTimeSettings = prayerTimeSettings;
    }

    [HttpGet("Daily/{cityId}")]
    public async Task<ActionResult<IResult>> AwqatSalahDaily(int cityId)
    {
        return new SuccessDataResult<List<AwqatSalahModel>>(await _awqatSalahService.DailyAwqatSalah(cityId));
    }

    [HttpGet("Weekly/{cityId}")]
    public async Task<ActionResult<IResult>> AwqatSalahWeekly(int cityId)
    {
        return new SuccessDataResult<List<AwqatSalahModel>>(await _awqatSalahService.WeeklyAwqatSalah(cityId));
    }

    [HttpGet("Monthly/{cityId}")]
    public async Task<ActionResult<IResult>> AwqatSalahMonthly(int cityId)
    {
        return new SuccessDataResult<List<AwqatSalahModel>>(await _awqatSalahService.MonthlyAwqatSalah(cityId));
    }

    [HttpPost("Yearly")]
    [RateLimitCategory(RateLimitCategory.Heavy)]
    public async Task<ActionResult<IResult>> AwqatSalahDateRange([FromBody] DateRangeFilter filter)
    {
        if (!_prayerTimeSettings.EnableYearlyEndpoint && !ClientAuthContext.HasScope(HttpContext, ClientScopes.Admin))
            return NotFound();

        return new SuccessDataResult<List<AwqatSalahModel>>(await _awqatSalahService.YearlyAwqatSalah(filter));
    }

    [HttpGet("Eid/{cityId}")]
    public async Task<ActionResult<IResult>> AwqatSalahEid(int cityId)
    {
        return new SuccessDataResult<EidAwqatSalahModel>(await _awqatSalahService.EidAwqatSalah(cityId));
    }

    [HttpGet("Ramadan/{cityId}")]
    public async Task<ActionResult<IResult>> AwqatSalahRamadan(int cityId)
    {
        return new SuccessDataResult<List<AwqatSalahModel>>(await _awqatSalahService.RamadanAwqatSalah(cityId));
    }

}
