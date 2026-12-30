namespace SaifRestaurantApi.Services;

public enum Failure { Invalid, Missing, Conflict }

public sealed record Outcome<T>(T? Value, string? Message = null, Failure? Error = null) where T : class
{
    public static Outcome<T> Invalid(string message) => new(null, message, Failure.Invalid);
}
