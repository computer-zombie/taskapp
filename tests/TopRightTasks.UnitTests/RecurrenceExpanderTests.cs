using System;
using System.Linq;
using TopRightTasks.Models;
using TopRightTasks.Services;
using Xunit;

namespace TopRightTasks.UnitTests;

public class RecurrenceExpanderTests
{
    private static TaskItem MakeDailyTask(DateTime start, DateTime end, DateTime? recEnd = null) =>
        new TaskItem
        {
            Id            = 1,
            Title         = "Daily",
            Start         = start,
            End           = end,
            Enabled       = true,
            IsRecurring   = true,
            RecurrenceType = "daily",
            RecurrenceEnd  = recEnd,
        };

    private static TaskItem MakeWeeklyTask(DateTime start, DateTime end, string[] days) =>
        new TaskItem
        {
            Id             = 2,
            Title          = "Weekly",
            Start          = start,
            End            = end,
            Enabled        = true,
            IsRecurring    = true,
            RecurrenceType = "weekly",
            RecurrenceDays = new System.Collections.Generic.List<string>(days),
        };

    private static TaskItem MakeOneTimeTask(DateTime start, DateTime end) =>
        new TaskItem { Id = 3, Title = "One", Start = start, End = end, Enabled = true };

    [Fact]
    public void OneTime_WithinWindow_ReturnsSingleOccurrence()
    {
        var start  = new DateTime(2026, 3, 10, 9, 0, 0);
        var end    = new DateTime(2026, 3, 10, 10, 0, 0);
        var task   = MakeOneTimeTask(start, end);
        var result = RecurrenceExpander.Expand(task, start.AddHours(-1), end.AddHours(1)).ToList();
        Assert.Single(result);
        Assert.Equal(start, result[0].Start);
        Assert.Equal(end,   result[0].End);
    }

    [Fact]
    public void OneTime_OutsideWindow_ReturnsEmpty()
    {
        var start  = new DateTime(2026, 3, 10, 9, 0, 0);
        var task   = MakeOneTimeTask(start, start.AddHours(1));
        // Window is tomorrow
        var result = RecurrenceExpander.Expand(task,
            start.AddDays(1), start.AddDays(2)).ToList();
        Assert.Empty(result);
    }

    [Fact]
    public void Daily_ExpandsMultipleDays()
    {
        var start = new DateTime(2026, 3, 9, 8, 0, 0);
        var end   = new DateTime(2026, 3, 9, 9, 0, 0);
        var task  = MakeDailyTask(start, end);
        var result = RecurrenceExpander.Expand(task, start, start.AddDays(5)).ToList();
        Assert.Equal(5, result.Count);
        Assert.All(result, o => Assert.Equal(TimeSpan.FromHours(1), o.End - o.Start));
    }

    [Fact]
    public void Daily_RecurrenceEnd_LimitsOccurrences()
    {
        var start  = new DateTime(2026, 3, 9, 8, 0, 0);
        var end    = new DateTime(2026, 3, 9, 9, 0, 0);
        var recEnd = new DateTime(2026, 3, 11);
        var task   = MakeDailyTask(start, end, recEnd);
        var result = RecurrenceExpander.Expand(task, start, start.AddDays(10)).ToList();
        Assert.Equal(3, result.Count); // 9, 10, 11
    }

    [Fact]
    public void Weekly_OnlyMatchesCorrectDays()
    {
        // Start on Monday March 9 2026
        var start = new DateTime(2026, 3, 9, 8, 0, 0);
        var end   = new DateTime(2026, 3, 9, 9, 0, 0);
        // Only Monday and Wednesday
        var task  = MakeWeeklyTask(start, end, new[] { "Mon", "Wed" });
        var result = RecurrenceExpander.Expand(task, start, start.AddDays(7)).ToList();

        // Should match Mon Mar 9, Wed Mar 11
        Assert.Equal(2, result.Count);
        Assert.Equal(DayOfWeek.Monday,    result[0].Start.DayOfWeek);
        Assert.Equal(DayOfWeek.Wednesday, result[1].Start.DayOfWeek);
    }

    [Fact]
    public void DisabledTask_ReturnsEmpty()
    {
        var start = new DateTime(2026, 3, 9, 8, 0, 0);
        var task  = MakeOneTimeTask(start, start.AddHours(1));
        task.Enabled = false;
        var result = RecurrenceExpander.Expand(task, start.AddHours(-1), start.AddHours(2)).ToList();
        Assert.Empty(result);
    }
}
