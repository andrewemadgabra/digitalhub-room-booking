using Microsoft.EntityFrameworkCore;

namespace RoomBooking.Api.Data;

public sealed class BookingDb(DbContextOptions<BookingDb> options) : DbContext(options)
{
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Room>().HasData(
            new Room(1, "Atlas", 4, 1),
            new Room(2, "Cedar", 6, 1),
            new Room(3, "Lotus", 8, 2),
            new Room(4, "Nile", 12, 2),
            new Room(5, "Horizon", 16, 3));
        model.Entity<Booking>().HasIndex(b => new { b.RoomId, b.StartTime });
        model.Entity<Booking>().HasOne<Room>().WithMany().HasForeignKey(b => b.RoomId);
    }
}

public sealed record Room(int Id, string Name, int Capacity, int Floor);

public sealed class Booking
{
    public int Id { get; set; }
    public int RoomId { get; init; }
    public required string Title { get; init; }
    public required string BookedBy { get; init; }
    public DateTime StartTime { get; init; }
    public DateTime EndTime { get; init; }
    public DateTime CreatedAt { get; init; }
}
