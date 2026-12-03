using static System.Net.Mime.MediaTypeNames;
using System.Net;
using System.Net.Http.Headers;
using DiyanetNamazVakti.Api.Service.Interfaces;

namespace DiyanetNamazVakti.Api.Service.Concrete;

public class AwqatSalahApiService : IAwqatSalahConnectService
{
    private readonly ICacheService _cacheService;
    private readonly HttpClient _client;
    private readonly IAwqatSalahSettings _awqatSalahSettings;
    private readonly int _tokenLifeTimeMinutes;
    private readonly ILogger<AwqatSalahApiService> _logger;

    /// <summary>Başarısız yanıtın loga yazılacak en fazla gövde uzunluğu.</summary>
    private const int MaxLoggedBodyLength = 300;

    public AwqatSalahApiService(ICacheService cacheService, IHttpClientFactory clientFactory, IAwqatSalahSettings awqatSalahSettings,
        ILogger<AwqatSalahApiService> logger)
    {
        _awqatSalahSettings = awqatSalahSettings;
        _cacheService = cacheService;
        _logger = logger;
        _tokenLifeTimeMinutes = awqatSalahSettings.TokenLifetimeMinutes + awqatSalahSettings.RefreshTokenLifetimeMinutes;
        _client = clientFactory.CreateClient("AwqatSalahApi");
    }

    public async Task<T> CallService<T>(string path, MethodOption method, object model, CancellationToken cancellationToken) where T : class, new()
    {
        if (string.IsNullOrEmpty(path))
            ArgumentNullException.ThrowIfNull(path);

        var request = string.Format(path);

        HttpResponseMessage result;
        for (var attempt = 0; ; attempt++)
        {
            var token = await AddToken(cancellationToken);

            if (method == MethodOption.Get)
                result = await _client.GetAsync(request, cancellationToken: cancellationToken);
            else
            {
                var postModel = new StringContent(JsonSerializer.Serialize(model), Encoding.UTF8, Application.Json);
                result = await _client.PostAsync(request, postModel, cancellationToken: cancellationToken);
            }

            // Token sunucu tarafında geçersiz kılınmış olabilir: önbellekteki token'ı atıp bir kez yeniden dene.
            if (result.StatusCode == HttpStatusCode.Unauthorized && attempt == 0)
            {
                InvalidateToken(token);
                result.Dispose();
                continue;
            }

            break;
        }

        if (result.IsSuccessStatusCode)
        {
            var response = await result.Content.ReadFromJsonAsync<RestDataResult<T>>(JsonConstants.SerializerOptions, cancellationToken);
            return response!.Data;
        }

        await LogFailureAsync(method, request, result, cancellationToken);
        return null;
    }

    /// <summary>
    /// Yukarı akış başarısız yanıt verdiğinde durum kodunu ve kısaltılmış gövdeyi loglar; böylece "veri gelmiyor"
    /// durumunun sebebi (kota, yetki, 406, kesinti...) görülebilir. İstek gövdesi (kimlik bilgisi içerebilir) asla loglanmaz.
    /// </summary>
    private async Task LogFailureAsync(MethodOption method, string path, HttpResponseMessage response, CancellationToken cancellationToken,
        bool includeBody = true)
    {
        var body = string.Empty;
        try
        {
            if (!includeBody)
            {
                body = "(gizli)";
            }
            else
            {
                body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (body.Length > MaxLoggedBodyLength)
                    body = body[..MaxLoggedBodyLength] + "...";
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException or ObjectDisposedException)
        {
            // Gövde okunamadıysa yalnızca durum kodu loglanır.
        }

        _logger.LogWarning("Yukarı akış isteği başarısız: {Method} {Path} -> {StatusCode} {ReasonPhrase}. Yanıt: {Body}",
            method, path, (int)response.StatusCode, response.ReasonPhrase, body);
    }

    /// <summary>
    /// Verilen token hâlâ önbellekteki token ise siler ve istemci başlığını temizler.
    /// Başka bir istek token'ı bu arada yenilediyse yenisine dokunmaz.
    /// </summary>
    private void InvalidateToken(TokenWithExpireModel token)
    {
        RemoveTokenIfSame(token);
        _client.DefaultRequestHeaders.Authorization = null;
    }

    private void RemoveTokenIfSame(TokenWithExpireModel token)
    {
        if (ReferenceEquals(_cacheService.Get<TokenWithExpireModel>(CacheNameConstants.TokenCacheName), token))
            _cacheService.Remove(CacheNameConstants.TokenCacheName);
    }

    private async Task<TokenWithExpireModel> AddToken(CancellationToken cancellationToken, bool isRetry = false)
    {
        // keepOnCompaction: token, önbellek kapasitesi dolduğunda gereksiz yeniden girişe yol açmasın.
        var token = await _cacheService.GetOrCreateAsync(CacheNameConstants.TokenCacheName, async () => await AwqatSalahLogin(cancellationToken),
            DateTime.Now.AddMinutes(_tokenLifeTimeMinutes), keepOnCompaction: true);

        if (!_client.DefaultRequestHeaders.Contains("Authorization"))
        {
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        }

        if (token.ExpireTime <= DateTime.Now)
        {
            if ((DateTime.Now - token.ExpireTime).TotalMinutes < _awqatSalahSettings.RefreshTokenLifetimeMinutes)
            {
                var expiredToken = token;
                // Başka bir istek token'ı zaten yenilediyse onun yeni token'ını silme.
                RemoveTokenIfSame(expiredToken);
                token = await _cacheService.GetOrCreateAsync(CacheNameConstants.TokenCacheName,
                    async () => await AwqatSalahRefreshToken(expiredToken.RefreshToken, cancellationToken),
                    DateTime.Now.AddMinutes(_tokenLifeTimeMinutes), keepOnCompaction: true);

                _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
            }
            else
            {
                RemoveTokenIfSame(token);
                _client.DefaultRequestHeaders.Authorization = null;

                // Yeni alınan token da süresi geçmiş görünüyorsa (örn. TokenLifetimeMinutes 0 ya da eksik) sonsuz
                // yeniden giriş döngüsüne girip yukarı akışı Auth/Login istekleriyle doldurma.
                if (isRetry)
                {
                    _logger.LogError("Yukarı akıştan alınan token hemen süresi geçmiş görünüyor. AwqatSalahSettings:TokenLifetimeMinutes ve " +
                                     "RefreshTokenLifetimeMinutes ayarlarını kontrol edin.");
                    throw new HttpRequestException("Token alınamadı.");
                }

                return await AddToken(cancellationToken, isRetry: true);
            }
        }

        return token;
    }

    private async Task<TokenWithExpireModel> AwqatSalahLogin(CancellationToken cancellationToken)
    {
        var loginCredential = new StringContent(JsonSerializer.Serialize(new LoginModel() { Password = _awqatSalahSettings.Password, Email = _awqatSalahSettings.UserName }), Encoding.UTF8, Application.Json);

        var resultAuth = await _client.PostAsync("Auth/Login", loginCredential, cancellationToken: cancellationToken);

        if (!resultAuth.IsSuccessStatusCode)
        {
            await LogFailureAsync(MethodOption.Post, "Auth/Login", resultAuth, cancellationToken, includeBody: false);
            throw new HttpRequestException(resultAuth.StatusCode.ToString());
        }

        using var stream = await resultAuth.Content.ReadAsStreamAsync();
        using var jsonDoc = await JsonDocument.ParseAsync(stream);
        var token = jsonDoc.RootElement.GetProperty("data").Deserialize<TokenWithExpireModel>(JsonConstants.SerializerOptions)!;
        token.ExpireTime = DateTime.Now.AddMinutes(_awqatSalahSettings.TokenLifetimeMinutes);
        return token;
    }

    private async Task<TokenWithExpireModel> AwqatSalahRefreshToken(string refreshToken, CancellationToken cancellationToken)
    {
        var resultAuth = await _client.GetAsync($"Auth/RefreshToken/{refreshToken}", cancellationToken: cancellationToken);
        if (!resultAuth.IsSuccessStatusCode)
        {
            // Yenileme anahtarı (refresh token) yolun içinde olduğu için yola yazılmaz.
            await LogFailureAsync(MethodOption.Get, "Auth/RefreshToken/***", resultAuth, cancellationToken, includeBody: false);
            throw new HttpRequestException(resultAuth.StatusCode.ToString());
        }

        using var stream = await resultAuth.Content.ReadAsStreamAsync();
        using var jsonDoc = await JsonDocument.ParseAsync(stream);
        var token = jsonDoc.RootElement.GetProperty("data").Deserialize<TokenWithExpireModel>(JsonConstants.SerializerOptions)!;
        token.ExpireTime = DateTime.Now.AddMinutes(_awqatSalahSettings.TokenLifetimeMinutes);
        return token;
    }

    private class RestDataResult<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public T Data { get; set; }
    }
}