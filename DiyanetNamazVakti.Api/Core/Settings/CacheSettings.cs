namespace DiyanetNamazVakti.Api.Core.Settings
{
    public class CacheSettings : ICacheSettings
    {
        /// <summary>MaxEntries ayarlanmadığında (0 veya negatif) kullanılan kayıt sınırı.</summary>
        public const int DefaultMaxEntries = 50000;

        public string Prefix { get; set; }
        public string MainKey { get; set; }
        public int ExpiryTime { get; set; }
        public int MaxEntries { get; set; }
        public int NegativeCacheSeconds { get; set; }

        /// <summary>Ayarlanan kayıt sınırını, geçersizse varsayılana çevirir.</summary>
        public static int ResolveMaxEntries(int configured) => configured > 0 ? configured : DefaultMaxEntries;
    }
}
