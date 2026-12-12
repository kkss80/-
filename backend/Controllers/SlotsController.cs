using System.Globalization;
using BowlingClub.Api.Data;
using BowlingClub.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BowlingClub.Api.Controllers;

[ApiController]
[Route("api/v1/slots")]
public class SlotsController : ControllerBase
{
    private const int PlayersPerLane = 7;
    private readonly AppDbContext _db;

    public SlotsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult GetSlots(string? date, int durationHours, int players)
    {
        // 1. проверка входных данных
        if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime day))
        {
            return BadRequest(new { error = "Дата должна быть в формате ГГГГ-ММ-ДД" });
        }
        if (day.Date < DateTime.Today)
        {
            return BadRequest(new { error = "Нельзя смотреть слоты на прошедшую дату" });
        }
        if (durationHours < 1 || durationHours > 3)
        {
            return BadRequest(new { error = "Длительность игры должна быть от 1 до 3 часов" });
        }

        int maxPlayers = _db.Lanes.Count() * PlayersPerLane;
        if (players < 1 || players > maxPlayers)
        {
            return BadRequest(new { error = $"Число игроков должно быть от 1 до {maxPlayers}" });
        }
        int lanesNeeded = (players + PlayersPerLane - 1) / PlayersPerLane;

        // 2. график работы
        var workingHours = _db.WorkingHours.FirstOrDefault(w => w.Day == day.DayOfWeek);
        if (workingHours == null)
        {
            return BadRequest(new { error = "В этот день клуб не работает" });
        }

        // 3. незаблокированные дорожки
        var activeLaneIds = _db.Lanes.Where(l => !l.IsBlocked).Select(l => l.Id).ToList();

        // 4. слоты
        var slots = new List<object>();
        for (int start = workingHours.OpenHour; start + durationHours <= workingHours.CloseHour; start++)
        {
            int end = start + durationHours;
            int freeLanes = activeLaneIds.Count;

            slots.Add(new
            {
                startHour = start,
                time = FormatHour(start) + "–" + FormatHour(end),
                freeLanes,
                available = freeLanes >= lanesNeeded
            });
        }

        return Ok(new
        {
            date = day.ToString("yyyy-MM-dd"),
            durationHours,
            players,
            lanesNeeded,
            slots
        });
    }

    // 24 -> "00:00", 25 -> "01:00"
    private static string FormatHour(int hour)
    {
        return (hour % 24).ToString("00") + ":00";
    }
}