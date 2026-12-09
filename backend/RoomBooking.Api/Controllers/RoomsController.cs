using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using RoomBooking.Api.Bookings;

namespace RoomBooking.Api.Controllers;

[ApiController]
[Route("api/rooms")]
public sealed class RoomsController(BookingService service) : ControllerBase
{
    [HttpGet]
    public Task<List<RoomResponse>> List(CancellationToken ct) => service.GetRooms(ct);

    [HttpGet("{id:int}/bookings")]
    public Task<IReadOnlyList<BookingResponse>> Schedule(int id, [FromQuery] string? date, CancellationToken ct)
    {
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            throw new BookingException(400, "Pass a schedule date in YYYY-MM-DD format.");
        return service.GetSchedule(id, day, ct);
    }
}
