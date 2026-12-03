namespace DiyanetNamazVakti.Api.Core;

public interface ICacheSettings
{
    string Prefix { get; set; }
    string MainKey { get; set; }
    /// <summary>Varsayılan önbellek ömrü (gün).</summary>
    int ExpiryTime { get; set; }

    /// <summary>Önbellekte tutulabilecek en fazla kayıt sayısı. 0 veya negatifse 200000.</summary>
    int MaxEntries { get; set; }

    /// <summary>
    /// Yukarı akıştan sonuç alınamadığında (hata veya boş yanıt) bu sürece "yok" olarak hatırlanır; böylece
    /// aynı anahtara gelen tekrar istekleri yukarı akış kotasını tüketmez. 0 ise kapalı.
    /// </summary>
    int NegativeCacheSeconds { get; set; }
}