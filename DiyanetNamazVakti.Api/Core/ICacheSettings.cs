namespace DiyanetNamazVakti.Api.Core;

public interface ICacheSettings
{
    string Prefix { get; set; }
    string MainKey { get; set; }
    /// <summary>Varsayılan önbellek ömrü (gün).</summary>
    int ExpiryTime { get; set; }

    /// <summary>
    /// Önbellekte tutulabilecek en fazla kayıt sayısı. 0 veya negatifse <see cref="Settings.CacheSettings.DefaultMaxEntries"/>.
    /// Sınır bellek (bayt) değil kayıt sayısıdır: bir şehrin aylık vakit kaydı yaklaşık 30 KB tutar
    /// (ayrıntı için README'deki "Bellek planlaması" bölümüne bakın).
    /// </summary>
    int MaxEntries { get; set; }

    /// <summary>
    /// Yukarı akıştan sonuç alınamadığında (hata veya boş yanıt) bu sürece "yok" olarak hatırlanır; böylece
    /// aynı anahtara gelen tekrar istekleri yukarı akış kotasını tüketmez. 0 ise kapalı.
    /// "Yok" işaretleri gerçek kayıtlardan ayrı, küçük ve sınırlı bir önbellekte tutulur; yani çok sayıda farklı
    /// geçersiz anahtar sorgulanması gerçek kayıtları dışarı itemez.
    /// </summary>
    int NegativeCacheSeconds { get; set; }
}