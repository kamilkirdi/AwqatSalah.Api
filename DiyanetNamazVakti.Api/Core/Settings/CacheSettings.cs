namespace DiyanetNamazVakti.Api.Core.Settings
{
    public class CacheSettings : ICacheSettings
    {
        public string Prefix { get; set; }
        public string MainKey { get; set; }
        public int ExpiryTime { get; set; }
        public int MaxEntries { get; set; }
        public int NegativeCacheSeconds { get; set; }
    }
}