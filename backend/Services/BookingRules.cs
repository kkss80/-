using BowlingClub.Api.Data;
using BowlingClub.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace BowlingClub.Api.Services;

public static class BookingRules
{
    public const int PlayersPerLane = 7;
    public const int PendingMinutes = 15;

    // 24 -> "00:00", 25 -> "01:00"
    public static string FormatHour(int hour)
    {
        return (hour % 24).ToString("00") + ":00";
    }

    public static int LanesNeeded(int players)
    {
        return (players + PlayersPerLane - 1) / PlayersPerLane;
    }

    // возвращает текст ошибки или null, если всё в порядке
    public static string? Validate(AppDbContext db, DateTime day, int startHour, int durationHours, int players)
    {
        if (day.Date < DateTime.Today)
        {
            return "Нельзя бронировать на прошедшую дату";
        }
        if (durationHours < 1 || durationHours > 3)
        {
            return "Длительность игры должна быть от 1 до 3 часов";
        }

        int maxPlayers = db.Lanes.Count() * PlayersPerLane;
        if (players < 1 || players > maxPlayers)
        {
            return $"Число игроков должно быть от 1 до {maxPlayers}";
        }

        var workingHours = db.WorkingHours.FirstOrDefault(w => w.Day == day.DayOfWeek);
        if (workingHours == null)
        {
            return "В этот день клуб не работает";
        }
        if (startHour < workingHours.OpenHour || startHour + durationHours > workingHours.CloseHour)
        {
            return $"В этот день клуб работает с {FormatHour(workingHours.OpenHour)} до {FormatHour(workingHours.CloseHour)}, игра должна целиком попадать в это время";
        }

        if (day.Date.AddHours(startHour) <= DateTime.Now)
        {
            return "Это время уже прошло";
        }

        return null;
    }

    // стоимость игры на одной дорожке; -1, если для какого-то часа нет тарифа
    public static int PricePerLane(AppDbContext db, DateTime day, int startHour, int durationHours)
    {
        var tariffs = db.Tariffs.Where(t => t.Day == day.DayOfWeek).ToList();
        int total = 0;

        for (int hour = startHour; hour < startHour + durationHours; hour++)
        {
            var tariff = tariffs.FirstOrDefault(t => hour >= t.FromHour && hour < t.ToHour);
            if (tariff == null)
            {
                return -1;
            }
            total += tariff.PricePerHour;
        }

        return total;
    }

    // Id свободных дорожек на интервал; excludeBookingId нужен при изменении брони,
    // чтобы бронь не мешала сама себе
    public static List<int> FindFreeLaneIds(AppDbContext db, DateTime day, int startHour, int durationHours, int excludeBookingId = 0)
    {
        var activeLaneIds = db.Lanes
            .Where(l => !l.IsBlocked)
            .OrderBy(l => l.Number)
            .Select(l => l.Id)
            .ToList();

        var dayStart = day.Date;
        var dayEnd = dayStart.AddDays(1);
        int end = startHour + durationHours;

        var bookings = db.Bookings
            .Include(b => b.BookingLanes)
            .Where(b => b.Date >= dayStart && b.Date < dayEnd && b.Id != excludeBookingId)
            .Where(b => b.Status == BookingStatus.Pending || b.Status == BookingStatus.Paid)
            .ToList();

        var busyLaneIds = new HashSet<int>();
        foreach (var booking in bookings)
        {
            bool overlaps = booking.StartHour < end && startHour < booking.StartHour + booking.DurationHours;
            if (overlaps)
            {
                foreach (var bookingLane in booking.BookingLanes)
                {
                    busyLaneIds.Add(bookingLane.LaneId);
                }
            }
        }

        return activeLaneIds.Where(id => !busyLaneIds.Contains(id)).ToList();
    }

    // неоплаченные брони старше 15 минут становятся просроченными
    public static void ExpireOldPending(AppDbContext db)
    {
        var limit = DateTime.Now.AddMinutes(-PendingMinutes);
        var oldBookings = db.Bookings
            .Where(b => b.Status == BookingStatus.Pending && b.CreatedAt <limit)
            .ToList();

        foreach (var booking in oldBookings)
        {
            booking.Status = BookingStatus.Expired;
        }

        if (oldBookings.Count > 0)
        {
            db.SaveChanges();
        }
    }
}