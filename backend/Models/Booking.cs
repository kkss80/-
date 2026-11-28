namespace BowlingClub.Api.Models;

public class Booking
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public DateTime Date { get; set; }        // рабочий день клуба (только дата)
    public int StartHour { get; set; }        // час начала; 24 = 00:00, 25 = 01:00 и т.д.
    public int DurationHours { get; set; }    // 1..3
    public int PlayersCount { get; set; }
    public int LanesCount { get; set; }
    public int TotalPrice { get; set; }       // в рублях
    public BookingStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<BookingLane> BookingLanes { get; set; } = new();
}