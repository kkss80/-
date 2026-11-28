namespace BowlingClub.Api.Models;

public class Payment
{
    public int Id { get; set; }

    public int BookingId { get; set; }
    public Booking? Booking { get; set; }

    public int Amount { get; set; }
    public PaymentStatus Status { get; set; }
    public DateTime PaidAt { get; set; }
    public int RefundAmount { get; set; }
    public DateTime? RefundedAt { get; set; }   // ? значит «может быть пустым»
}