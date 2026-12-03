using DiyanetNamazVakti.Api.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DiyanetNamazVakti.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class IslamicReligiousDaysController : ControllerBase
{
    private readonly IIslamicReligiousDayService _islamicReligiousDayService;

    public IslamicReligiousDaysController(IIslamicReligiousDayService islamicReligiousDayService)
    {
        _islamicReligiousDayService = islamicReligiousDayService;
    }

    /// <summary>
    /// Verilen tarihe denk gelen dini gün veya ay başlangıcı kayıtlarını döner. Tarih gönderilmezse bugün kullanılır.
    /// </summary>
    [HttpGet("ByDay")]
    public async Task<ActionResult<IResult>> ByDay(DateTime? date)
    {
        return new SuccessDataResult<List<IslamicReligiousDayModel>>(await _islamicReligiousDayService.ByDay(date ?? DateTimeHelper.TurkeyToday()));
    }

    /// <summary>
    /// Verilen yıldaki dini gün ve ay başlangıcı kayıtlarını döner.
    /// </summary>
    [HttpGet("ByYear")]
    public async Task<ActionResult<IResult>> ByYear(int year)
    {
        return new SuccessDataResult<List<IslamicReligiousDayModel>>(await _islamicReligiousDayService.ByYear(year));
    }
}
