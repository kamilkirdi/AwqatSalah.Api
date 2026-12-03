using System.Net.Http.Headers;
using Asp.Versioning.ApiExplorer;
using DiyanetNamazVakti.Api.Service.Concrete;
using DiyanetNamazVakti.Api.Service.Interfaces;
using DiyanetNamazVakti.Api.WebCommon.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// CORS: CorsSettings:AllowedOrigins (boşsa Development'ta serbest, diğer ortamlarda yalnızca aynı kaynak).
builder.Services.AddConfiguredCors(builder.Configuration, builder.Environment);

// Ters vekil arkasında gerçek istemci IP'si (ForwardedHeadersSettings; varsayılan kapalı).
builder.Services.AddConfiguredForwardedHeaders(builder.Configuration);

// AwqatSalah Service Settings
var awqatSalahSettings = builder.Configuration.GetSection(nameof(AwqatSalahSettings));
builder.Services.Configure<AwqatSalahSettings>(awqatSalahSettings);
builder.Services.AddSingleton<IAwqatSalahSettings>(sp => sp.GetRequiredService<IOptions<AwqatSalahSettings>>().Value);
builder.Services.AddHttpClient("AwqatSalahApi", client =>
{
    client.BaseAddress = new Uri(awqatSalahSettings.Get<AwqatSalahSettings>()!.ApiUri);
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
});

//This api settings (yönetim uçları için UserName/SecretCode; boşsa yönetim uçları kapalı)
builder.Services.Configure<MyApiClientSettings>(builder.Configuration.GetSection(nameof(MyApiClientSettings)));
builder.Services.AddSingleton<IMyApiClientSettings>(sp => sp.GetRequiredService<IOptions<MyApiClientSettings>>().Value);

// İsteğe bağlı istemci kimlik doğrulaması (ClientAuthSettings: Mode = None | ApiKey)
builder.Services.Configure<ClientAuthSettings>(builder.Configuration.GetSection(nameof(ClientAuthSettings)));

// İstemci başına hız sınırı (RateLimitSettings)
builder.Services.AddConfiguredRateLimiter(builder.Configuration);

// Şehir doğrulaması ve isteğe bağlı ülke/şehir kısıtı (PlaceSettings), vakit türetme davranışı (PrayerTimeSettings)
builder.Services.Configure<PlaceSettings>(builder.Configuration.GetSection(nameof(PlaceSettings)));
builder.Services.Configure<PrayerTimeSettings>(builder.Configuration.GetSection(nameof(PrayerTimeSettings)));

// CacheSettings
builder.Services.Configure<CacheSettings>(builder.Configuration.GetSection(nameof(CacheSettings)));
builder.Services.AddSingleton<ICacheSettings>(sp => sp.GetRequiredService<IOptions<CacheSettings>>().Value);
builder.Services.AddMemoryCache(options =>
{
    var maxEntries = builder.Configuration.GetSection(nameof(CacheSettings)).Get<CacheSettings>()?.MaxEntries ?? 0;
    options.SizeLimit = CacheSettings.ResolveMaxEntries(maxEntries);
});
builder.Services.AddSingleton<ICacheService, MemoryCacheService>();

//Api Call Service Dependence
builder.Services.AddScoped<IAwqatSalahConnectService, AwqatSalahApiService>();

//Service Dependencies
builder.Services.AddTransient<IPlaceService, PlaceService>();
builder.Services.AddTransient<IDailyContentService, DailyContentService>();
builder.Services.AddTransient<IAwqatSalahService, AwqatSalahService>();
builder.Services.AddTransient<IQuotaService, QuotaService>();
builder.Services.AddTransient<IIslamicReligiousDayService, IslamicReligiousDayService>();
builder.Services.AddTransient<ISignLanguageKhutbahService, SignLanguageKhutbahService>();

// Kimlik doğrulama artık ClientAuthSettings ile yapılandırılır (Program.cs'te filtre eklemeye gerek yok).
// Yönetim uçları (Cache, Quota) [AdminEndpoint] ile ayrıca korunur.
builder.Services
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

//Api Versioning
builder.Services.AddAndConfigureApiVersioning();

// OpenAPI documents (one per API version) + Scalar UI
builder.Services.ConfigureOpenApi();

var app = builder.Build();

app.UseConfiguredForwardedHeaders();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    var apiVersionDescriptionProvider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();
    app.MapOpenApiWithVersioning(apiVersionDescriptionProvider);
}
else
{
    //  If you want to see the error details in the "Production" environment, close here. (Not recommended!)
    app.UseMiddleware<ExceptionMiddleware>();
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseCors();

// Sıra önemli: önce kimlik (hız sınırı istemci kimliğine göre ayrılır), sonra hız sınırı.
app.UseMiddleware<ClientAuthMiddleware>();
app.UseConfiguredRateLimiter();

app.UseAuthorization();

app.MapControllers();

app.LogSecurityState();

app.Run();
