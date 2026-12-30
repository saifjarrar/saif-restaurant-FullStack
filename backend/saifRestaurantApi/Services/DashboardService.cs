using SaifRestaurantApi.DTOs;
using System.Globalization;
using SaifRestaurantApi.Data;
using SaifRestaurantApi.Models;

namespace SaifRestaurantApi.Services;

public sealed class DashboardService(RestaurantRepository repository, TimeProvider clock)
{
    public async Task<Dashboard> GetAsync(CancellationToken token)
    {
        var day = RestaurantCalendar.Today(clock);
        var tickets = await repository.TicketsAsync(RestaurantCalendar.MidnightUtc(day),
            RestaurantCalendar.MidnightUtc(day.AddDays(1)), token);
        var lastWeek = await repository.SalesAsync(RestaurantCalendar.MidnightUtc(day.AddDays(-7)),
            RestaurantCalendar.MidnightUtc(day.AddDays(-6)), token);
        var reservations = await repository.ReservationsAsync(day, token);
        var sales = tickets.Where(t => t.Orderstatus != "Cancelled").Sum(t => t.Total ?? 0m);

        return new Dashboard
        {
            Ordertickets = tickets.Select(TicketResponse.From).ToList(),
            Tonightreservations = reservations.OrderBy(r => RestaurantCalendar.Parse(r.Time) ?? TimeOnly.MaxValue)
                .Select(ReservationResponse.From).ToList(),
            Mostordered = tickets.SelectMany(t => t.Dishes).GroupBy(d => d.Name)
                .Select(g => new MostOrdered { Name = g.Key, Quantity = g.Sum(d => d.Quantity) })
                .OrderByDescending(m => m.Quantity).Take(5).ToList(),
            Restaurantinfo =
            [
                new() { Title = "Orders today", Value = tickets.Count.ToString(), Describe = "Orders on the board", Color = "up" },
                new() { Title = "Reservations", Value = reservations.Count.ToString(), Describe = "Booked for tonight" },
                SalesCard(sales, lastWeek),
                new() { Title = "Guest rating", Value = "4.5", Describe = "Average rating from customers" }
            ]
        };
    }

    public static RestaurantInfo SalesCard(decimal sales, decimal previous)
    {
        var change = previous > 0 ? (sales - previous) / previous * 100m : 0m;
        return new RestaurantInfo
        {
            Title = "Sales",
            Value = "$" + sales.ToString("N2", CultureInfo.InvariantCulture),
            Change = previous > 0 ? change.ToString("+0.#;-0.#;0", CultureInfo.InvariantCulture) + "%"
                : sales > 0 ? "New" : "0%",
            Describe = previous == 0 && sales == 0 ? "No sales on same day last week" : "compared with same day last week",
            Color = sales > previous ? "up" : ""
        };
    }
}
