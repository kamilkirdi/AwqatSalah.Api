namespace DiyanetNamazVakti.Api.Core.Settings;

/// <summary>
/// İstemci başına hız sınırı. İstemci kimliği (<see cref="ClientAuthSettings"/>) varsa ona göre, yoksa IP adresine göre ayrılır.
/// İki kategori vardır: normal okuma uçları ve pahalı uçlar (Yearly, yönetim). <see cref="Enabled"/> = false hepsini kapatır.
/// </summary>
public class RateLimitSettings
{
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// true ise doğrulanmış istemcilerde dahi hız sınırı IP adresine göre ayrılır (<c>client:id|ip:adres</c>).
    /// Böylece ortak istemci kimliği kullanan bir saldırgan diğer kullanıcıların kotasını tüketemez ve tek IP'den
    /// toplu veri çekilmesi engellenir.
    /// </summary>
    public bool PartitionByIp { get; set; } = true;

    public int ReadPermitLimit { get; set; } = 30;
    public int ReadWindowSeconds { get; set; } = 60;

    public int HeavyPermitLimit { get; set; } = 3;
    public int HeavyWindowSeconds { get; set; } = 60;
}
