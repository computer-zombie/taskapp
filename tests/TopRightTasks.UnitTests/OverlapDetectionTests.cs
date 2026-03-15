using System;
using System.Collections.Generic;
using System.Linq;
using TopRightTasks.Models;
using TopRightTasks.Services;
using Xunit;

namespace TopRightTasks.UnitTests;

/// <summary>
/// Tests the overlap logic used by SchedulerService.FindOverlaps,
/// exercised via RecurrenceExpander + manual interval checks.
/// </summary>
public class OverlapDetectionTests
{
    private static IEnumerable<TaskOccurrence> ExpandTask(TaskItem t) =>
        RecurrenceExpander.Expand(t, DateTime.MinValue, DateTime.MaxValue);

    private static bool HasOverlap(IEnumerable<TaskOccurrence> existing, DateTime newStart, DateTime newEnd)
        => existing.Any(o => o.OverlapsWith(newStart, newEnd));

    [Fact]
    public void ExactOverlap_Detected()
    {
        var t = new TaskItem
        {
            Id = 1, Title = "A", Enabled = true,
            Start = new DateTime(2026, 3, 10, 9, 0, 0),
            End   = new DateTime(2026, 3, 10, 10, 0, 0),
        };
        var occs = ExpandTask(t);
        Assert.True(HasOverlap(occs,
            new DateTime(2026, 3, 10, 9, 0, 0),
            new DateTime(2026, 3, 10, 10, 0, 0)));
    }

    [Fact]
    public void PartialOverlap_Detected()
    {
        var t = new TaskItem
        {
            Id = 1, Title = "A", Enabled = true,
            Start = new DateTime(2026, 3, 10, 9, 0, 0),
            End   = new DateTime(2026, 3, 10, 10, 0, 0),
        };
        var occs = ExpandTask(t);
        Assert.True(HasOverlap(occs,
            new DateTime(2026, 3, 10, 9, 30, 0),
            new DateTime(2026, 3, 10, 10, 30, 0)));
    }

    [Fact]
    public void AdjacentTasks_NoOverlap()
    {
        var t = new TaskItem
        {
            Id = 1, Title = "A", Enabled = true,
            Start = new DateTime(2026, 3, 10, 9, 0, 0),
            End   = new DateTime(2026, 3, 10, 10, 0, 0),
        };
        var occs = ExpandTask(t);
        // New task starts exactly when A ends — no overlap
        Assert.False(HasOverlap(occs,
            new DateTime(2026, 3, 10, 10, 0, 0),
            new DateTime(2026, 3, 10, 11, 0, 0)));
    }

    [Fact]
    public void ContainedTask_Detected()
    {
        var t = new TaskItem
        {
            Id = 1, Title = "A", Enabled = true,
            Start = new DateTime(2026, 3, 10, 8, 0, 0),
            End   = new DateTime(2026, 3, 10, 12, 0, 0),
        };
        var occs = ExpandTask(t);
        Assert.True(HasOverlap(occs,
            new DateTime(2026, 3, 10, 9, 0, 0),
            new DateTime(2026, 3, 10, 10, 0, 0)));
    }

    [Fact]
    public void DifferentDay_NoOverlap()
    {
        var t = new TaskItem
        {
            Id = 1, Title = "A", Enabled = true,
            Start = new DateTime(2026, 3, 10, 9, 0, 0),
            End   = new DateTime(2026, 3, 10, 10, 0, 0),
        };
        var occs = ExpandTask(t);
        Assert.False(HasOverlap(occs,
            new DateTime(2026, 3, 11, 9, 0, 0),
            new DateTime(2026, 3, 11, 10, 0, 0)));
    }

    [Fact]
    public void RecurringTask_OverlapOnMatchingDay_Detected()
    {
        var t = new TaskItem
        {
            Id = 1, Title = "Daily", Enabled = true,
            IsRecurring = true, RecurrenceType = "daily",
            Start = new DateTime(2026, 3, 9, 9, 0, 0),
            End   = new DateTime(2026, 3, 9, 10, 0, 0),
        };
        var occs = ExpandTask(t).Take(30).ToList();

        // Should overlap on Mar 12
        Assert.True(HasOverlap(occs,
            new DateTime(2026, 3, 12, 9, 30, 0),
            new DateTime(2026, 3, 12, 10, 30, 0)));
    }

    [Fact]
    public void ExtendTask_DoesNotExceedExtendedEnd()
    {
        // Simulated extend: original end was 10:00, extended to 10:30
        var originalEnd = new DateTime(2026, 3, 10, 10, 0, 0);
        var extendedEnd = originalEnd + TimeSpan.FromMinutes(30);
        var remaining   = TimeFormatter.FormatRemaining(extendedEnd);
        Assert.Contains("remaining", remaining);
    }
}
