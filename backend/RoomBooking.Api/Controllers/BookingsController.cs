using Microsoft.AspNetCore.Mvc;
using RoomBooking.Api.Bookings;

namespace RoomBooking.Api.Controllers;

[ApiController]
[Route("api/bookings")]
public sealed class BookingsController(BookingService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<BookingResponse>(201)]
    public async Task<ActionResult<BookingResponse>> Create(CreateBooking request, CancellationToken ct) =>
        StatusCode(201, await service.Create(request, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        await service.Cancel(id, ct);
        return NoContent();
    }
}
