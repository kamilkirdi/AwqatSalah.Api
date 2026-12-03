namespace DiyanetNamazVakti.Api.Core.Settings;

/// <summary>
/// Bu API'ye bağlanan istemciler için isteğe bağlı kimlik doğrulama ayarları.
/// Varsayılan <see cref="ModeNone"/>: kimlik doğrulama yok (mevcut davranış). <see cref="ModeApiKey"/> ile her istemciye
/// ayrı kimlik ve anahtar verilir; anahtarlar düz metin değil SHA-256 özeti olarak saklanır.
/// </summary>
public class ClientAuthSettings
{
    public const string ModeNone = "None";
    public const string ModeApiKey = "ApiKey";

    /// <summary><c>None</c> (varsayılan) veya <c>ApiKey</c>.</summary>
    public string Mode { get; set; } = ModeNone;

    /// <summary>İzin verilen istemciler (yalnızca <c>ApiKey</c> kipinde kullanılır).</summary>
    public List<ClientCredential> Clients { get; set; } = new();

    public bool IsEnabled => string.Equals(Mode, ModeApiKey, StringComparison.OrdinalIgnoreCase);
}

public class ClientCredential
{
    /// <summary>İstemci kimliği (<c>X-Client-Id</c> başlığı).</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Anahtarın (<c>X-Api-Key</c> başlığı) SHA-256 özeti, 64 karakterlik onaltılık metin.</summary>
    public string KeyHash { get; set; } = string.Empty;

    /// <summary><see cref="ClientScopes"/> değerleri. Boşsa yalnızca <c>read</c> verilir.</summary>
    public List<string> Scopes { get; set; } = new();
}

public static class ClientScopes
{
    /// <summary>Namaz vakti ve yer bilgisi uçlarını okuma.</summary>
    public const string Read = "read";

    /// <summary>Yönetim uçları (önbellek temizleme, kota). <c>read</c> yetkisini de kapsar.</summary>
    public const string Admin = "admin";
}
