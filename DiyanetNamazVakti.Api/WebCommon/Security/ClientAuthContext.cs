using DiyanetNamazVakti.Api.WebCommon.ActionFilters;
using Microsoft.AspNetCore.Mvc;

namespace DiyanetNamazVakti.Api.WebCommon.Security;

/// <summary>Kimliği doğrulanmış istemci bilgisinin <see cref="HttpContext.Items"/> içindeki anahtarları.</summary>
public static class ClientAuthContext
{
    public const string ClientIdKey = "Auth.ClientId";
    public const string ScopesKey = "Auth.Scopes";

    public const string ClientIdHeader = "X-Client-Id";
    public const string ApiKeyHeader = "X-Api-Key";

    public static string? GetClientId(HttpContext context)
    {
        return context.Items.TryGetValue(ClientIdKey, out var id) ? id as string : null;
    }

    public static bool HasScope(HttpContext context, string scope)
    {
        return context.Items.TryGetValue(ScopesKey, out var scopes)
               && scopes is HashSet<string> set
               && set.Contains(scope);
    }
}

/// <summary>
/// Yönetim ucu işareti: önbellek temizleme, kota gibi uçlar. İstemci <c>admin</c> kapsamına sahip olmalı
/// (ClientAuthSettings) ya da geçerli UserName/SecretCode başlıklarını göndermelidir (MyApiClientSettings).
/// Hiçbiri tanımlı değilse uç kapalıdır (404).
/// </summary>
public sealed class AdminEndpointAttribute : TypeFilterAttribute
{
    public AdminEndpointAttribute() : base(typeof(ClientAtionFilter))
    {
    }
}

public enum RateLimitCategory
{
    /// <summary>Normal okuma uçları.</summary>
    Read,

    /// <summary>Pahalı uçlar (yıllık aralık sorgusu, yönetim).</summary>
    Heavy
}

/// <summary>Bir ucun hız sınırı kategorisini belirler. İşaret yoksa <see cref="RateLimitCategory.Read"/> uygulanır.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RateLimitCategoryAttribute(RateLimitCategory category) : Attribute
{
    public RateLimitCategory Category { get; } = category;
}

/// <summary>Tutarlı JSON hata yanıtları.</summary>
public static class ErrorResults
{
    public static ContentResult Json(int statusCode, string message)
    {
        return new ContentResult
        {
            StatusCode = statusCode,
            ContentType = "application/json",
            Content = new ErrorDetails { StatusCode = statusCode, Message = message }.ToString()
        };
    }

    public static Task WriteAsync(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsync(new ErrorDetails { StatusCode = statusCode, Message = message }.ToString());
    }
}
