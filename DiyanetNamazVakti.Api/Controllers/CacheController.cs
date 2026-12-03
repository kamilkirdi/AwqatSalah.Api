using DiyanetNamazVakti.Api.WebCommon.Security;
using Microsoft.AspNetCore.Mvc;

namespace DiyanetNamazVakti.Api.Controllers;

/// <summary>
/// Yönetim uçları. Erişim: admin kapsamlı API istemcisi (ClientAuthSettings) ya da UserName ve SecretCode başlıkları
/// (MyApiClientSettings). İkisi de tanımlı değilse uçlar kapalıdır (404).
/// </summary>
[Route("api/[controller]")]
[ApiController]
[AdminEndpoint]
[RateLimitCategory(RateLimitCategory.Heavy)]
public class CacheController : ControllerBase
{
    private readonly ICacheService _cacheService;
    private readonly ILogger<CacheController> _logger;

    public CacheController(ICacheService cacheService, ILogger<CacheController> logger)
    {
        _cacheService = cacheService;
        _logger = logger;
    }

    /// <summary>Önbelleği temizler. Durum değiştirdiği için POST veya DELETE ile çağrılmalıdır.</summary>
    [HttpPost("ClearCache")]
    [HttpDelete("ClearCache")]
    public ActionResult<IResult> ClearCache()
    {
        _cacheService.Clear();
        return new SuccessDataResult<bool>(true);
    }

    /// <summary>
    /// ESKİ BİÇİM: GET ile önbellek temizleme. Yalnızca geriye uyumluluk için duruyor, bir sonraki sürümde kaldırılacak.
    /// Ön yükleme/tarayıcı gibi araçlar GET isteklerini kendiliğinden tekrarlayabildiği için POST veya DELETE kullanın.
    /// </summary>
    [HttpGet("ClearCache")]
    [Obsolete("GET ile önbellek temizleme kullanımdan kalkıyor. POST veya DELETE /api/Cache/ClearCache kullanın.")]
    public ActionResult<IResult> ClearCacheLegacyGet()
    {
        _logger.LogWarning("GET /api/Cache/ClearCache kullanımdan kalkıyor; POST veya DELETE kullanın. IP: {Ip}", HttpContext.Connection.RemoteIpAddress);
        Response.Headers["Deprecation"] = "true";
        Response.Headers["Warning"] = "299 - \"GET /api/Cache/ClearCache is deprecated; use POST or DELETE\"";

        _cacheService.Clear();
        return new SuccessDataResult<bool>(true);
    }

    [HttpGet("GetCacheNames")]
    public ActionResult<IResult> GetCacheName()
    {
        return new SuccessDataResult<List<string>>(_cacheService.GetAllKeys());
    }
}
