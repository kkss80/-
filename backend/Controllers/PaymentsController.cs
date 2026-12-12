using System.Security.Claims;
using BowlingClub.Api.Data;
using BowlingClub.Api.Dtos;
using BowlingClub.Api.Models;
using BowlingClub.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BowlingClub.Api.Controllers;

[ApiController]
[Route("api/v1/payments")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public PaymentsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    public IActionResult Pay(PayRequest request)
    {
        BookingRules.ExpireOldPending(_db);

        var booking = _db.Bookings.FirstOrDefault(b => b.Id == request.BookingId);
        if (booking == null || booking.UserId != GetUserId())
        {
            return NotFound(new { error = "Бронь не найдена" });
        }

        if (booking.Status == BookingStatus.Paid)
        {
            return Conflict(new { error = "Бронь уже оплачена" });
        }
        if (booking.Status == BookingStatus.Expired)
        {
            return Conflict(new { error = "Время на оплату истекло, создайте бронь заново" });
        }
        if (booking.Status == BookingStatus.Cancelled)
        {
            return Conflict(new { error = "Бронь отменена" });
        }

        string? cardError = CheckCard(request);
        if (cardError != null)
        {
            return BadRequest(new { error = cardError });
        }

        // имитация платёжной системы: карты, заканчивающиеся на 0000, банк «отклоняет»
        string number = request.CardNumber.Replace(" ", "");
        if (number.EndsWith("0000"))
        {
            return StatusCode(402, new { status = "Declined", error = "Платёж отклонён банком" });
        }

        var payment = new Payment
        {
            BookingId = booking.Id,
            Amount = booking.TotalPrice,
            Status = PaymentStatus.Paid,
            PaidAt = DateTime.Now
        };
        _db.Payments.Add(payment);
        booking.Status = BookingStatus.Paid;
        _db.SaveChanges();

        return Ok(new
        {
            paymentId = payment.Id,
            bookingId = booking.Id,
            amount = payment.Amount,
            paymentStatus = payment.Status.ToString(),
            bookingStatus = booking.Status.ToString(),
            paidAt = payment.PaidAt
        });
    }

    [HttpGet("booking/{bookingId:int}")]
    public IActionResult GetStatus(int bookingId)
    {
        BookingRules.ExpireOldPending(_db);

        var booking = _db.Bookings.FirstOrDefault(b => b.Id == bookingId);
        if (booking == null || booking.UserId != GetUserId())
        {
            return NotFound(new { error = "Бронь не найдена" });
        }

        var payment = _db.Payments.FirstOrDefault(p => p.BookingId == bookingId);

        return Ok(new
        {
            bookingId,
            bookingStatus = booking.Status.ToString(),
            paymentStatus = payment == null ? "NotPaid" : payment.Status.ToString(),
            amount = payment?.Amount,
            paidAt = payment?.PaidAt,
            refundAmount = payment?.RefundAmount,
            refundedAt = payment?.RefundedAt
        });
    }

    // вспомогательные методы 

    private int GetUserId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    // возвращает текст ошибки или null; данные карты нигде не сохраняются
    private static string? CheckCard(PayRequest r)
    {
        string number = (r.CardNumber ?? "").Replace(" ", "");
        if (number.Length != 16 || !number.All(char.IsDigit))
        {
            return "Номер карты должен состоять из 16 цифр";
        }

        string[] parts = (r.Expiry ?? "").Split('/');
        if (parts.Length != 2 || parts[1].Length != 2
            || !int.TryParse(parts[0], out int month)
            || !int.TryParse(parts[1], out int year)
            || month < 1 || month > 12)
        {
            return "Срок действия должен быть в формате ММ/ГГ";
        }

        // карта действует до конца указанного месяца
        var validUntil = new DateTime(2000 + year, month, 1).AddMonths(1);
        if (validUntil <= DateTime.Today)
        {
            return "Срок действия карты истёк";
        }

        string cvv = r.Cvv ?? "";
        if (cvv.Length != 3 || !cvv.All(char.IsDigit))
        {
            return "CVV должен состоять из 3 цифр";
        }

        return null;
    }
}