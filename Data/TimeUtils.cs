using System;

namespace FileConverter.Data
{
    public static class TimeUtils
    {
        // Returns current time in Abu Dhabi (UTC+4) as DateTime with Kind = Unspecified
        public static DateTime NowAbuDhabi()
        {
            try
            {
                TimeZoneInfo tz = null;
                // Try IANA id first (Linux/macOS)
                try { tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Dubai"); } catch { }
                if (tz == null)
                {
                    try { tz = TimeZoneInfo.FindSystemTimeZoneById("Arabian Standard Time"); } catch { }
                }
                if (tz != null)
                {
                    var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
                    return DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
                }
            }
            catch
            {
                // ignore and fallback
            }
            // fallback: UTC + 4 hours
            var fallback = DateTime.UtcNow.AddHours(4);
            return DateTime.SpecifyKind(fallback, DateTimeKind.Unspecified);
        }
    }
}
