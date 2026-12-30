using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using saifRestaurantApi.Dto;
using SaifRestaurantApi.DTOs;
using SaifRestaurantApi.Services;
using SaifRestaurantApi.Utility;

namespace SaifRestaurantApi.Controllers;

[ApiController]
[Authorize]
[Route("api/Dashboard")]
public sealed class DashboardController(
    DashboardService dashboard,
    OrderService orders,
    ReservationService reservations) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = SD.Role_Admin)]
    public async Task<IActionResult> Get(CancellationToken token) =>
        Ok(await dashboard.GetAsync(token));

    [HttpPost("orders")]
    [Authorize(Roles = SD.Role_Admin)]
    public async Task<IActionResult> CreateOrder(CreateOrderDto request, CancellationToken token) =>
        Respond(await orders.CreateAsync(request, token), TicketResponse.From);

    [HttpPut("orders/{id}/advance")]
    [Authorize(Roles = SD.Role_Admin)]
    public async Task<IActionResult> Advance(int id, CancellationToken token) =>
        Respond(await orders.ChangeStatusAsync(id, cancel: false, token), TicketResponse.From);

    [HttpPut("orders/{id}/cancel")]
    [Authorize(Roles = SD.Role_Admin)]
    public async Task<IActionResult> Cancel(int id, CancellationToken token) =>
        Respond(await orders.ChangeStatusAsync(id, cancel: true, token), TicketResponse.From);

    [HttpPost("reservations")]
    public async Task<IActionResult> CreateReservation(CreateReservationDto request, CancellationToken token) =>
        Respond(await reservations.CreateAsync(request, token), ReservationResponse.From);

    private IActionResult Respond<T>(Outcome<T> result, Func<T, object> map) where T : class => result.Error switch
    {
        Failure.Invalid => BadRequest(new { message = result.Message }),
        Failure.Missing => NotFound(new { message = result.Message }),
        Failure.Conflict => Conflict(new { message = result.Message }),
        _ => Ok(map(result.Value!))
    };
}
