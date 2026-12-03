using System.Threading.RateLimiting;
using DiyanetNamazVakti.Api.WebCommon.Security;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.RateLimiting;

namespace DiyanetNamazVakti.Api.WebCommon.Extensions;

/// <summary>
/// İstemci başına hız sınırı (RateLimitSettings). Anahtar: doğrulanmış istemci kimliği, yoksa IP adresi.
/// Yalnızca controller uçlarına uygulanır; OpenAPI/Scalar sayfaları sınırsızdır.
/// Ters vekil arkasında IP'nin doğru görülmesi için ForwardedHeadersSettings'e bakın.
/// </summary>
public static class RateLimitingExtension
{
    public static IServiceCollection AddConfiguredRateLimiter(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(nameof(RateLimitSettings));
        services.Configure<RateLimitSettings>(section);

        var settings = section.Get<RateLimitSettings>() ?? new RateLimitSettings();
        if (!settings.Enabled)
            return services;

        var readLimit = Math.Max(1, settings.ReadPermitLimit);
        var readWindow = TimeSpan.FromSeconds(Math.Max(1, settings.ReadWindowSeconds));
        var heavyLimit = Math.Max(1, settings.HeavyPermitLimit);
        var heavyWindow = TimeSpan.FromSeconds(Math.Max(1, settings.HeavyWindowSeconds));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    context.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

                await ErrorResults.WriteAsync(context.HttpContext, StatusCodes.Status429TooManyRequests, Dictionary.TooManyRequests);
            };

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var endpoint = context.GetEndpoint();
                if (endpoint?.Metadata.GetMetadata<ControllerActionDescriptor>() is null || HttpMethods.IsOptions(context.Request.Method))
                    return RateLimitPartition.GetNoLimiter("none");

                var category = endpoint.Metadata.GetMetadata<RateLimitCategoryAttribute>()?.Category ?? RateLimitCategory.Read;
                var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                var client = ClientAuthContext.GetClientId(context) is { } id
                    ? (settings.PartitionByIp ? $"client:{id}|ip:{ip}" : $"client:{id}")
                    : $"ip:{ip}";

                var heavy = category == RateLimitCategory.Heavy;
                return RateLimitPartition.GetSlidingWindowLimiter((heavy ? "heavy|" : "read|") + client, _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = heavy ? heavyLimit : readLimit,
                    Window = heavy ? heavyWindow : readWindow,
                    SegmentsPerWindow = 4,
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            });
        });

        return services;
    }

    public static IApplicationBuilder UseConfiguredRateLimiter(this WebApplication app)
    {
        if (app.Services.GetRequiredService<IOptions<RateLimitSettings>>().Value.Enabled)
            app.UseRateLimiter();

        return app;
    }
}
