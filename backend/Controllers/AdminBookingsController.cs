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