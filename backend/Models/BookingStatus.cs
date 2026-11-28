namespace BowlingClub.Api.Models;

public enum BookingStatus
{
    Pending,    // создана, ждёт оплаты
    Paid,       // оплачена, бронь подтверждена
    Cancelled,  // отменена
    Expired     // не оплатили вовремя
}