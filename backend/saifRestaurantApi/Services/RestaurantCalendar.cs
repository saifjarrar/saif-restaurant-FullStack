using System.Globalization;

namespace SaifRestaurantApi.Services;

public static class RestaurantCalendar
{
    private static readonly TimeZoneInfo Amman = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");

    public static DateTime Today(TimeProvider clock) => TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Amman).Date;

    public static DateTimeOffset MidnightUtc(DateTime day) => TimeZoneInfo.ConvertTimeToUtc(day, Amman);

    public static TimeOnly? Parse(string time) =>
        TimeOnly.TryParseExact(time, "h:mm tt", CultureInfo.InvariantCulture, DateTimeStyles.None, out var value)
            ? value : null;
}
