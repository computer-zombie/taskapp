using System;
using System.Collections.Generic;
using TopRightTasks.Models;

namespace TopRightTasks.Services;

/// <summary>
/// Expands a TaskItem's recurrence rule into concrete TaskOccurrence instances
/// within a given [windowStart, windowEnd) range.
/// </summary>
public static class RecurrenceExpander
{
    private static readonly Dictionary<string, DayOfWeek> DayMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Mon"] = DayOfWeek.Monday,
        ["Tue"] = DayOfWeek.Tuesday,
        ["Wed"] = DayOfWeek.Wednesday,
        ["Thu"] = DayOfWeek.Thursday,
        ["Fri"] = DayOfWeek.Friday,
        ["Sat"] = DayOfWeek.Saturday,
        ["Sun"] = DayOfWeek.Sunday,
    };

    /// <summary>
    /// Returns all occurrences of <paramref name="task"/> that overlap with
    /// [<paramref name="windowStart"/>, <paramref name="windowEnd"/>).
    /// For non-recurring tasks, returns at most one occurrence.
    /// </summary>
    public static IEnumerable<TaskOccurrence> Expand(
        TaskItem task,
        DateTime windowStart,
        DateTime windowEnd)
    {
        if (!task.Enabled) yield break;

        if (!task.IsRecurring)
        {
            if (task.Start < windowEnd && task.End > windowStart)
                yield return new TaskOccurrence(task, task.Start, task.End);
            yield break;
        }

        var duration = task.End - task.Start;
        var recEnd = task.RecurrenceEnd.HasValue
            ? task.RecurrenceEnd.Value.Date.AddDays(1) // inclusive end date
            : windowEnd;

        var effectiveEnd = recEnd < windowEnd ? recEnd : windowEnd;

        // Walk from the original start date forward
        var cursor = task.Start.Date;
        var baseTime = task.Start.TimeOfDay;

        // Safety: cap iterations
        const int maxIterations = 1000;
        int count = 0;

        while (cursor < effectiveEnd && count++ < maxIterations)
        {
            bool matches = task.RecurrenceType switch
            {
                "daily" => true,
                "weekly" or "custom" => MatchesDays(cursor, task.RecurrenceDays),
                _ => false
            };

            if (matches)
            {
                var occStart = cursor + baseTime;
                var occEnd   = occStart + duration;

                if (occStart < windowEnd && occEnd > windowStart)
                    yield return new TaskOccurrence(task, occStart, occEnd);
            }

            cursor = cursor.AddDays(1);
        }
    }

    private static bool MatchesDays(DateTime date, List<string> days)
    {
        if (days.Count == 0) return false;
        foreach (var d in days)
        {
            if (DayMap.TryGetValue(d, out var dow) && date.DayOfWeek == dow)
                return true;
        }
        return false;
    }
}
