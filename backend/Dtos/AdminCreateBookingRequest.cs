namespace BowlingClub.Api.Dtos;

public class AdminCreateBookingRequest
{
    public string UserLogin { get; set; } = "";
    public string Date { get; set; } = "";
    public int StartHour { get; set; }
    public int DurationHours { get; set; }
    public int PlayersCount { get; set; }
    public bool Paid { get; set; }            // true: оплата принята на месте
}