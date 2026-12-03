using System.Net.Http.Headers;
using DiyanetNamazVakti.Api.Service.Interfaces;

namespace DiyanetNamazVakti.Api.WebCommon.Extensions;

/// <summary>
/// Uygulamanın kendi ayar, önbellek, servis ve controller kayıtları.
/// </summary>
public static class ServiceRegistrationExtension
{
    /// <summary>Diyanet AwqatSalah API ayarları, HTTP istemcisi ve bağlantı servisi.</summary>
    public static IServiceCollection AddAwqatSalahClient(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(nameof(AwqatSalahSettings));
        services.Configure<AwqatSalahSettings>(section);
        services.AddSingleton<IAwqatSalahSettings>(sp => sp.GetRequiredService<IOptions<AwqatSalahSettings>>().Value);

        services.AddHttpClient("AwqatSalahApi", client =>
        {
            client.BaseAddress = new Uri(section.Get<AwqatSalahSettings>()!.ApiUri);
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        });

        services.AddScoped<IAwqatSalahConnectService, AwqatSalahApiService>();

        return services;
    }

    /// <summary>Bu API'nin davranış ayarları.</summary>
    public static IServiceCollection AddApiSettings(this IServiceCollection services, IConfiguration configuration)
    {
        // Yönetim uçları için UserName/SecretCode; boşsa yönetim uçları kapalı.
        services.Configure<MyApiClientSettings>(configuration.GetSection(nameof(MyApiClientSettings)));
        services.AddSingleton<IMyApiClientSettings>(sp => sp.GetRequiredService<IOptions<MyApiClientSettings>>().Value);

        // İsteğe bağlı istemci kimlik doğrulaması (ClientAuthSettings: Mode = None | ApiKey).
        services.Configure<ClientAuthSettings>(configuration.GetSection(nameof(ClientAuthSettings)));

        // Şehir doğrulaması ve isteğe bağlı ülke/şehir kısıtı.
        services.Configure<PlaceSettings>(configuration.GetSection(nameof(PlaceSettings)));

        // Vakit türetme davranışı.
        services.Configure<PrayerTimeSettings>(configuration.GetSection(nameof(PrayerTimeSettings)));
        services.AddSingleton<IPrayerTimeSettings>(sp => sp.GetRequiredService<IOptions<PrayerTimeSettings>>().Value);

        return services;
    }

    /// <summary>Boyut sınırlı bellek önbelleği (CacheSettings).</summary>
    public static IServiceCollection AddConfiguredCache(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(nameof(CacheSettings));
        services.Configure<CacheSettings>(section);
        services.AddSingleton<ICacheSettings>(sp => sp.GetRequiredService<IOptions<CacheSettings>>().Value);

        services.AddMemoryCache(options =>
        {
            var maxEntries = section.Get<CacheSettings>()?.MaxEntries ?? 0;
            options.SizeLimit = CacheSettings.ResolveMaxEntries(maxEntries);
        });
        services.AddSingleton<ICacheService, MemoryCacheService>();

        return services;
    }

    /// <summary>İş katmanı servisleri.</summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddTransient<IPlaceService, PlaceService>();
        services.AddTransient<IDailyContentService, DailyContentService>();
        services.AddTransient<IAwqatSalahService, AwqatSalahService>();
        services.AddTransient<IQuotaService, QuotaService>();
        services.AddTransient<IIslamicReligiousDayService, IslamicReligiousDayService>();
        services.AddTransient<ISignLanguageKhutbahService, SignLanguageKhutbahService>();

        return services;
    }

    /// <summary>
    /// Controller'lar ve model doğrulama hatalarının ortak biçimi.
    /// Kimlik doğrulama ClientAuthSettings ile yapılandırılır (filtre eklemeye gerek yok);
    /// yönetim uçları (Cache, Quota) [AdminEndpoint] ile ayrıca korunur.
    /// </summary>
    public static IServiceCollection AddConfiguredControllers(this IServiceCollection services)
    {
        services
            .AddControllers()
            .ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var errors = context.ModelState.Where(e => e.Value.Errors.Count > 0).Select(e => new ValidationErrorModel
                    {
                        Name = e.Key,
                        Message = e.Value.Errors.First().ErrorMessage
                    }).ToList();
                    throw new ValidationException(JsonSerializer.Serialize<List<ValidationErrorModel>>(errors));
                };
            });

        return services;
    }
}
