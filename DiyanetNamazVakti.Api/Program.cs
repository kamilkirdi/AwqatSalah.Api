using Asp.Versioning.ApiExplorer;
using DiyanetNamazVakti.Api.WebCommon.Extensions;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
var configuration = builder.Configuration;

// ─── Günlükleme ──────────────────────────────────────────────────────────────
builder.AddConfiguredSerilog();

// ─── Güvenlik ve ağ ──────────────────────────────────────────────────────────
services.AddConfiguredCors(configuration, builder.Environment);  // CorsSettings
services.AddConfiguredForwardedHeaders(configuration);           // ForwardedHeadersSettings (ters vekil)
services.AddConfiguredRateLimiter(configuration);                // RateLimitSettings

// ─── Ayarlar ve altyapı ──────────────────────────────────────────────────────
services.AddApiSettings(configuration);
services.AddAwqatSalahClient(configuration);
services.AddConfiguredCache(configuration);

// ─── Uygulama servisleri ─────────────────────────────────────────────────────
services.AddApplicationServices();

// ─── API ─────────────────────────────────────────────────────────────────────
services.AddConfiguredControllers();
services.AddAndConfigureApiVersioning();
services.ConfigureOpenApi();                                     // Sürüm başına belge + Scalar

var app = builder.Build();

// ─── HTTP istek hattı (sıra önemli) ──────────────────────────────────────────
app.UseConfiguredForwardedHeaders();

// En dışta: son yanıt koduna göre 4xx → Warning, 5xx → Error yazar.
app.UseConfiguredSerilog();

if (app.Environment.IsDevelopment())
{
    // OpenAPI belgeleri ve Scalar arayüzü
    var apiVersionDescriptionProvider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();
    app.MapOpenApiWithVersioning(apiVersionDescriptionProvider);
}
else
{
    // "Production" ortamında hata ayrıntılarını görmek isterseniz aşağıdaki satırı kapatın (önerilmez!).
    app.UseMiddleware<ExceptionMiddleware>();
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors();

// Önce kimlik (hız sınırı istemci kimliğine göre ayrılır), sonra hız sınırı.
app.UseMiddleware<ClientAuthMiddleware>();
app.UseConfiguredRateLimiter();
app.UseAuthorization();

app.MapControllers();

app.LogSecurityState();
app.Run();
