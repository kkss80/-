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