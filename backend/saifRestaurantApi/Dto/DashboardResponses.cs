using SaifRestaurantApi.Models;

namespace SaifRestaurantApi.DTOs;

public sealed record DishResponse(int Id, int OrderTicketId, string Name, int Quantity, decimal? UnitPrice);

public sealed record TicketResponse(int Id, string Ordernum, string Table, string Orderstatus, string Readytime,
    decimal? Total, DateTimeOffset? CreatedAt, DateTimeOffset? ReadyAt, IReadOnlyList<DishResponse> Dishes)
{
    public static TicketResponse From(OrderTicket ticket) => new(
        ticket.Id, ticket.Ordernum, ticket.Table, ticket.Orderstatus, ticket.Readytime,
        ticket.Total, ticket.CreatedAt, ticket.ReadyAt,
        ticket.Dishes.Select(d => new DishResponse(d.Id, d.OrderTicketId, d.Name, d.Quantity, d.UnitPrice)).ToList());
}

public sealed record ReservationResponse(int Id, string Name, string Time, int Guests, string Table, string Phone, DateTime Date)
{
    public static ReservationResponse From(Reservation value) =>
        new(value.Id, value.Name, value.Time, value.Guests, value.Table, value.Phone, value.Date);
}
