using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using saifRestaurantApi.Dto;
using SaifRestaurantApi.Data;
using SaifRestaurantApi.DTOs;
using SaifRestaurantApi.Services;
using Xunit;

namespace Restaurant.Tests;

public sealed class RestaurantTests : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly AppDBContext db;
    private readonly RestaurantRepository repository;
    private readonly TimeProvider clock = new TestClock();

    public RestaurantTests()
    {
        connection.Open();
        db = new AppDBContext(new DbContextOptionsBuilder<AppDBContext>().UseSqlite(connection).Options);
        db.Database.EnsureCreated();
        repository = new RestaurantRepository(db);
    }

    private static CreateOrderDto Order(string name, int quantity) =>
        new() { Table = " T1 ", Dishes = [new() { Name = name, Quantity = quantity }] };

    [Fact]
    public async Task PersistedOrderUsesMenuPriceAndRejectsStaleUpdates()
    {
        var service = new OrderService(repository, clock);
        var order = (await service.CreateAsync(Order(" hummus ", 2), default)).Value!;
        db.ChangeTracker.Clear();
        var stored = await repository.FindOrderAsync(order.Id, default);
        Assert.NotNull(stored);
        Assert.Equal(3.98m, stored.Total);
        Assert.Equal("T1", stored.Table);
        Assert.Equal("#2481", stored.Ordernum);
        Assert.Equal(clock.GetUtcNow().AddMinutes(20), stored.ReadyAt);
        Assert.Single(stored.Dishes);
        Assert.Equal("In The Kitchen", (await service.ChangeStatusAsync(order.Id, false, default)).Value!.Orderstatus);
        Assert.False(await repository.TryChangeStatusAsync(order.Id, "Received", "Served", default));
        Assert.Equal("Cancelled", (await service.ChangeStatusAsync(order.Id, true, default)).Value!.Orderstatus);
        Assert.Equal(Failure.Conflict, (await service.ChangeStatusAsync(order.Id, false, default)).Error);
        Assert.Equal(Failure.Missing, (await service.ChangeStatusAsync(500, false, default)).Error);
    }

    [Theory]
    [InlineData("Unknown", 1)]
    [InlineData("Mansaf", 0)]
    [InlineData("", 1)]
    public async Task InvalidDishLeavesNoTicket(string name, int quantity)
    {
        var result = await new OrderService(repository, clock).CreateAsync(Order(name, quantity), default);
        Assert.Equal(Failure.Invalid, result.Error);
        Assert.Empty(db.OrderTickets);
    }

    [Theory]
    [InlineData(0, "8:00 PM", 1, false)]
    [InlineData(8, "8:00 PM", 1, true)]
    [InlineData(9, "8:00 PM", 1, false)]
    [InlineData(2, "bad", 1, false)]
    [InlineData(2, "8:00 PM", 0, false)]
    public async Task ReservationsUseAmmanMidnightAndValidatePartySize(int guests, string time, int offset, bool valid)
    {
        var request = new CreateReservationDto
        {
            Name = "Guest", Phone = "000", Seating = "Patio", Guests = guests, Time = time,
            Date = new DateTime(2026, 1, 1).AddDays(offset)
        };
        var result = await new ReservationService(repository, clock).CreateAsync(request, default);
        Assert.Equal(valid, result.Error is null);
        Assert.Equal(valid ? 1 : 0, await db.Reservations.CountAsync());
    }

    [Theory]
    [InlineData(0, 0, "0%")]
    [InlineData(10, 0, "New")]
    [InlineData(12, 10, "+20%")]
    [InlineData(8, 10, "-20%")]
    public void ComparesSalesWithLastWeek(int today, int previous, string expected) =>
        Assert.Equal(expected, DashboardService.SalesCard(today, previous).Change);

    private sealed class TestClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 1, 1, 22, 0, 0, TimeSpan.Zero);
    }

    public void Dispose()
    {
        db.Dispose();
        connection.Dispose();
    }
}
