namespace DiyanetNamazVakti.Api.Core.Exceptions;

/// <summary>
/// Önbellekte bir anahtar, istenenden farklı bir türle saklanıyorsa fırlatılır (programlama hatası).
/// <see cref="InvalidOperationException"/> türündendir; ancak <see cref="ExceptionMiddleware"/> bu hatanın
/// iç ayrıntılarını (önbellek anahtarı, tür adları) istemciye göstermez, yalnızca loglar.
/// </summary>
public sealed class CacheTypeMismatchException : InvalidOperationException
{
    public CacheTypeMismatchException(string message) : base(message) { }
}
