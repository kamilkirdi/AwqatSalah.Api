using DiyanetNamazVakti.Api.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DiyanetNamazVakti.Api.Controllers;

/// <summary>
/// İşaret diliyle anlatılan cuma hutbesi videoları.
/// </summary>
[Route("api/[controller]")]
[ApiController]
public class SignLanguageKhutbahsController : ControllerBase
{
    private readonly ISignLanguageKhutbahService _signLanguageKhutbahService;

    public SignLanguageKhutbahsController(ISignLanguageKhutbahService signLanguageKhutbahService)
    {
        _signLanguageKhutbahService = signLanguageKhutbahService;
    }

    /// <summary>
    /// Verilen tarihin içinde bulunduğu haftanın (Pazartesi-Pazar) cuma hutbesi videosunu döner.
    /// Tarih gönderilmezse bugün kullanılır.
    /// </summary>
    [HttpGet("ByDate")]
    public async Task<ActionResult<IResult>> ByDate(DateTime? date)
    {
        var khutbah = await _signLanguageKhutbahService.ByDate(date ?? DateTimeHelper.TurkeyToday());

        if (khutbah is null)
            return new Result(false, "Kayıt bulunamadı.");

        return new SuccessDataResult<SignLanguageKhutbahModel>(khutbah);
    }
}
