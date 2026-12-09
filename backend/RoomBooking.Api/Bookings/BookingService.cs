using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RoomBooking.Api.Data;

namespace RoomBooking.Api.Bookings;

public sealed class BookingService(BookingDb db, TimeProvider clock, TimeZoneInfo officeZone)
{
    public Task<List<RoomResponse>> GetRooms(CancellationToken ct) =>
        db.Rooms.OrderBy(r => r.Floor).ThenBy(r => r.Name)
            .Select(r => new RoomResponse(r.Id, r.Name, r.Capacity, r.Floor)).ToListAsync(ct);

    public async Task<IReadOnlyList<BookingResponse>> GetSchedule(int roomId, DateOnly date, CancellationToken ct)
    {
        await RequireRoom(roomId, ct);
        var start = date.ToDateTime(TimeOnly.MinValue);
        var end = date.ToDateTime(TimeOnly.MaxValue);
        var bookings = await db.Bookings.AsNoTracking()
            .Where(b => b.RoomId == roomId && b.StartTime >= start && b.StartTime <= end)
            .OrderBy(b => b.StartTime).ToListAsync(ct);
        return bookings.Select(BookingResponse.From).ToList();
    }

    public async Task<BookingResponse> Create(CreateBooking request, CancellationToken ct)
    {
        var start = request.StartTime.GetValueOrDefault();
        var end = request.EndTime.GetValueOrDefault();
        ValidateTimes(start, end);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await RequireRoom(request.RoomId, ct);
        await LockRoom(request.RoomId, ct);

        if (await db.Bookings.AnyAsync(b =>
            b.RoomId == request.RoomId && b.StartTime < end && start < b.EndTime, ct))
            throw new BookingException(409, "This room is already booked during that time.");

        ValidateTimes(start, end);
        var booking = new Booking
        {
            RoomId = request.RoomId,
            Title = request.Title.Trim(),
            BookedBy = request.BookedBy.Trim(),
            StartTime = start,
            EndTime = end,
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return BookingResponse.From(booking);
    }

    public async Task Cancel(int id, CancellationToken ct)
    {
        if (await db.Bookings.Where(b => b.Id == id).ExecuteDeleteAsync(ct) == 0)
            throw new BookingException(404, "Booking not found.");
    }

    private async Task LockRoom(int roomId, CancellationToken ct)
    {
        // The lock belongs to the SQL transaction and is shared by all API instances.
        var result = new SqlParameter("result", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var resource = $"room-booking:{roomId}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            EXEC {result} = sys.sp_getapplock
                @Resource = {resource},
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 10000;
            """, ct);

        if ((int)result.Value < 0)
            throw new BookingException(503, "The room is busy. Try booking again.");
    }

    private async Task RequireRoom(int id, CancellationToken ct)
    {
        if (!await db.Rooms.AnyAsync(r => r.Id == id, ct))
            throw new BookingException(404, "Room not found.");
    }

    private void ValidateTimes(DateTime start, DateTime end)
    {
        if (start.Kind != DateTimeKind.Unspecified || end.Kind != DateTimeKind.Unspecified)
            throw new BookingException(400, "Use office-local times without a UTC offset.");
        if (end <= start)
            throw new BookingException(400, "End time must be after start time.");
        if (start.Date != end.Date || start.TimeOfDay < TimeSpan.FromHours(8) || end.TimeOfDay > TimeSpan.FromHours(20))
            throw new BookingException(400, "Book between 08:00 and 20:00 on the same day.");
        if (end - start > TimeSpan.FromHours(4))
            throw new BookingException(400, "Bookings can last up to four hours.");
        if (start < TimeZoneInfo.ConvertTime(clock.GetUtcNow(), officeZone).DateTime)
            throw new BookingException(400, "Start time cannot be in the past.");
    }
}
