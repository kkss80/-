using System.Globalization;
using BowlingClub.Api.Data;
using Microsoft.AspNetCore.Mvc;

namespace BowlingClub.Api.Controllers;

[ApiController]
[Route("api/v1/price")]
public class PriceController : ControllerBase
{
    private const int PlayersPerLane = 7;
    private readonly AppDbContext _db;

    public PriceController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult Calculate(string? date, int startHour, int durationHours, int players)
    {
        // 1. дата
        if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime day))
        {
            return BadRequest(new { error = "Дата должна быть в формате ГГГГ-ММ-ДД" });
        }
        if (day.Date < DateTime.Today)
        {
            return BadRequest(new { error = "Нельзя рассчитать цену на прошедшую дату" });
        }

        // 2. длительность
        if (durationHours < 1 || durationHours > 3)
        {
            return BadRequest(new { error = "Длительность игры должна быть от 1 до 3 часов" });
        }

        // 3. игроки и дорожки
        int maxPlayers = _db.Lanes.Count() * PlayersPerLane;
        if (players < 1 || players > maxPlayers)
        {
            return BadRequest(new { error = $"Число игроков должно быть от 1 до {maxPlayers}" });
        }
        int lanesCount = (players + PlayersPerLane - 1) / PlayersPerLane;

        // 4. график работы
        var workingHours = _db.WorkingHours.FirstOrDefault(w => w.Day == day.DayOfWeek);
        if (workingHours == null)
        {
            return BadRequest(new { error = "В этот день клуб не работает" });
        }
        if (startHour < workingHours.OpenHour || startHour + durationHours > workingHours.CloseHour)
        {
            return BadRequest(new
            {
                error = $"В этот день клуб работает с {FormatHour(workingHours.OpenHour)} до {FormatHour(workingHours.CloseHour)}, игра должна целиком попадать в это время"
            });
        }

        return Ok(new { lanesCount });
    }
    // 24 -> "00:00", 25 -> "01:00"
    private static string FormatHour(int hour)
    {
        return (hour % 24).ToString("00") + ":00";
    }
}