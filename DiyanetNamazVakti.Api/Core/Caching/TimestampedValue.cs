namespace DiyanetNamazVakti.Api.Core.Caching;

/// <summary>
/// Önbelleğe alınan değerin ne zaman üretildiğini de taşır. Yaşa bağlı yenileme için kullanılır
/// (bkz. <see cref="ICacheService.GetOrCreateAsync{T}"/> isStale parametresi).
/// </summary>
public sealed record TimestampedValue<T>(T Value, DateTime FetchedAtUtc);
