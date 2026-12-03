using DiyanetNamazVakti.Api.Service.Interfaces;

namespace DiyanetNamazVakti.Api.Service.Concrete;

public class PlaceService : IPlaceService
{
    /// <summary>Kapsam (izinli kimlik kümeleri), şehir listesinden bu sürede bir yeniden üretilir.</summary>
    private static readonly TimeSpan ScopeLifetime = TimeSpan.FromHours(6);

    private readonly ICacheService _cacheService;
    private readonly IAwqatSalahConnectService _awqatSalahApiService;
    private readonly PlaceSettings _settings;

    public PlaceService(ICacheService cacheService, IAwqatSalahConnectService awqatSalahApiService, IOptions<PlaceSettings> settings)
    {
        _cacheService = cacheService;
        _awqatSalahApiService = awqatSalahApiService;
        _settings = settings.Value;
    }

    /// <summary>
    /// Ülkeler
    /// </summary>
    /// <returns></returns>
    public async Task<List<IdCodeName<int>>> GetCountries()
    {
        var countries = await _cacheService.GetOrCreateAsync("Place.Countries",
            async () => await _awqatSalahApiService.CallService<List<IdCodeName<int>>>("/api/Place/Countries", MethodOption.Get, null, new CancellationToken()));
        return await ApplyScope(countries, x => x.Id, scope => scope.CountryIds);
    }


    /// <summary>
    /// Ülkeler V2
    /// </summary>
    /// <returns></returns>
    public async Task<List<CountryModel>> GetCountriesV2()
    {
        var countries = await _cacheService.GetOrCreateAsync("Place.V2.Countries",
            async () => await _awqatSalahApiService.CallService<List<CountryModel>>("/api/v2/Place/Countries", MethodOption.Get, null, new CancellationToken()));
        return await ApplyScope(countries, x => x.Id, scope => scope.CountryIds);
    }

    /// <summary>
    /// Eyaletler
    /// </summary>
    /// <returns></returns>
    public async Task<List<IdCodeName<int>>> GetStates()
    {
        var states = await _cacheService.GetOrCreateAsync("Place.States",
           async () => await _awqatSalahApiService.CallService<List<IdCodeName<int>>>("/api/Place/States", MethodOption.Get, null, new CancellationToken()));
        return await ApplyScope(states, x => x.Id, scope => scope.StateIds);
    }

    /// <summary>
    /// Eyaletler V2
    /// </summary>
    /// <returns></returns>
    public async Task<List<StateWithParentModel>> GetStatesV2()
    {
        var states = await _cacheService.GetOrCreateAsync("Place.V2.States",
           async () => await _awqatSalahApiService.CallService<List<StateWithParentModel>>("/api/v2/Place/States", MethodOption.Get, null, new CancellationToken()));
        return await ApplyScope(states, x => x.Id, scope => scope.StateIds);
    }

    /// <summary>
    /// Şehirler
    /// </summary>
    /// <returns></returns>
    public async Task<List<IdCodeName<int>>> GetCities()
    {
        var cities = await _cacheService.GetOrCreateAsync("Place.Cities",
            async () => await _awqatSalahApiService.CallService<List<IdCodeName<int>>>("/api/Place/Cities", MethodOption.Get, null, new CancellationToken()));
        return await ApplyScope(cities, x => x.Id, scope => scope.CityIds);
    }

    /// <summary>
    /// Şehirler V2
    /// </summary>
    /// <returns></returns>
    public async Task<List<CityWithParentsModel>> GetCitiesV2()
    {
        return await ApplyScope(await GetAllCitiesV2(), x => x.Id, scope => scope.CityIds);
    }

    /// <summary>
    /// İlgili Ülkenin Eyalet bilgilerini getirir.
    /// </summary>
    /// <param name="countryId">Ülke Id</param>
    /// <returns></returns>
    public async Task<List<IdCodeName<int>>> GetStatesByCountry(int countryId)
    {
        if (!await IsCountryAllowed(countryId))
            return new List<IdCodeName<int>>();

        var states = await _cacheService.GetOrCreateAsync("Place.States.ByCountry." + countryId,
            async () => await _awqatSalahApiService.CallService<List<IdCodeName<int>>>($"/api/Place/States/{countryId}", MethodOption.Get, null, new CancellationToken()));
        return await ApplyScope(states, x => x.Id, scope => scope.StateIds);
    }

    /// <summary>
    /// İlgili Ülkenin Eyalet bilgilerini getirir. V2
    /// </summary>
    /// <param name="countryId">Ülke Id</param>
    /// <returns></returns>
    public async Task<List<StateWithParentModel>> GetStatesByCountryV2(int countryId)
    {
        if (!await IsCountryAllowed(countryId))
            return new List<StateWithParentModel>();

        var states = await _cacheService.GetOrCreateAsync("Place.V2.States.ByCountry." + countryId,
            async () => await _awqatSalahApiService.CallService<List<StateWithParentModel>>($"/api/v2/Place/States/{countryId}", MethodOption.Get, null, new CancellationToken()));
        return await ApplyScope(states, x => x.Id, scope => scope.StateIds);
    }

    /// <summary>
    /// İlgili Eyaletin, Şehir/İlçe bilgilerini getirir.
    /// </summary>
    /// <param name="stateId">Eyalet Id</param>
    /// <returns></returns>
    public async Task<List<IdCodeName<int>>> GetCitiesByState(int stateId)
    {
        if (!await IsStateAllowed(stateId))
            return new List<IdCodeName<int>>();

        var cities = await _cacheService.GetOrCreateAsync("Place.Cities.ByState." + stateId,
            async () => await _awqatSalahApiService.CallService<List<IdCodeName<int>>>($"/api/Place/Cities/{stateId}", MethodOption.Get, null, new CancellationToken()));
        return await ApplyScope(cities, x => x.Id, scope => scope.CityIds);
    }

    /// <summary>
    /// İlgili Eyaletin, Şehir/İlçe bilgilerini getirir. V2
    /// </summary>
    /// <param name="stateId">Eyalet Id</param>
    /// <returns></returns>
    public async Task<List<CityWithParentsModel>> GetCitiesByStateV2(int stateId)
    {
        if (!await IsStateAllowed(stateId))
            return new List<CityWithParentsModel>();

        var cities = await _cacheService.GetOrCreateAsync("Place.V2.Cities.ByState." + stateId,
            async () => await _awqatSalahApiService.CallService<List<CityWithParentsModel>>($"/api/v2/Place/Cities/{stateId}", MethodOption.Get, null, new CancellationToken()));
        return await ApplyScope(cities, x => x.Id, scope => scope.CityIds);
    }

    /// <summary>
    /// İlgili Şehir/İlçe bilgilerini, namaz vakitleri servisinden getirir.
    /// </summary>
    /// <param name="cityId">Şehir/İlçe</param>
    /// <returns></returns>
    public async Task<CityDetailModel> GetCity(int cityId)
    {
        if (!await IsCityAllowed(cityId))
            throw new InvalidTransactionException(Dictionary.InvalidCityId);

        return await _cacheService.GetOrCreateAsync("Place.City." + cityId,
            async () => await _awqatSalahApiService.CallService<CityDetailModel>($"/api/Place/CityDetail/{cityId}", MethodOption.Get, null, new CancellationToken()));
    }

    /// <summary>
    /// Şehir kimliği geçerli ve sunulmasına izin verilen bir şehre ait mi? Önbellekteki şehir listesiyle karşılaştırır;
    /// yukarı akışa (Diyanet) gitmez. Şehir listesi alınamazsa: kısıt yoksa istek geçirilir, kısıt varsa reddedilir.
    /// </summary>
    public async Task<bool> IsCityAllowed(int cityId)
    {
        if (!_settings.ValidateCityIds && !_settings.IsRestricted)
            return true;

        var scope = await GetScope();
        if (scope is null)
            return !_settings.IsRestricted;

        return scope.CityIds.Contains(cityId);
    }

    private async Task<bool> IsCountryAllowed(int countryId)
    {
        if (!_settings.ValidateCityIds && !_settings.IsRestricted)
            return true;

        var scope = await GetScope();
        if (scope is null)
            return !_settings.IsRestricted;

        return scope.CountryIds.Contains(countryId);
    }

    private async Task<bool> IsStateAllowed(int stateId)
    {
        if (!_settings.ValidateCityIds && !_settings.IsRestricted)
            return true;

        var scope = await GetScope();
        if (scope is null)
            return !_settings.IsRestricted;

        return scope.StateIds.Contains(stateId);
    }

    /// <summary>Süzülmemiş şehir listesi (V2). Kapsam bu listeden üretilir.</summary>
    private async Task<List<CityWithParentsModel>> GetAllCitiesV2()
    {
        return await _cacheService.GetOrCreateAsync("Place.V2.Cities",
            async () => await _awqatSalahApiService.CallService<List<CityWithParentsModel>>("api/v2/Place/Cities", MethodOption.Get, null, new CancellationToken()));
    }

    private async Task<PlaceScope?> GetScope()
    {
        return await _cacheService.GetOrCreateAsync<PlaceScope>("Place.V2.Scope", async () =>
        {
            var cities = await GetAllCitiesV2();
            return cities is null ? null! : PlaceScope.Build(cities, _settings);
        }, DateTime.Now.Add(ScopeLifetime));
    }

    /// <summary>
    /// Ülke/şehir kısıtı tanımlıysa listeyi izinli kimliklerle süzer; tanımlı değilse listeyi olduğu gibi döndürür.
    /// Kapsam hesaplanamazsa (şehir listesi alınamadı) kısıtı garanti etmek için boş liste döner.
    /// </summary>
    private async Task<List<T>> ApplyScope<T>(List<T> items, Func<T, int> idSelector, Func<PlaceScope, HashSet<int>> allowedIds)
    {
        if (items is null || !_settings.IsRestricted)
            return items!;

        var scope = await GetScope();
        if (scope is null)
            return new List<T>();

        var allowed = allowedIds(scope);
        return items.Where(x => allowed.Contains(idSelector(x))).ToList();
    }

    private async Task<List<CityModel>> GetAllCities()
    {
        return await _cacheService.GetOrCreateAsync("Place.AllCities",
            async () => await _awqatSalahApiService.CallService<List<CityModel>>($"/api/Place/Cities", MethodOption.Get, null, new CancellationToken()));
    }
}
