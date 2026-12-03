using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace DiyanetNamazVakti.Api.WebCommon.Extensions;

/// <summary>CORS, vekil başlıkları ve açılışta güvenlik durumu bildirimi.</summary>
public static class SecurityExtension
{
    /// <summary>
    /// CORS: CorsSettings:AllowedOrigins doluysa yalnızca o kaynaklar, "*" ise hepsi; boşsa Development'ta hepsi,
    /// diğer ortamlarda hiçbiri (yalnızca aynı kaynak). Sunucudan sunucuya çağrılar CORS'tan etkilenmez.
    /// </summary>
    public static IServiceCollection AddConfiguredCors(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var origins = GetCorsOrigins(configuration);

        services.AddCors(options => options.AddDefaultPolicy(policy =>
        {
            if (origins.Contains("*") || (origins.Count == 0 && environment.IsDevelopment()))
                policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
            else if (origins.Count > 0)
                policy.WithOrigins(origins.ToArray()).AllowAnyHeader().AllowAnyMethod();
            // Aksi halde hiçbir kaynak eklenmez: tarayıcıdaki başka kaynaklı istekler engellenir.
        }));

        return services;
    }

    public static IServiceCollection AddConfiguredForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(nameof(ForwardedHeadersSettings)).Get<ForwardedHeadersSettings>();
        if (settings is not { Enabled: true })
            return services;

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            // Tanım yoksa ASP.NET Core varsayılanı geçerli kalır: yalnızca loopback vekiline güvenilir.
            if (settings.KnownProxies.Count == 0 && settings.KnownNetworks.Count == 0)
                return;

            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();

            foreach (var proxy in settings.KnownProxies)
                options.KnownProxies.Add(IPAddress.Parse(proxy));

            foreach (var network in settings.KnownNetworks)
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        });

        return services;
    }

    public static IApplicationBuilder UseConfiguredForwardedHeaders(this WebApplication app)
    {
        var settings = app.Configuration.GetSection(nameof(ForwardedHeadersSettings)).Get<ForwardedHeadersSettings>();
        if (settings is { Enabled: true })
            app.UseForwardedHeaders();

        return app;
    }

    /// <summary>Açılışta güvenlik ayarlarının özetini loglar (gizli değerleri yazmaz).</summary>
    public static void LogSecurityState(this WebApplication app)
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Security");
        var myApi = app.Services.GetRequiredService<IMyApiClientSettings>();
        var clientAuth = app.Services.GetRequiredService<IOptions<ClientAuthSettings>>().Value;

        var hasAdminClient = clientAuth.IsEnabled && clientAuth.Clients.Any(c =>
            c.Scopes.Any(s => string.Equals(s, ClientScopes.Admin, StringComparison.OrdinalIgnoreCase)));

        if (!myApi.IsConfigured() && !hasAdminClient)
        {
            logger.LogWarning("Yönetim uçları (Cache/ClearCache, Cache/GetCacheNames, Quota/My) KAPALI: MyApiClientSettings:UserName ve SecretCode " +
                              "boş ya da örnek değerde, admin kapsamlı istemci de yok. Açmak için değerleri ortam değişkeni veya user-secrets ile verin.");
        }
        else if (myApi.IsConfigured() && (myApi.SecretCode?.Length ?? 0) < 16)
        {
            logger.LogWarning("MyApiClientSettings:SecretCode çok kısa; en az 16 karakterlik rastgele bir değer kullanın.");
        }

        if (!clientAuth.IsEnabled)
        {
            logger.LogInformation("İstemci kimlik doğrulaması kapalı (ClientAuthSettings:Mode=None). Bu API sizin Diyanet hesabınızla çalışır; " +
                                  "internete açacaksanız Mode=ApiKey kullanın.");
        }

        if (!app.Environment.IsDevelopment() && GetCorsOrigins(app.Configuration).Count == 0)
        {
            logger.LogInformation("CORS: CorsSettings:AllowedOrigins boş; tarayıcıdaki başka kaynaklı istekler engellenir. " +
                                  "Web arayüzünüz varsa kaynağını ekleyin.");
        }
    }

    private static List<string> GetCorsOrigins(IConfiguration configuration)
    {
        return configuration.GetSection(nameof(CorsSettings)).Get<CorsSettings>()?.AllowedOrigins
                   .Where(o => !string.IsNullOrWhiteSpace(o)).Select(o => o.Trim()).ToList()
               ?? new List<string>();
    }
}
