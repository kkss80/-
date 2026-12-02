using BowlingClub.Api.Models;

namespace BowlingClub.Api.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext db)
    {
        // 16 дорожек
        if (!db.Lanes.Any())
        {
            for (int i = 1; i <= 16; i++)
            {
                db.Lanes.Add(new Lane { Number = i, IsBlocked = false });
            }
        }

        // график работы (25 = 01:00, 27 = 03:00)
        if (!db.WorkingHours.Any())
        {
            DayOfWeek[] weekdays =
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday
            };

            foreach (var day in weekdays)
            {
                db.WorkingHours.Add(new WorkingHours { Day = day, OpenHour = 12, CloseHour = 25 });
            }

            db.WorkingHours.Add(new WorkingHours { Day = DayOfWeek.Friday, OpenHour = 12, CloseHour = 27 });
            db.WorkingHours.Add(new WorkingHours { Day = DayOfWeek.Saturday, OpenHour = 10, CloseHour = 27 });
            db.WorkingHours.Add(new WorkingHours { Day = DayOfWeek.Sunday, OpenHour = 10, CloseHour = 25 });
        }

        // тарифы из таблицы
        if (!db.Tariffs.Any())
        {
            DayOfWeek[] weekdays =
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday
            };

            foreach (var day in weekdays)
            {
                db.Tariffs.Add(MakeTariff(day, 12, 18, 1290));
                db.Tariffs.Add(MakeTariff(day, 18, 25, 1800));
            }

            db.Tariffs.Add(MakeTariff(DayOfWeek.Friday, 12, 18, 1290));
            db.Tariffs.Add(MakeTariff(DayOfWeek.Friday, 18, 27, 2400));

            db.Tariffs.Add(MakeTariff(DayOfWeek.Saturday, 10, 12, 1290));
            db.Tariffs.Add(MakeTariff(DayOfWeek.Saturday, 12, 18, 1980));
            db.Tariffs.Add(MakeTariff(DayOfWeek.Saturday, 18, 27, 2400));

            db.Tariffs.Add(MakeTariff(DayOfWeek.Sunday, 10, 12, 1290));
            db.Tariffs.Add(MakeTariff(DayOfWeek.Sunday, 12, 23, 2190));
            db.Tariffs.Add(MakeTariff(DayOfWeek.Sunday, 23, 25, 1980));
        }

        // администратор по умолчанию
        if (!db.Users.Any(u => u.Role == UserRole.Admin))
        {
            db.Users.Add(new User
            {
                Login = "admin",
                Name = "Администратор",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                Role = UserRole.Admin
            });
        }

        db.SaveChanges();
    }

    private static Tariff MakeTariff(DayOfWeek day, int from, int to, int price)
    {
        return new Tariff { Day = day, FromHour = from, ToHour = to, PricePerHour = price };
    }
}