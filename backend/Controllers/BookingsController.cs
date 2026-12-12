using System.Globalization;
using System.Security.Claims;
using BowlingClub.Api.Data;
using BowlingClub.Api.Dtos;
using BowlingClub.Api.Models;
using BowlingClub.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BowlingClub.Api.Controllers;

[ApiController]
[Route("api/v1/bookings")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public BookingsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    public IActionResult Create(CreateBookingRequest request)
    {
        BookingRules.ExpireOldPending(_db);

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
            UserId = GetUserId(),
            Date = day.Date,
            StartHour = request.StartHour,
            DurationHours = request.DurationHours,
            PlayersCount = request.PlayersCount,
            LanesCount = lanesNeeded,
            TotalPrice = pricePerLane * lanesNeeded,
            Status = BookingStatus.Pending,
            CreatedAt = DateTime.Now
        };

        foreach (int laneId in freeLaneIds.Take(lanesNeeded))
        {
            booking.BookingLanes.Add(new BookingLane { LaneId = laneId });
        }

        _db.Bookings.Add(booking);
        _db.SaveChanges();

        return Ok(ToResponse(LoadBooking(booking.Id)!));
    }

    [HttpGet("my")]
    public IActionResult My()
    {
        BookingRules.ExpireOldPending(_db);

        int userId = GetUserId();
        var bookings = _db.Bookings
            .Include(b => b.BookingLanes)
            .ThenInclude(bl => bl.Lane)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToList();

        return Ok(bookings.Select(b => ToResponse(b)).ToList());
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        BookingRules.ExpireOldPending(_db);

        var booking = LoadBooking(id);
        if (booking == null || booking.UserId != GetUserId())
        {
            return NotFound(new { error = "Бронь не найдена" });
        }

        return Ok(ToResponse(booking));
    }

    // вспомогательные методы 

    private int GetUserId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    private static bool TryParseDay(string? text, out DateTime day)
    {
        return DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
    }

    private Booking? LoadBooking(int id)
    {
        return _db.Bookings
            .Include(b => b.BookingLanes)
            .ThenInclude(bl => bl.Lane)
            .FirstOrDefault(b => b.Id == id);
    }

    private static object ToResponse(Booking b)
    {
        return new
        {
            b.Id,
            Date = b.Date.ToString("yyyy-MM-dd"),
            b.StartHour,
            Time = BookingRules.FormatHour(b.StartHour) + "–" + BookingRules.FormatHour(b.StartHour + b.DurationHours),
            b.DurationHours,
            b.PlayersCount,
            b.LanesCount,
            Lanes = b.BookingLanes.Select(bl => bl.Lane!.Number).OrderBy(n => n).ToList(),
            b.TotalPrice,
            Status = b.Status.ToString(),
            b.CreatedAt,
            PayBefore = b.Status == BookingStatus.Pending
                ? (DateTime?)b.CreatedAt.AddMinutes(BookingRules.PendingMinutes)
                : null
        };
    }
}