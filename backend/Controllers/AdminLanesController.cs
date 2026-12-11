using BowlingClub.Api.Data;
using BowlingClub.Api.Dtos;
using BowlingClub.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BowlingClub.Api.Controllers;

[ApiController]
[Route("api/v1/admin/lanes")]
[Authorize(Roles = "Admin")]
public class AdminLanesController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminLanesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        var lanes = _db.Lanes
            .OrderBy(l => l.Number)
            .Select(l => new { l.Id, l.Number, l.IsBlocked })
            .ToList();

        return Ok(lanes);
    }

        [HttpPut("{id}/block")]
    public IActionResult SetBlocked(int id, BlockLaneRequest request)
    {
        var lane = _db.Lanes.Find(id);
        if (lane == null)
        {
            return NotFound(new { error = "Дорожка не найдена" });
        }

        // блокировать нельзя, если на дорожке есть будущие брони
        if (request.IsBlocked && !lane.IsBlocked)
        {
            var futureBookings = GetFutureBookings(id);
            if (futureBookings.Count > 0)
            {
                return Conflict(new
                {
                    error = "На этой дорожке есть будущие брони, блокировка невозможна",
                    bookingIds = futureBookings.Select(b => b.Id).ToList()
                });
            }
        }

        lane.IsBlocked = request.IsBlocked;
        _db.SaveChanges();

        return Ok(new { lane.Id, lane.Number, lane.IsBlocked });
    }

    // брони дорожки, которые ещё не закончились (только ожидающие оплаты и оплаченные)
    private List<Booking> GetFutureBookings(int laneId)
    {
        var bookings = _db.BookingLanes
            .Where(bl => bl.LaneId == laneId)
            .Select(bl => bl.Booking!)
            .Where(b => b.Status == BookingStatus.Pending || b.Status == BookingStatus.Paid)
            .ToList();

        var now = DateTime.Now;

        // час окончания считаем уже в C#: рабочий день + (час начала + длительность)
        return bookings
            .Where(b => b.Date.Date.AddHours(b.StartHour + b.DurationHours) > now)
            .ToList();
    }
}