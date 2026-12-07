namespace TaskManagementSystem.BLL.Common;

// Turns minute counts into the short labels the time tracking screens show
public static class DurationFormat
{
    public static string FromMinutes(int minutes)
    {
        if (minutes <= 0)
            return "0h";

        var hours = minutes / 60;
        var rest = minutes % 60;

        if (hours == 0)
            return $"{rest}m";

        return rest == 0 ? $"{hours}h" : $"{hours}h {rest}m";
    }

    // "+2h 15m" when the work came in under the estimate, "-1h 05m" when it went over
    public static string SignedFromMinutes(int minutes)
    {
        if (minutes == 0)
            return "On estimate";

        var sign = minutes > 0 ? "+" : "-";
        return sign + FromMinutes(Math.Abs(minutes));
    }

    public static double ToHours(int minutes) => Math.Round(minutes / 60d, 2);

    public static int FromHours(double hours) => (int)Math.Round(hours * 60);
}
