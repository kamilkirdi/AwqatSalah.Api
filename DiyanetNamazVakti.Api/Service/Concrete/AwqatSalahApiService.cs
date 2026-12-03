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

    public AwqatSalahApiService(ICacheService cacheService, IHttpClientFactory clientFactory, IAwqatSalahSettings awqatSalahSettings)
    {
        _awqatSalahSettings = awqatSalahSettings;
        _cacheService = cacheService;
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
        return null;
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

    private async Task<TokenWithExpireModel> AddToken(CancellationToken cancellationToken)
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
                return await AddToken(cancellationToken);
            }
        }

        return token;
    }

    private async Task<TokenWithExpireModel> AwqatSalahLogin(CancellationToken cancellationToken)
    {
        var loginCredential = new StringContent(JsonSerializer.Serialize(new LoginModel() { Password = _awqatSalahSettings.Password, Email = _awqatSalahSettings.UserName }), Encoding.UTF8, Application.Json);

        var resultAuth = await _client.PostAsync("Auth/Login", loginCredential, cancellationToken: cancellationToken);

        if (!resultAuth.IsSuccessStatusCode)
            throw new HttpRequestException(resultAuth.StatusCode.ToString());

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
            throw new HttpRequestException(resultAuth.StatusCode.ToString());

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