// Adapted from Z.ExtensionMethods (https://github.com/zzzprojects/Z.ExtensionMethods), MIT License.
// See NOTICE.md for full attribution.

namespace Jube.Dictionary.Extensions
{
    using DateTime = DateTime;

    public static partial class Extensions
    {
        [Description("Returns the start of the week.")]
        public static DateTime StartOfWeek(this DateTime dt,
            [Description("The start day of week (optional).")]
            DayOfWeek startDayOfWeek = DayOfWeek.Sunday)
        {
            var start = new DateTime(dt.Year, dt.Month, dt.Day);

            if (start.DayOfWeek != startDayOfWeek)
            {
                var d = startDayOfWeek - start.DayOfWeek;

                if (startDayOfWeek <= start.DayOfWeek)
                {
                    return start.AddDays(d);
                }

                return start.AddDays(-7 + d);
            }

            return start;
        }
    }
}