namespace DiyanetNamazVakti.Api.Service.Interfaces;

public interface IIslamicReligiousDayService
{
    Task<List<IslamicReligiousDayModel>> ByDay(DateTime date);

    Task<List<IslamicReligiousDayModel>> ByYear(int year);
}
