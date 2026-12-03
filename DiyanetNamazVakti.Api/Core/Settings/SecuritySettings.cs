namespace DiyanetNamazVakti.Api.Core.Settings;

/// <summary>
/// Tarayıcıdan (başka bir kaynaktan) gelen isteklere izin verilen kaynaklar.
/// Boşsa: Development ortamında hepsi serbest, diğer ortamlarda yalnızca aynı kaynak.
/// <c>"*"</c> yazılırsa her kaynağa izin verilir.
/// </summary>
public class CorsSettings
{
    public List<string> AllowedOrigins { get; set; } = new();
}

/// <summary>
/// Ters vekil (nginx, IIS, bulut yük dengeleyici) arkasında çalışırken gerçek istemci IP'sinin alınması.
/// Güvenlik gereği yalnızca burada tanımlı vekillerin X-Forwarded-* başlıklarına güvenilir.
/// (Konteynerlerde ASPNETCORE_FORWARDEDHEADERS_ENABLED=true ortam değişkeni de kullanılabilir.)
/// </summary>
public class ForwardedHeadersSettings
{
    public bool Enabled { get; set; }

    /// <summary>Güvenilen vekil IP adresleri (örn. "10.0.0.5").</summary>
    public List<string> KnownProxies { get; set; } = new();

    /// <summary>Güvenilen vekil ağları, CIDR biçiminde (örn. "10.0.0.0/8").</summary>
    public List<string> KnownNetworks { get; set; } = new();
}
