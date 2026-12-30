using saifRestaurantApi.Dto;
using SaifRestaurantApi.Data;
using SaifRestaurantApi.Models;

namespace SaifRestaurantApi.Services;

public sealed class ReservationService(RestaurantRepository repository, TimeProvider clock)
{
    public async Task<Outcome<Reservation>> CreateAsync(CreateReservationDto request, CancellationToken token)
    {
        var error = Validate(request);
        if (error is not null)
        {
            return Outcome<Reservation>.Invalid(error);
        }

        var reservation = new Reservation
        {
            Name = request.Name.Trim(),
            Phone = request.Phone.Trim(),
            Date = DateTime.SpecifyKind(request.Date.Date, DateTimeKind.Unspecified),
            Time = request.Time,
            Guests = request.Guests,
            Table = request.Seating.Trim()
        };
        await repository.InsertReservationAsync(reservation, token);
        return new(reservation);
    }

    private string? Validate(CreateReservationDto request) => request switch
    {
        _ when string.IsNullOrWhiteSpace(request.Name) => "Please enter your name",
        _ when string.IsNullOrWhiteSpace(request.Phone) => "Please enter a phone number",
        { Guests: < 1 or > 8 } => "Guests must be between 1 and 8",
        _ when request.Date.Date < RestaurantCalendar.Today(clock) => "The date cannot be in the past",
        _ when RestaurantCalendar.Parse(request.Time) is null => "Please choose a valid time",
        _ when string.IsNullOrWhiteSpace(request.Seating) => "Please choose a seating area",
        _ => null
    };
}
