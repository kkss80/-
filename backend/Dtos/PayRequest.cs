namespace BowlingClub.Api.Dtos;

public class PayRequest
{
    public int BookingId { get; set; }
    public string CardNumber { get; set; } = "";
    public string Expiry { get; set; } = "";     // "12/30"
    public string Cvv { get; set; } = "";
}