namespace DiyanetNamazVakti.Api.WebCommon.Security;

/// <summary>Gizli değerlerin zamanlama saldırısına dayanıklı (sabit zamanlı) karşılaştırması.</summary>
public static class SecretComparer
{
    /// <summary>
    /// İki metnin SHA-256 özetini sabit zamanlı karşılaştırır; böylece uzunluk ve içerik bilgisi süre farkıyla sızmaz.
    /// </summary>
    public static bool FixedTimeEquals(string? presented, string? expected)
    {
        var a = SHA256.HashData(Encoding.UTF8.GetBytes(presented ?? string.Empty));
        var b = SHA256.HashData(Encoding.UTF8.GetBytes(expected ?? string.Empty));
        return CryptographicOperations.FixedTimeEquals(a, b);
    }

    /// <summary>Verilen anahtarın SHA-256 özetini (küçük harfli onaltılık) döndürür.</summary>
    public static string HashKey(string key)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant();
    }
}
