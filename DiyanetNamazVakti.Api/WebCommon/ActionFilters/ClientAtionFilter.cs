using DiyanetNamazVakti.Api.WebCommon.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DiyanetNamazVakti.Api.WebCommon.ActionFilters;

/// <summary>
/// Yönetim uçlarını (bkz. <see cref="AdminEndpointAttribute"/>) koruyan filtre. Şu yollardan biriyle geçilir:
/// <list type="number">
/// <item><c>admin</c> kapsamlı bir API istemcisi (ClientAuthSettings, X-Client-Id + X-Api-Key).</item>
/// <item>MyApiClientSettings'teki UserName ve SecretCode ile eşleşen <c>UserName</c> ve <c>SecretCode</c> başlıkları.</item>
/// </list>
/// Güvenli varsayılan: UserName/SecretCode boşsa ya da örnek değerlerde duruyorsa ikinci yol kapalıdır; hiçbir başlık
/// kabul edilmez. Başlık adları büyük/küçük harfe duyarsızdır (HTTP/2 başlıkları küçük harfle gönderir) ve
/// değerler sabit zamanlı karşılaştırılır.
/// </summary>
public class ClientAtionFilter : IAsyncActionFilter
{
    private const string UserNameHeader = "UserName";
    private const string SecretCodeHeader = "SecretCode";

    private readonly IMyApiClientSettings _myApiClientSettings;
    private readonly ClientAuthSettings _clientAuthSettings;
    private readonly ILogger<ClientAtionFilter> _logger;

    public ClientAtionFilter(IMyApiClientSettings myApiClientSettings, IOptions<ClientAuthSettings> clientAuthSettings, ILogger<ClientAtionFilter> logger)
    {
        _myApiClientSettings = myApiClientSettings;
        _clientAuthSettings = clientAuthSettings.Value;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;

        // 1) admin kapsamlı API istemcisi (ClientAuthMiddleware doğrulamıştır).
        if (ClientAuthContext.HasScope(http, ClientScopes.Admin))
        {
            await next();
            return;
        }

        // 2) UserName / SecretCode başlıkları. Yapılandırılmamışsa bu yol tamamen kapalıdır.
        if (!_myApiClientSettings.IsConfigured())
        {
            if (ClientAuthContext.GetClientId(http) is not null)
                context.Result = ErrorResults.Json(StatusCodes.Status403Forbidden, Dictionary.AccessDenied);
            else if (_clientAuthSettings.IsEnabled)
                context.Result = ErrorResults.Json(StatusCodes.Status401Unauthorized, Dictionary.AccessDenied);
            else
                context.Result = new NotFoundResult();
            return;
        }

        var headers = http.Request.Headers;
        var userName = headers[UserNameHeader].ToString();
        var secretCode = headers[SecretCodeHeader].ToString();

        if (string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(secretCode))
        {
            context.Result = ErrorResults.Json(StatusCodes.Status401Unauthorized, Dictionary.AccessDenied);
            return;
        }

        // '&' (kısa devre yok): iki karşılaştırma da her zaman yapılır.
        var isAuthorized = SecretComparer.FixedTimeEquals(userName, _myApiClientSettings.UserName)
                           & SecretComparer.FixedTimeEquals(secretCode, _myApiClientSettings.SecretCode);

        if (!isAuthorized)
        {
            _logger.LogWarning("Yönetim ucu için geçersiz kimlik bilgisi. IP: {Ip}, Uç: {Path}",
                http.Connection.RemoteIpAddress, http.Request.Path);
            context.Result = ErrorResults.Json(StatusCodes.Status403Forbidden, Dictionary.AccessDenied);
            return;
        }

        await next();
    }
}
