namespace DiyanetNamazVakti.Api.Core.Settings;

/// <summary>
/// Yönetim uçları (ClearCache, GetCacheNames, Quota/My) için basit UserName + SecretCode başlık doğrulaması.
/// Değerler boş bırakılırsa yönetim uçları KAPALIDIR (404). Gerçek değerleri appsettings.json yerine
/// ortam değişkeni (MyApiClientSettings__SecretCode) veya user-secrets ile verin.
/// </summary>
public class MyApiClientSettings: IMyApiClientSettings
{
    public string UserName { get; set; }
    public string SecretCode { get; set; }
}

public static class MyApiClientSettingsExtensions
{
    // Eski örnek yapılandırmadaki, herkesçe bilinen yer tutucu değerler: bunlar geçerli kabul edilmez.
    private static readonly string[] Placeholders = ["MyAllUserHere", "MyAllUserSecretCodeHere"];

    /// <summary>
    /// UserName ve SecretCode ikisi de dolu ve bilinen bir örnek değer değilse true.
    /// False ise yönetim uçları başlıkla bile açılmaz (varsayılan: kapalı).
    /// </summary>
    public static bool IsConfigured(this IMyApiClientSettings settings)
    {
        return IsUsable(settings.UserName) && IsUsable(settings.SecretCode);
    }

    private static bool IsUsable(string? value)
    {
        return !string.IsNullOrWhiteSpace(value)
               && !Placeholders.Contains(value, StringComparer.OrdinalIgnoreCase);
    }
}
