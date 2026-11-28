namespace BowlingClub.Api.Models;

public class Tariff
{
    public int Id { get; set; }
    public DayOfWeek Day { get; set; }
    public int FromHour { get; set; }       // включительно
    public int ToHour { get; set; }         // не включительно; часы после полуночи: 24, 25, 26...
    public int PricePerHour { get; set; }   // цена за час с одной дорожки
}