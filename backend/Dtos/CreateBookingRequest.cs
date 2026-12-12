namespace BowlingClub.Api.Dtos;

public class CreateBookingRequest
{
    public string Date { get; set; } = "";    // "2026-12-19"
    public int StartHour { get; set; }
    public int DurationHours { get; set; }
    public int PlayersCount { get; set; }
}