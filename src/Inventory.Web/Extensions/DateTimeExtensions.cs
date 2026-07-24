namespace Inventory.Web.Extensions;

public static class DateTimeExtensions
{
    private static readonly TimeZoneInfo MexicoCityTimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Mexico_City");

    public static DateTime ToMexicoCityTime(this DateTime utcDateTime)
    {
        var utcValue = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);

        return TimeZoneInfo.ConvertTimeFromUtc(utcValue, MexicoCityTimeZone);
    }
}
