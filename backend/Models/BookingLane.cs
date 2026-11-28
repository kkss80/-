namespace BowlingClub.Api.Models;

public class BookingLane
{
    public int Id { get; set; }

    public int BookingId { get; set; }
    public Booking? Booking { get; set; }

    public int LaneId { get; set; }
    public Lane? Lane { get; set; }
}