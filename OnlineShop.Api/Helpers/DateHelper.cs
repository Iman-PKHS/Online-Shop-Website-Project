using System.Globalization;

namespace OnlineShop.Api.Helpers
{
    public static class DateHelper
    {
        public static string ToJalali(DateTime utc)
        {
            var tehran = TimeZoneInfo.ConvertTimeFromUtc(
                utc,
                TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time")
            );

            var pc = new PersianCalendar();

            return $"{pc.GetYear(tehran):0000}/{pc.GetMonth(tehran):00}/{pc.GetDayOfMonth(tehran):00} {tehran:HH:mm}";
        }
    }
}