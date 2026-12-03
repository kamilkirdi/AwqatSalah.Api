using DiyanetNamazVakti.Api.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DiyanetNamazVakti.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class QuotaController : ControllerBase
{
    private readonly IQuotaService _quotaService;

    public QuotaController(IQuotaService quotaService)
    {
        _quotaService = quotaService;
    }

    /// <summary>
    /// Kota kullanım özetini döner.
    /// </summary>
    /// <param name="includeUnused">
    /// true verilirse bu periyotta hiç kullanılmayan kotalar da listelenir.
    /// Varsayılan olarak yalnızca kullanım olan kotalar döner.
    /// </param>
    [HttpGet("My")]
    public async Task<ActionResult<IResult>> My([FromQuery] bool includeUnused = false)
    {
        return new SuccessDataResult<UserQuotaSummaryModel>(await _quotaService.MyQuotaUsage(includeUnused));
    }
}
