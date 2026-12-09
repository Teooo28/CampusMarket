namespace CampusMarket.Helpers
{
    public static class DateTimeExtensions
    {
        // The app works in Romania, whatever the time zone of the server is (a Docker container runs in UTC)
        private static readonly TimeZoneInfo AppTimeZone = FindAppTimeZone();

        // All dates are saved in UTC (DateTime.UtcNow). Use this method when a date is SHOWN to the user.
        // It converts UTC to Romanian time, including the summer/winter clock change.
        public static DateTime ToAppTime(this DateTime utc)
        {
            // Dates read from SQL Server have Kind = Unspecified: we know they are UTC, so we say it explicitly
            var asUtc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            return TimeZoneInfo.ConvertTimeFromUtc(asUtc, AppTimeZone);
        }

        private static TimeZoneInfo FindAppTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest");
            }
            catch (TimeZoneNotFoundException)
            {
                // The server has no time zone database: fall back to the server time zone
                return TimeZoneInfo.Local;
            }
        }
    }
}
