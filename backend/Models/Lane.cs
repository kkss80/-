namespace BowlingClub.Api.Models;

public class Lane
{
    public int Id { get; set; }
    public int Number { get; set; }          // номер дорожки: 1..16
    public bool IsBlocked { get; set; }      // заблокирована админом
}
