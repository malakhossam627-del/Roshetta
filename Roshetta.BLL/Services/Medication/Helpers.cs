using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;

namespace Roshetta.BLL.Services.Medication
{
    public sealed record ServiceResult(bool Succeeded, string? Error = null)
    {
        public static ServiceResult Ok() => new(true);
        public static ServiceResult Fail(string error) => new(false, error);
    }

    internal static class MedicationTime
    {
        public static TimeZoneInfo Zone(string? id)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { }
            }
            return TimeZoneInfo.Local;
        }

        public static async Task<TimeZoneInfo> ZoneForUserAsync(RoshettaDbContext db, int userId)
        {
            var tz = await db.AppUsers.Where(u => u.UserId == userId).Select(u => u.TimeZone).FirstOrDefaultAsync();
            return Zone(tz);
        }

        public static DateTime ToUtc(DateTime local, TimeZoneInfo zone) =>
            TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), zone);

        public static DateTime ToLocal(DateTime utc, TimeZoneInfo zone) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);

        public static string FormatDose(decimal? amount, string? unit)
        {
            if (amount == null) return unit ?? "";
            return $"{amount.Value:0.##} {unit}".Trim();
        }
    }

    internal static class DaysMap
    {
        // DayOfWeek values follow System.DayOfWeek: 0 = Sunday ... 6 = Saturday
        public static List<int> ToWeekdays(string? label) => label switch
        {
            "Weekdays" => new List<int> { 1, 2, 3, 4, 5 },
            "Weekends" => new List<int> { 6, 0 },
            "Mon, Wed, Fri" => new List<int> { 1, 3, 5 },
            _ => new List<int>()
        };

        public static string ToLabel(IEnumerable<int> days)
        {
            var set = days.OrderBy(d => d).ToList();
            if (set.Count == 0 || set.Count == 7) return "Every day";
            return string.Join(",", set) switch
            {
                "1,2,3,4,5" => "Weekdays",
                "0,6" => "Weekends",
                "1,3,5" => "Mon, Wed, Fri",
                _ => string.Join(", ", set.Select(d => ((DayOfWeek)d).ToString().Substring(0, 3)))
            };
        }
    }
}
