using System.Collections.Concurrent;

namespace DiyanetNamazVakti.Api.Core.Caching;

/// <inheritdoc />
/// <summary>
/// RAM önbellekleme işlemlerini yapan sınıf.
/// <list type="bullet">
/// <item>Aynı anahtar için eşzamanlı istekler tek bir üretici çağrısını paylaşır (yukarı akış kotası korunur).</item>
/// <item>Üretici null dönerse sonuç saklanmaz; yalnızca kısa süre "yok" olarak hatırlanır (negatif önbellek).</item>
/// <item>Anahtar listesi eşzamanlı erişime uygundur; bir kaydın gecikmiş silinme bildirimi aynı anahtarın yeni kaydını listeden düşüremez.</item>
/// <item>Her kayıt 1 birim boyutundadır; toplam kayıt sayısı <see cref="ICacheSettings.MaxEntries"/> ile sınırlıdır.</item>
/// <item><see cref="Clear"/> sırasında devam eden üretimlerin sonuçları önbelleğe alınmaz.</item>
/// </list>
/// </summary>
public class MemoryCacheService : ICacheService
{
    /// <summary>Bayat değer yenilenemediğinde, yeniden denemeden önce beklenecek süre için anahtar eki.</summary>
    private const string RefreshBackoffSuffix = "|refresh-backoff";

    /// <summary>Negatif önbellek kayıtlarının değeri: "yukarı akıştan sonuç alınamadı".</summary>
    private static readonly object NegativeMarker = new();

    private readonly ICacheSettings _cacheSettings;
    private readonly IMemoryCache _cache;
    private readonly ILogger<MemoryCacheService> _logger;

    // Değer: kaydı ekleyen Set çağrısına özgü işaret. Silinme bildirimi yalnızca kendi işaretini listeden düşürür.
    private readonly ConcurrentDictionary<string, object> _cacheKeys = new();
    private readonly ConcurrentDictionary<string, Lazy<Task<object?>>> _inFlight = new();
    private long _generation;

    public MemoryCacheService(IMemoryCache cache, ICacheSettings cacheSettings, ILogger<MemoryCacheService> logger)
    {
        _cache = cache;
        _cacheSettings = cacheSettings;
        _logger = logger;
    }

    private enum LookupState { Miss, Hit, Negative, Stale }

    public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> generatorAsync, DateTime expiredTime = default,
        Func<T, bool>? isStale = null, bool keepOnCompaction = false) where T : class
    {
        var state = Lookup(key, isStale, out T? current);
        if (state == LookupState.Hit)
            return current!;
        if (state == LookupState.Negative)
            return null!;

        var lazy = _inFlight.GetOrAdd(key, _ => new Lazy<Task<object?>>(() => CreateAsync(key, generatorAsync, expiredTime, isStale, keepOnCompaction)));
        try
        {
            var result = await lazy.Value;
            return result switch
            {
                null => null!,
                T value => value,
                _ => throw TypeMismatch(key, typeof(T), result.GetType())
            };
        }
        finally
        {
            _inFlight.TryRemove(new KeyValuePair<string, Lazy<Task<object?>>>(key, lazy));
        }
    }

    private async Task<object?> CreateAsync<T>(string key, Func<Task<T>> generatorAsync, DateTime expiredTime,
        Func<T, bool>? isStale, bool keepOnCompaction) where T : class
    {
        var generation = Volatile.Read(ref _generation);

        // Başka bir istek, bu istek kuyruğa girerken değeri üretmiş olabilir.
        var state = Lookup(key, isStale, out T? current);
        if (state == LookupState.Hit)
            return current;
        if (state == LookupState.Negative)
            return null;

        var result = await generatorAsync();
        if (result is not null)
        {
            var expires = expiredTime == default ? DateTime.Now.AddDays(_cacheSettings.ExpiryTime) : expiredTime;
            Store(key, result, expires, keepOnCompaction ? CacheItemPriority.NeverRemove : CacheItemPriority.Normal, generation);
            return result;
        }

        var negativeSeconds = _cacheSettings.NegativeCacheSeconds;
        if (state == LookupState.Stale)
        {
            // Yenileme başarısız: bayat değeri sunmaya devam et, ama her istekte yukarı akışa gitme.
            if (negativeSeconds > 0)
                StoreUntracked(key + RefreshBackoffSuffix, NegativeMarker, DateTime.Now.AddSeconds(negativeSeconds));
            return current;
        }

        if (negativeSeconds > 0)
            Store(key, NegativeMarker, DateTime.Now.AddSeconds(negativeSeconds), CacheItemPriority.Normal, generation);

        return null;
    }

    private LookupState Lookup<T>(string key, Func<T, bool>? isStale, out T? value) where T : class
    {
        value = null;
        if (!_cache.TryGetValue(key, out var entry))
            return LookupState.Miss;

        if (ReferenceEquals(entry, NegativeMarker))
            return LookupState.Negative;

        if (entry is not T typed)
            throw TypeMismatch(key, typeof(T), entry?.GetType() ?? typeof(object));

        value = typed;
        if (isStale is not null && isStale(typed))
        {
            // Yenileme yakın zamanda başarısız olduysa bayat değeri sun.
            return _cache.TryGetValue(key + RefreshBackoffSuffix, out _) ? LookupState.Hit : LookupState.Stale;
        }

        return LookupState.Hit;
    }

    private static InvalidOperationException TypeMismatch(string key, Type requested, Type actual)
    {
        return new InvalidOperationException($"'{key}' anahtarı {actual.Name} türünde saklanıyor, {requested.Name} olarak istendi.");
    }

    public bool Any(string key)
    {
        return _cache.TryGetValue(key, out var entry) && !ReferenceEquals(entry, NegativeMarker);
    }

    public T Get<T>(string key)
    {
        return _cache.TryGetValue(key, out var entry) && entry is T value ? value : default!;
    }

    public void Add(string key, object value)
    {
        // Değer boş ise ekleme yapılmaz
        if (value == null) return;

        // Anahtar daha önce kullanıldı ise ekleme yapılmaz
        if (Any(key)) return;

        Store(key, value, DateTime.Now.AddDays(_cacheSettings.ExpiryTime), CacheItemPriority.Normal, Volatile.Read(ref _generation));
    }

    public void Remove(string key)
    {
        _cache.Remove(key);
        _cacheKeys.TryRemove(key, out _);
    }

    public void Clear()
    {
        // Clear öncesi başlamış üretimler biterken sonuçlarını geri yazmasın.
        Interlocked.Increment(ref _generation);

        foreach (var key in GetAllKeys())
        {
            Remove(key);
        }
    }

    public void StartsWithClear(string prefix)
    {
        foreach (var key in GetAllKeys().Where(k => k.StartsWith(prefix, StringComparison.Ordinal)))
        {
            Remove(key);
        }
    }

    public List<string> GetAllKeys()
    {
        return _cacheKeys.Keys.ToList();
    }

    private void Store(string key, object value, DateTime expires, CacheItemPriority priority, long generation)
    {
        if (generation != Volatile.Read(ref _generation))
            return;

        var marker = new object();
        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpiration = expires,
            Size = 1,
            Priority = priority
        };
        // Silinme/süre dolumu/kapasite nedeniyle düşen kayıt, anahtarı listeden yalnızca KENDİ işaretiyle çıkarır.
        // Böylece gecikmeli çalışan eski bildirim, aynı anahtarla eklenmiş yeni kaydı listeden düşüremez.
        options.RegisterPostEvictionCallback(static (k, _, reason, state) =>
        {
            var (service, mark) = ((MemoryCacheService, object))state!;
            service._cacheKeys.TryRemove(new KeyValuePair<string, object>((string)k, mark));
            if (reason == EvictionReason.Capacity)
                service._logger.LogWarning("Önbellek kapasitesi doldu, kayıt atıldı: {Key}. CacheSettings:MaxEntries değerini artırmayı değerlendirin.", k);
        }, (this, marker));

        _cacheKeys[key] = marker;
        _cache.Set(key, value, options);

        // Kapasite nedeniyle kabul edilmeyen kayıt anahtar listesinde kalmasın.
        if (!_cache.TryGetValue(key, out _))
            _cacheKeys.TryRemove(new KeyValuePair<string, object>(key, marker));
    }

    /// <summary>Anahtar listesine girmeyen, kısa ömürlü iç kayıt.</summary>
    private void StoreUntracked(string key, object value, DateTime expires)
    {
        _cache.Set(key, value, new MemoryCacheEntryOptions { AbsoluteExpiration = expires, Size = 1 });
    }
}
