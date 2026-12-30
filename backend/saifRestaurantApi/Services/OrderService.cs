using SaifRestaurantApi.Data;
using SaifRestaurantApi.DTOs;
using SaifRestaurantApi.Models;

namespace SaifRestaurantApi.Services;

public sealed class OrderService(RestaurantRepository repository, TimeProvider clock)
{
    private static readonly IReadOnlyDictionary<string, decimal> MenuPrices =
        new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            ["Hummus"] = 1.99m,
            ["Falafel"] = 0.99m,
            ["Fattoush Salad"] = 2.99m,
            ["Mutabbal"] = 2.49m,
            ["Kibbeh"] = 3.99m,
            ["Chicken Shawarma"] = 5.99m,
            ["Beef Kofta"] = 6.99m,
            ["Mansaf"] = 9.99m,
            ["Lamb Tagine"] = 7.99m,
            ["Beef Burger"] = 7.49m,
            ["Grilled Chicken"] = 8.99m,
            ["Grilled Salmon"] = 12.99m,
            ["Grilled sea bass"] = 13.99m,
            ["Shish Tawook"] = 9.99m,
            ["Grilled Lamb Chops"] = 14.99m,
            ["Knafeh"] = 4.99m,
            ["Baklava"] = 3.99m,
            ["Chocolate Mousse"] = 5.99m,
            ["Rice Pudding"] = 2.99m,
            ["Mint Lemonade"] = 1.99m,
            ["Pomegranate Juice"] = 2.49m,
            ["Turkish Coffee"] = 2.99m,
            ["Arabic Tea"] = 1.49m,
            ["Rose Water Lemonade"] = 2.99m,
        };

    public async Task<Outcome<OrderTicket>> CreateAsync(CreateOrderDto request, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(request.Table))
        {
            return Outcome<OrderTicket>.Invalid("Please choose a table.");
        }
        if (request.Dishes is not { Count: > 0 })
        {
            return Outcome<OrderTicket>.Invalid("Please add at least one dish.");
        }

        var dishes = new List<OrderDish>();
        foreach (var item in request.Dishes)
        {
            if (item is null || string.IsNullOrWhiteSpace(item.Name) || item.Quantity <= 0)
            {
                return Outcome<OrderTicket>.Invalid("Choose a dish and enter a quantity of at least 1.");
            }
            var name = item.Name.Trim();
            if (!MenuPrices.TryGetValue(name, out var price))
            {
                return Outcome<OrderTicket>.Invalid($"Unknown dish: {name}");
            }
            dishes.Add(new OrderDish { Name = name, Quantity = item.Quantity, UnitPrice = price });
        }

        var now = clock.GetUtcNow();
        var order = new OrderTicket
        {
            Table = request.Table.Trim(),
            Orderstatus = "Received",
            Readytime = "20 mins",
            CreatedAt = now,
            ReadyAt = now.AddMinutes(20),
            Total = dishes.Sum(dish => dish.UnitPrice * dish.Quantity),
            Dishes = dishes
        };
        await repository.InsertOrderAsync(order, token);
        return new(order);
    }

    public async Task<Outcome<OrderTicket>> ChangeStatusAsync(int id, bool cancel, CancellationToken token)
    {
        var order = await repository.FindOrderAsync(id, token);
        if (order is null)
        {
            return new(null, "Order not found.", Failure.Missing);
        }
        if (cancel && order.Orderstatus == "Cancelled")
        {
            return new(order);
        }

        var next = (order.Orderstatus, cancel) switch
        {
            ("Received" or "In The Kitchen", true) => "Cancelled",
            ("Received", false) => "In The Kitchen",
            ("In The Kitchen", false) => "Served",
            ("Served", false) => "Received",
            _ => null
        };
        if (next is null)
        {
            return new(null, cancel ? "Only active orders can be cancelled." :
                "This order cannot change status.", Failure.Conflict);
        }
        if (!await repository.TryChangeStatusAsync(id, order.Orderstatus, next, token))
        {
            return new(null, "Order status changed. Refresh the dashboard.", Failure.Conflict);
        }
        order.Orderstatus = next;
        return new(order);
    }
}
