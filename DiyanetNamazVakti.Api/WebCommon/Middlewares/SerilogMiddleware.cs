using System.Diagnostics;
using DiyanetNamazVakti.Api.WebCommon.Security;
using Serilog.Events;
using ILogger = Serilog.ILogger;

namespace DiyanetNamazVakti.Api.WebCommon.Middlewares;

/// <summary>
/// İstek sonucunu Serilog'a yazar; yalnızca sorunlu istekler loglanır:
/// 4xx → Warning, 5xx → Error. Başarılı (1xx-3xx) istekler yazılmaz.
/// Yakalanmamış istisna varsa Error olarak yazılır ve yeniden fırlatılır (yanıtı <see cref="ExceptionMiddleware"/> üretir).
/// Başlık, gövde ve kimlik bilgisi (API anahtarı) loga yazılmaz.
/// </summary>
public class SerilogMiddleware(RequestDelegate next)
{
    private const string MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    private static readonly ILogger Log = Serilog.Log.ForContext<SerilogMiddleware>();

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        var sw = Stopwatch.StartNew();
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            sw.Stop();
            // Yanıt kodunu ExceptionMiddleware (varsa) üretir; burada yalnızca hata kaydı düşülür.
            Write(context, LogEventLevel.Error, sw, ex);
            throw;
        }

        sw.Stop();
        var statusCode = context.Response.StatusCode;
        if (statusCode >= 500)
            Write(context, LogEventLevel.Error, sw);
        else if (statusCode >= 400)
            Write(context, LogEventLevel.Warning, sw);
    }

    private static void Write(HttpContext context, LogEventLevel level, Stopwatch sw, Exception? ex = null)
    {
        var request = context.Request;

        var log = Log
            .ForContext("ClientIp", IpAddress(context))
            .ForContext("ConnectionId", context.Connection.Id)
            .ForContext("RequestHost", request.Host)
            .ForContext("RequestProtocol", request.Protocol);

        if (ClientAuthContext.GetClientId(context) is { Length: > 0 } clientId)
            log = log.ForContext("ClientId", clientId);
        else if (request.Headers[ClientAuthContext.ClientIdHeader].ToString() is { Length: > 0 } presented)
            log = log.ForContext("ClientId", Sanitize(presented)); // doğrulanmamış; yalnız arama içindir

        if (request.QueryString.HasValue)
            log = log.ForContext("QueryString", request.QueryString.Value);

        if (context.GetEndpoint() is Microsoft.AspNetCore.Routing.RouteEndpoint { RoutePattern.RawText: { Length: > 0 } template })
            log = log.ForContext("RequestEndpoint", "/" + template.TrimStart('/'));

        log.Write(level, ex, MessageTemplate, request.Method, request.Path, context.Response.StatusCode, sw.Elapsed.TotalMilliseconds);
    }

    private static string IpAddress(HttpContext context)
    {
        // ForwardedHeaders etkinse RemoteIpAddress zaten gerçek istemci IP'sidir; ham başlığa güvenilmez.
        return context.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
    }

    private static string Sanitize(string value)
    {
        var trimmed = value.Length > 64 ? value[..64] : value;
        return new string(trimmed.Where(c => !char.IsControl(c)).ToArray());
    }
}
