using DiyanetNamazVakti.Api.WebCommon.Security;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace DiyanetNamazVakti.Api.WebCommon.Middlewares;

/// <summary>
/// İsteğe bağlı API anahtarı doğrulaması (<see cref="ClientAuthSettings.Mode"/> = ApiKey).
/// İstemci <c>X-Client-Id</c> ve <c>X-Api-Key</c> başlıklarını gönderir; anahtarın SHA-256 özeti ayarlardaki özetle
/// sabit zamanlı karşılaştırılır. Yalnızca controller uçlarına uygulanır (OpenAPI/Scalar sayfaları etkilenmez).
/// <list type="bullet">
/// <item>Normal uçlar: geçerli istemci ve <c>read</c> (veya <c>admin</c>) kapsamı gerekir; yoksa 401/403.</item>
/// <item>Yönetim uçları (<see cref="AdminEndpointAttribute"/>): karar <see cref="ActionFilters.ClientAtionFilter"/>'e bırakılır
/// (admin kapsamı ya da UserName/SecretCode başlıkları).</item>
/// </list>
/// Doğrulanan istemcinin kimliği hız sınırı için <see cref="ClientAuthContext"/> üzerinden paylaşılır.
/// </summary>
public class ClientAuthMiddleware
{
    private static readonly byte[] DummyHash = new byte[32];

    private readonly RequestDelegate _next;
    private readonly ClientAuthSettings _settings;
    private readonly ILogger<ClientAuthMiddleware> _logger;
    private readonly Dictionary<string, ClientEntry> _clients = new(StringComparer.Ordinal);

    private sealed record ClientEntry(string Id, byte[] KeyHash, HashSet<string> Scopes);

    public ClientAuthMiddleware(RequestDelegate next, IOptions<ClientAuthSettings> settings, ILogger<ClientAuthMiddleware> logger)
    {
        _next = next;
        _settings = settings.Value;
        _logger = logger;

        if (!_settings.IsEnabled)
            return;

        foreach (var client in _settings.Clients)
        {
            if (string.IsNullOrWhiteSpace(client.Id))
            {
                _logger.LogError("ClientAuthSettings: kimliği boş bir istemci yok sayıldı.");
                continue;
            }

            byte[] hash;
            try
            {
                hash = Convert.FromHexString(client.KeyHash ?? string.Empty);
            }
            catch (FormatException)
            {
                hash = [];
            }

            if (hash.Length != 32)
            {
                _logger.LogError("ClientAuthSettings: '{ClientId}' istemcisinin KeyHash değeri geçerli bir SHA-256 özeti (64 onaltılık karakter) değil; istemci yok sayıldı.", client.Id);
                continue;
            }

            HashSet<string> scopes = client.Scopes.Count == 0
                ? new HashSet<string> { ClientScopes.Read }
                : client.Scopes.Select(s => s.Trim().ToLowerInvariant()).ToHashSet();

            if (!_clients.TryAdd(client.Id, new ClientEntry(client.Id, hash, scopes)))
                _logger.LogError("ClientAuthSettings: '{ClientId}' kimliği birden fazla tanımlanmış; ilki kullanılır.", client.Id);
        }

        if (_clients.Count == 0)
            _logger.LogError("ClientAuthSettings.Mode = ApiKey ancak geçerli istemci yok: tüm (yönetim dışı) istekler reddedilecek.");
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_settings.IsEnabled || !IsControllerEndpoint(context) || HttpMethods.IsOptions(context.Request.Method))
        {
            await _next(context);
            return;
        }

        var isAdminEndpoint = context.GetEndpoint()!.Metadata.GetMetadata<AdminEndpointAttribute>() is not null;

        var clientId = context.Request.Headers[ClientAuthContext.ClientIdHeader].ToString();
        var apiKey = context.Request.Headers[ClientAuthContext.ApiKeyHeader].ToString();
        var client = clientId.Length > 0 && apiKey.Length > 0 ? Authenticate(clientId, apiKey) : null;

        if (client is not null)
        {
            context.Items[ClientAuthContext.ClientIdKey] = client.Id;
            context.Items[ClientAuthContext.ScopesKey] = client.Scopes;

            if (!isAdminEndpoint && !client.Scopes.Contains(ClientScopes.Read) && !client.Scopes.Contains(ClientScopes.Admin))
            {
                await ErrorResults.WriteAsync(context, StatusCodes.Status403Forbidden, Dictionary.AccessDenied);
                return;
            }
        }
        else if (!isAdminEndpoint)
        {
            if (clientId.Length > 0 || apiKey.Length > 0)
                _logger.LogWarning("Geçersiz API anahtarı. İstemci: {ClientId}, IP: {Ip}", Sanitize(clientId), context.Connection.RemoteIpAddress);

            await ErrorResults.WriteAsync(context, StatusCodes.Status401Unauthorized, Dictionary.AccessDenied);
            return;
        }

        await _next(context);
    }

    private static bool IsControllerEndpoint(HttpContext context)
    {
        return context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() is not null;
    }

    private ClientEntry? Authenticate(string clientId, string apiKey)
    {
        var presented = SHA256.HashData(Encoding.UTF8.GetBytes(apiKey));
        var found = _clients.TryGetValue(clientId, out var entry);

        // Bilinmeyen kimlikte de bir karşılaştırma yapılır: yanıt süresi kimliğin var olup olmadığını belli etmez.
        var matches = CryptographicOperations.FixedTimeEquals(presented, found ? entry!.KeyHash : DummyHash);
        return found && matches ? entry : null;
    }

    private static string Sanitize(string value)
    {
        var trimmed = value.Length > 64 ? value[..64] : value;
        return new string(trimmed.Where(c => !char.IsControl(c)).ToArray());
    }
}
