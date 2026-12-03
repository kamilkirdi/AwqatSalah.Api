namespace DiyanetNamazVakti.Api.Service;

/// <summary>
/// Sunulmasına izin verilen ülke, eyalet ve şehir kimlikleri. Şehir listesinden bir kez üretilir ve önbelleğe alınır.
/// Kısıt tanımlı değilse tüm şehirleri içerir (şehir kimliği doğrulaması için).
/// </summary>
public sealed class PlaceScope
{
    public HashSet<int> CityIds { get; } = new();
    public HashSet<int> StateIds { get; } = new();
    public HashSet<int> CountryIds { get; } = new();

    public static PlaceScope Build(IEnumerable<CityWithParentsModel> cities, PlaceSettings settings)
    {
        var scope = new PlaceScope();
        var allowedCities = settings.AllowedCityIds.ToHashSet();
        var allowedCountries = settings.AllowedCountryIds.ToHashSet();
        var restricted = settings.IsRestricted;

        foreach (var city in cities)
        {
            var allowed = !restricted
                          || allowedCities.Contains(city.Id)
                          || (city.Country is not null && allowedCountries.Contains(city.Country.Id));
            if (!allowed)
                continue;

            scope.CityIds.Add(city.Id);
            if (city.State is not null)
                scope.StateIds.Add(city.State.Id);
            if (city.Country is not null)
                scope.CountryIds.Add(city.Country.Id);
        }

        return scope;
    }
}
