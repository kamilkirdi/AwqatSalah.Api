namespace DiyanetNamazVakti.Api.Core.Settings;

/// <summary>Namaz vakti uçlarının davranış ayarları.</summary>
public class PrayerTimeSettings : IPrayerTimeSettings
{
    /// <summary>
    /// true ise Daily ve Weekly yanıtları, önbellekteki Monthly kaydından türetilir: bellek ve yukarı akış kotası yaklaşık
    /// üçte bire iner, gece yarısı toplu yenileme de ortadan kalkar. Türetilemezse (aylık veride gün eksikse ya da tarih
    /// okunamazsa) ilgili yukarı akış ucuna gidilir. Yukarı akış Daily/Weekly biçimi farklıysa false yapın.
    /// </summary>
    public bool DeriveDailyAndWeeklyFromMonthly { get; set; } = true;

    /// <summary>
    /// <c>POST /api/AwqatSalah/Yearly</c> ucunu genel erişime açar. Varsayılan <c>false</c>: istemcinin keyfi tarih
    /// aralıkları göndererek önbelleği aşmasını ve Diyanet 5-istek kotasını tüketmesini önlemek için kapalıdır
    /// (yalnızca <c>admin</c> kapsamlı istemcilere izin verilir).
    /// </summary>
    public bool EnableYearlyEndpoint { get; set; } = false;
}
