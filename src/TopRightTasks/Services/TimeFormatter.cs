using System;

namespace TopRightTasks.Services;

/// <summary>
/// Human-readable relative time strings.
/// No seconds shown. Rounds down to minutes.
/// </summary>
public static class TimeFormatter
{
    public static string FormatRemaining(DateTime end)
    {
        var span = end - DateTime.Now;
        return span.TotalMinutes <= 0
            ? "ending now"
            : Format(span) + " remaining";
    }

    public static string FormatUntilStart(DateTime start)
    {
        var span = start - DateTime.Now;
        return span.TotalMinutes <= 0
            ? "starting now"
            : "in " + Format(span);
    }

    public static string Format(TimeSpan span)
    {
        int totalMinutes = (int)Math.Floor(span.TotalMinutes);
        int days    = totalMinutes / (60 * 24);
        int hours   = (totalMinutes % (60 * 24)) / 60;
        int minutes = totalMinutes % 60;

        var parts = new System.Collections.Generic.List<string>();

        if (days > 0)    parts.Add($"{days} {Plural(days, "day")}");
        if (hours > 0)   parts.Add($"{hours} {Plural(hours, "hour")}");
        if (minutes > 0) parts.Add($"{minutes} {Plural(minutes, "minute")}");

        return parts.Count > 0 ? string.Join(" ", parts) : "less than a minute";
    }

    private static string Plural(int n, string word) => n == 1 ? word : word + "s";
}
