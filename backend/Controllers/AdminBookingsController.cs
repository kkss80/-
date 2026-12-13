using System.Globalization;
using BowlingClub.Api.Data;
using BowlingClub.Api.Dtos;
using BowlingClub.Api.Models;
using BowlingClub.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BowlingClub.Api.Controllers;

[ApiController]
[Route("api/v1/admin/bookings")]
[Authorize(Roles = "Admin")]
public class AdminBookingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminBookingsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult GetAll(string? date)
    {
        BookingRules.ExpireOldPending(_db);

        var query = _db.Bookings
            .Include(b => b.User)
            .Include(b => b.BookingLanes)
            .ThenInclude(bl => bl.Lane)
            .AsQueryable();

        if (!string.IsNullOrEmpty(date))
        {
            if (!TryParseDay(date, out DateTime day))
            {
                return BadRequest(new { error = "Дата должна быть в формате ГГГГ-ММ-ДД" });
            }
            var dayEnd = day.Date.AddDays(1);
            query = query.Where(b => b.Date >= day.Date && b.Date < dayEnd);
        }

        var bookings = query
            .OrderByDescending(b => b.Date)
            .ThenBy(b => b.StartHour)
            .ToList();

        return Ok(bookings.Select(b => ToResponse(b)).ToList());
    }

        [HttpPost]
    public IActionResult Create(AdminCreateBookingRequest request)
    {
        BookingRules.ExpireOldPending(_db);

        string login = request.UserLogin.Trim().ToLower();
        var user = _db.Users.FirstOrDefault(u => u.Login == login);
        if (user == null)
        {
            return NotFound(new { error = "Клиент с таким логином не найден" });
        }

        if (!TryParseDay(request.Date, out DateTime day))
        {
            return BadRequest(new { error = "Дата должна быть в формате ГГГГ-ММ-ДД" });
        }

        string? error = BookingRules.Validate(_db, day, request.StartHour, request.DurationHours, request.PlayersCount);
        if (error != null)
        {
            return BadRequest(new { error });
        }

        int lanesNeeded = BookingRules.LanesNeeded(request.PlayersCount);
        var freeLaneIds = BookingRules.FindFreeLaneIds(_db, day, request.StartHour, request.DurationHours);
        if (freeLaneIds.Count < lanesNeeded)
        {
            return Conflict(new { error = $"Недостаточно свободных дорожек: нужно {lanesNeeded}, свободно {freeLaneIds.Count}" });
        }

        int pricePerLane = BookingRules.PricePerLane(_db, day, request.StartHour, request.DurationHours);
        if (pricePerLane < 0)
        {
            return BadRequest(new { error = "Для выбранного времени не задан тариф" });
        }

        var booking = new Booking
        {
            UserId = user.Id,
            Date = day.Date,
            StartHour = request.StartHour,
            DurationHours = request.DurationHours,
            PlayersCount = request.PlayersCount,
            LanesCount = lanesNeeded,
            TotalPrice = pricePerLane * lanesNeeded,
            Status = request.Paid ? BookingStatus.Paid : BookingStatus.Pending,
            CreatedAt = DateTime.Now
        };

        foreach (int laneId in freeLaneIds.Take(lanesNeeded))
        {
            booking.BookingLanes.Add(new BookingLane { LaneId = laneId });
        }

        _db.Bookings.Add(booking);
        _db.SaveChanges();

        // оплата на месте: записываем платёж, чтобы возврат при отмене работал так же
        if (request.Paid)
        {
            _db.Payments.Add(new Payment
            {
                BookingId = booking.Id,
                Amount = booking.TotalPrice,
                Status = PaymentStatus.Paid,
                PaidAt = DateTime.Now
            });
            _db.SaveChanges();
        }

        return Ok(ToResponse(LoadBooking(booking.Id)!));
    }

        [HttpPut("{id:int}")]
    public IActionResult Update(int id, CreateBookingRequest request)
    {
        BookingRules.ExpireOldPending(_db);

        var booking = LoadBooking(id);
        if (booking == null)
        {
            return NotFound(new { error = "Бронь не найдена" });
        }
        if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Paid)
        {
            return Conflict(new { error = "Эту бронь уже нельзя изменить" });
        }

        if (!TryParseDay(request.Date, out DateTime day))
        {
            return BadRequest(new { error = "Дата должна быть в формате ГГГГ-ММ-ДД" });
        }

        string? error = BookingRules.Validate(_db, day, request.StartHour, request.DurationHours, request.PlayersCount);
        if (error != null)
        {
            return BadRequest(new { error });
        }

        int lanesNeeded = BookingRules.LanesNeeded(request.PlayersCount);
        var freeLaneIds = BookingRules.FindFreeLaneIds(_db, day, request.StartHour, request.DurationHours, booking.Id);
        if (freeLaneIds.Count < lanesNeeded)
        {
            return Conflict(new { error = $"Недостаточно свободных дорожек: нужно {lanesNeeded}, свободно {freeLaneIds.Count}" });
        }

        int pricePerLane = BookingRules.PricePerLane(_db, day, request.StartHour, request.DurationHours);
        if (pricePerLane < 0)
        {
            return BadRequest(new { error = "Для выбранного времени не задан тариф" });
        }

        booking.Date = day.Date;
        booking.StartHour = request.StartHour;
        booking.DurationHours = request.DurationHours;
        booking.PlayersCount = request.PlayersCount;
        booking.LanesCount = lanesNeeded;
        booking.TotalPrice = pricePerLane * lanesNeeded;

        // если бронь уже оплачена, сумма платежа становится новой суммой брони
        // (разницу клиент и администратор решают на месте)
        if (booking.Status == BookingStatus.Paid)
        {
            var payment = _db.Payments.FirstOrDefault(p => p.BookingId == booking.Id);
            if (payment != null)
            {
                payment.Amount = booking.TotalPrice;
            }
        }

        // старые дорожки убираем, назначаем новые
        _db.BookingLanes.RemoveRange(booking.BookingLanes);
        foreach (int laneId in freeLaneIds.Take(lanesNeeded))
        {
            _db.BookingLanes.Add(new BookingLane { BookingId = booking.Id, LaneId = laneId });
        }
        _db.SaveChanges();

        _db.ChangeTracker.Clear();
        return Ok(ToResponse(LoadBooking(id)!));
    }

        [HttpPost("{id:int}/cancel")]
    public IActionResult Cancel(int id)
    {
        BookingRules.ExpireOldPending(_db);

        var booking = LoadBooking(id);
        if (booking == null)
        {
            return NotFound(new { error = "Бронь не найдена" });
        }
        if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Paid)
        {
            return Conflict(new { error = "Эту бронь уже нельзя отменить" });
        }

        var start = booking.Date.AddHours(booking.StartHour);
        if (start <= DateTime.Now)
        {
            return BadRequest(new { error = "Игра уже началась или прошла, отмена невозможна" });
        }

        // то же правило возврата, что и у клиента: больше 24 часов до начала это вся сумма, иначе 50%
        int refund = 0;
        if (booking.Status == BookingStatus.Paid)
        {
            var payment = _db.Payments.FirstOrDefault(p => p.BookingId == booking.Id);
            if (payment != null)
            {
                double hoursLeft = (start - DateTime.Now).TotalHours;
                refund = hoursLeft > 24 ? payment.Amount : payment.Amount / 2;

                payment.Status = PaymentStatus.Refunded;
                payment.RefundAmount = refund;
                payment.RefundedAt = DateTime.Now;
            }
        }

        booking.Status = BookingStatus.Cancelled;
        _db.SaveChanges();

        return Ok(new { booking = ToResponse(booking), refundAmount = refund });
    }

    // ---------- вспомогательные методы ----------

    private static bool TryParseDay(string? text, out DateTime day)
    {
        return DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
    }

    private Booking? LoadBooking(int id)
    {
        return _db.Bookings
            .Include(b => b.User)
            .Include(b => b.BookingLanes)
            .ThenInclude(bl => bl.Lane)
            .FirstOrDefault(b => b.Id == id);
    }

    private static object ToResponse(Booking b)
    {
        return new
        {
            b.Id,
            UserLogin = b.User!.Login,
            UserName = b.User.Name,
            Date = b.Date.ToString("yyyy-MM-dd"),
            b.StartHour,
            Time = BookingRules.FormatHour(b.StartHour) + "–" + BookingRules.FormatHour(b.StartHour + b.DurationHours),
            b.DurationHours,
            b.PlayersCount,
            b.LanesCount,
            Lanes = b.BookingLanes.Select(bl => bl.Lane!.Number).OrderBy(n => n).ToList(),
            b.TotalPrice,
            Status = b.Status.ToString(),
            b.CreatedAt
        };
    }
}