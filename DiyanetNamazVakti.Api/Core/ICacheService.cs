namespace DiyanetNamazVakti.Api.Core
{
    public interface ICacheService
    {
        /// <summary>
        /// Önbellekten değeri getirir; yoksa üretici metotla üretip önbelleğe ekler.
        /// <list type="bullet">
        /// <item>Aynı anahtar için eşzamanlı istekler tek bir üretici çağrısını paylaşır.
        /// Bu yüzden üretici, tek bir isteğe ait iptal belirteci (örn. RequestAborted) kullanmamalıdır.</item>
        /// <item>Üretici null dönerse sonuç kalıcı olarak saklanmaz; ayarlardaki <c>NegativeCacheSeconds</c> süresince
        /// "yok" olarak hatırlanır (yukarı akış kotasını korumak için).</item>
        /// <item>Aynı anahtar farklı bir tür için kullanılırsa <see cref="InvalidOperationException"/> fırlatılır.</item>
        /// </list>
        /// </summary>
        /// <typeparam name="T">Eklenecek veya getirilecek verinin tipi</typeparam>
        /// <param name="key">Anahtar</param>
        /// <param name="generatorAsync">Önbellekte olmaması durumunda verinin alınacağı asenkron metot</param>
        /// <param name="expiredTime">Kesin sona erme zamanı (sunucu yerel saati). Verilmezse ayarlardaki gün sayısı kullanılır.</param>
        /// <param name="isStale">
        /// Verilirse ve önbellekteki değer için true dönerse değer yeniden üretilir.
        /// Yeniden üretim başarısız olursa bayat değer sunulmaya devam eder (kısa bir bekleme ile yeniden denenir).
        /// </param>
        /// <param name="keepOnCompaction">true ise kayıt, bellek/kapasite sıkışmasında diğer kayıtlardan önce silinmez (örn. token).</param>
        Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> generatorAsync, DateTime expiredTime = default,
            Func<T, bool>? isStale = null, bool keepOnCompaction = false) where T : class;

        /// <summary>
        /// Önbellekteki değeri istenilen türde döndürür; yoksa veya tür uyuşmazsa varsayılan değeri döndürür.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="key">Anahtar</param>
        T Get<T>(string key);

        /// <summary>
        /// Önbellekte olup olmadığını kontrol eder.
        /// </summary>
        /// <param name="key">Anahtar</param>
        bool Any(string key);

        /// <summary>
        /// Önbelleğe değer ekler (varsayılan ömürle). Anahtar varsa veya değer boşsa eklemez.
        /// </summary>
        /// <param name="key">Anahtar</param>
        /// <param name="value">Değer</param>
        void Add(string key, object value);

        /// <summary>
        /// Önbellekteki kaydı siler.
        /// </summary>
        /// <param name="key">Anahtar</param>
        void Remove(string key);

        /// <summary>
        /// Önbellekteki tüm kayıtları siler. Silme sırasında devam eden üretimlerin sonuçları da önbelleğe alınmaz.
        /// </summary>
        void Clear();

        /// <summary>
        /// Önbellekteki, parametre ile başlayan tüm kayıtları siler. Önek geniştir: "AwqatSalah" öneki token'ı da siler.
        /// </summary>
        /// <param name="prefix">Anahtar öneki</param>
        void StartsWithClear(string prefix);

        /// <summary>
        /// Önbellekteki anahtar listesini döndürür.
        /// </summary>
        List<string> GetAllKeys();
    }
}
