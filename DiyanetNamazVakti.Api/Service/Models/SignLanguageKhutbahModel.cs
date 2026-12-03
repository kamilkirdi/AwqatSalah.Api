namespace DiyanetNamazVakti.Api.Service.Models;

public class SignLanguageKhutbahModel
{
    [Display(Name = nameof(Dictionary.Id), ResourceType = typeof(Dictionary))]
    public Guid Id { get; set; }

    /// <summary>Hutbenin irat edildigi cuma gunu.</summary>
    [Display(Name = nameof(Dictionary.GregorianDate), ResourceType = typeof(Dictionary))]
    public DateTime KhutbahDate { get; set; }

    /// <summary>Hutbe konusu (or. "Ahilik Ahlaki").</summary>
    [Display(Name = nameof(Dictionary.Name), ResourceType = typeof(Dictionary))]
    public string Topic { get; set; } = string.Empty;

    /// <summary>YouTube video kimligi. Tam adresler icin asagidaki turetilmis alanlar kullanilmali.</summary>
    public string VideoId { get; set; } = string.Empty;

    public DateTime? PublishedAt { get; set; }

    /// <summary>Videonun izleme adresi.</summary>
    public string VideoUrl => string.IsNullOrEmpty(VideoId) ? null : "https://www.youtube.com/watch?v=" + VideoId;

    /// <summary>Uygulama icine gomulu oynatici icin adres.</summary>
    public string EmbedUrl => string.IsNullOrEmpty(VideoId) ? null : "https://www.youtube.com/embed/" + VideoId;

    /// <summary>Video kapak gorseli.</summary>
    public string ThumbnailUrl => string.IsNullOrEmpty(VideoId) ? null : $"https://i.ytimg.com/vi/{VideoId}/hqdefault.jpg";
}
