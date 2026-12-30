using Microsoft.EntityFrameworkCore;
using SaifRestaurantApi.Models;

namespace SaifRestaurantApi.Data;

public sealed class RestaurantRepository(AppDBContext db)
{
    public Task<OrderTicket?> FindOrderAsync(int id, CancellationToken token) =>
        db.OrderTickets.AsNoTracking().Include(t => t.Dishes).FirstOrDefaultAsync(t => t.Id == id, token);

    public async Task<bool> TryChangeStatusAsync(int id, string current, string next, CancellationToken token) =>
        await db.OrderTickets.Where(t => t.Id == id && t.Orderstatus == current)
            .ExecuteUpdateAsync(update => update.SetProperty(t => t.Orderstatus, next), token) == 1;

    public async Task InsertOrderAsync(OrderTicket order, CancellationToken token)
    {
        // The public ticket number depends on the generated ID. Both writes must commit together.
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        db.OrderTickets.Add(order);
        await db.SaveChangesAsync(token);
        order.Ordernum = "#" + (2480 + order.Id);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }

    public async Task InsertReservationAsync(Reservation reservation, CancellationToken token)
    {
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync(token);
    }

    public Task<List<Reservation>> ReservationsAsync(DateTime day, CancellationToken token) =>
        db.Reservations.AsNoTracking().Where(r => r.Date >= day && r.Date < day.AddDays(1)).ToListAsync(token);

    public Task<List<OrderTicket>> TicketsAsync(DateTimeOffset start, DateTimeOffset end, CancellationToken token) =>
        db.OrderTickets.AsNoTracking().Include(t => t.Dishes)
            .Where(t => t.CreatedAt >= start && t.CreatedAt < end).ToListAsync(token);

    public Task<decimal> SalesAsync(DateTimeOffset start, DateTimeOffset end, CancellationToken token) =>
        db.OrderTickets.Where(t => t.CreatedAt >= start && t.CreatedAt < end && t.Orderstatus != "Cancelled")
            .SumAsync(t => t.Total ?? 0m, token);
}
