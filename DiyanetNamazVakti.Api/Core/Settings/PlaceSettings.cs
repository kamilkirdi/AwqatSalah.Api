namespace DiyanetNamazVakti.Api.Core.Settings;

/// <summary>
/// Şehir doğrulaması ve isteğe bağlı erişim kapsamı.
/// </summary>
public class PlaceSettings
{
    /// <summary>
    /// true ise namaz vakti istekleri yukarı akışa çıkmadan önce şehir kimliği önbellekteki şehir listesinden doğrulanır;
    /// geçersiz kimlikler yukarı akış kotasını tüketmez. Şehir listesi alınamazsa (ve kapsam kısıtı yoksa) istek geçirilir.
    /// </summary>
    public bool ValidateCityIds { get; set; } = true;

    /// <summary>
    /// Doluysa yalnızca bu ülkelerin şehirleri sunulur (yer listeleri süzülür, diğer şehirler reddedilir).
    /// <see cref="AllowedCityIds"/> ile birlikte kullanılırsa ikisinin birleşimi geçerlidir. Boşsa kısıt yoktur.
    /// </summary>
    public List<int> AllowedCountryIds { get; set; } = new();

    /// <summary>Doluysa bu şehirler de (ülke kısıtına ek olarak) sunulur. Boşsa kısıt yoktur.</summary>
    public List<int> AllowedCityIds { get; set; } = new();

    /// <summary>Ülke veya şehir kısıtı tanımlı mı?</summary>
    public bool IsRestricted => AllowedCountryIds.Count > 0 || AllowedCityIds.Count > 0;
}
