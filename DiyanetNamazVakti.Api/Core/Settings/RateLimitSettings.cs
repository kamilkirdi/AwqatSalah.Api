namespace DiyanetNamazVakti.Api.Core.Settings;

/// <summary>
/// İstemci başına hız sınırı. İstemci kimliği (<see cref="ClientAuthSettings"/>) varsa ona göre, yoksa IP adresine göre ayrılır.
/// İki kategori vardır: normal okuma uçları ve pahalı uçlar (Yearly, yönetim). <see cref="Enabled"/> = false hepsini kapatır.
/// </summary>
public class RateLimitSettings
{
    public bool Enabled { get; set; } = true;

    public int ReadPermitLimit { get; set; } = 120;
    public int ReadWindowSeconds { get; set; } = 60;

    public int HeavyPermitLimit { get; set; } = 10;
    public int HeavyWindowSeconds { get; set; } = 60;
}
