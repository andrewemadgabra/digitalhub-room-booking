using System.ComponentModel.DataAnnotations;
using RoomBooking.Api.Data;

namespace RoomBooking.Api.Bookings;

public sealed record RoomResponse(int Id, string Name, int Capacity, int Floor);

public sealed class CreateBooking
{
    [Range(1, int.MaxValue)]
    public int RoomId { get; init; }

    [Required, StringLength(120)]
    public string Title { get; init; } = string.Empty;

    [Required, StringLength(120)]
    public string BookedBy { get; init; } = string.Empty;

    [Required]
    public DateTime? StartTime { get; init; }

    [Required]
    public DateTime? EndTime { get; init; }
}

public sealed record BookingResponse(
    int Id, int RoomId, string Title, string BookedBy,
    DateTime StartTime, DateTime EndTime, DateTimeOffset CreatedAt)
{
    public static BookingResponse From(Booking booking) => new(
        booking.Id, booking.RoomId, booking.Title, booking.BookedBy,
        booking.StartTime, booking.EndTime, new DateTimeOffset(booking.CreatedAt, TimeSpan.Zero));
}

public sealed class BookingException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}
