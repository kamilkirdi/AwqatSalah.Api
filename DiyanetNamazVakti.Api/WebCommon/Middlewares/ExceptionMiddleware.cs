using System.Net;

namespace DiyanetNamazVakti.Api.WebCommon.Middlewares;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext httpContext)
    {
        try
        {
            await _next(httpContext);
        }
        catch (Exception ex)
        {
            if (httpContext.Response.HasStarted)
                throw;

            await HandleExceptionAsync(httpContext, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        HttpStatusCode statusCode;
        string message = ex.Message;

        var exceptionType = ex.GetType();

        if (ex is CacheTypeMismatchException)
        {
            // Programlama hatası: ayrıntı (önbellek anahtarı, tür adları) istemciye gösterilmez.
            statusCode = HttpStatusCode.InternalServerError;
            message = Dictionary.SomethingWentWrong;
            _logger.LogError(ex, "Önbellek tür uyuşmazlığı.");
        }
        else if (ex is BaseApplicationException)
        {
            // İş kuralı ihlali (örn. geçersiz tarih aralığı, geçersiz şehir): mesaj kullanıcıya gösterilir.
            statusCode = HttpStatusCode.BadRequest;
        }
        else if (exceptionType == typeof(ValidationException))
        {
            statusCode = HttpStatusCode.NotAcceptable;
        }
        else if (exceptionType == typeof(InvalidOperationException))
        {
            statusCode = HttpStatusCode.NotFound;
        }
        else if (exceptionType == typeof(UnauthorizedAccessException))
        {
            statusCode = HttpStatusCode.Unauthorized;
        }
        else if (exceptionType == typeof(BadHttpRequestException))
        {
            statusCode = HttpStatusCode.Unauthorized;
        }
        else
        {
            statusCode = HttpStatusCode.BadRequest;
            message = Dictionary.SomethingWentWrong;
            _logger.LogError(ex, "İşlenmeyen hata: {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;
        await context.Response.WriteAsync(new ErrorDetails()
        {
            StatusCode = context.Response.StatusCode,
            Message = message
        }.ToString());
    }
}
