namespace DiyanetNamazVakti.Api.Service.Interfaces;

public interface ISignLanguageKhutbahService
{
    Task<SignLanguageKhutbahModel> ByDate(DateTime date);
}
