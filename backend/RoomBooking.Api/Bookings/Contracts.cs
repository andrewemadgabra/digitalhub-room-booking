using System.ComponentModel.DataAnnotations;
using RoomBooking.Api.Data;

namespace RoomBooking.Api.Bookings;

public sealed record RoomResponse(int Id, string Name, int Capacity, int Floor);

public sealed record CreateBooking(
    [property: Range(1, int.MaxValue)] int RoomId,
    [property: Required, StringLength(120)] string Title,
    [property: Required, StringLength(120)] string BookedBy,
    [property: Required] DateTime? StartTime,
    [property: Required] DateTime? EndTime);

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
