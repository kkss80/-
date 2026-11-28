using BowlingClub.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace BowlingClub.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Lane> Lanes { get; set; }
    public DbSet<WorkingHours> WorkingHours { get; set; }
    public DbSet<Tariff> Tariffs { get; set; }
    public DbSet<Booking> Bookings { get; set; }
    public DbSet<BookingLane> BookingLanes { get; set; }
    public DbSet<Payment> Payments { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // логин пользователя должен быть уникальным
        modelBuilder.Entity<User>().HasIndex(u => u.Login).IsUnique();
    }
}