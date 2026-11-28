namespace BowlingClub.Api.Models;

public class WorkingHours
{
    public int Id { get; set; }
    public DayOfWeek Day { get; set; }
    public int OpenHour { get; set; }     // например 12
    public int CloseHour { get; set; }    // 25 означает 01:00 следующих суток
}