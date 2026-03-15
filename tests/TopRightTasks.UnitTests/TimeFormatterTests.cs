using System;
using TopRightTasks.Models;
using TopRightTasks.Services;
using Xunit;

namespace TopRightTasks.UnitTests;

public class TimeFormatterTests
{
    [Theory]
    [InlineData(0,  0,  5, "5 minutes")]
    [InlineData(0,  1,  0, "1 hour")]
    [InlineData(0,  2, 30, "2 hours 30 minutes")]
    [InlineData(1,  0,  0, "1 day")]
    [InlineData(3,  2, 45, "3 days 2 hours 45 minutes")]
    [InlineData(0,  0,  1, "1 minute")]
    public void Format_ProducesExpectedString(int days, int hours, int minutes, string expected)
    {
        var span   = new TimeSpan(days, hours, minutes, 0);
        var result = TimeFormatter.Format(span);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Format_ZeroSpan_ReturnsLessThanMinute()
    {
        var result = TimeFormatter.Format(TimeSpan.Zero);
        Assert.Equal("less than a minute", result);
    }

    [Fact]
    public void FormatRemaining_ActiveTask_ContainsRemaining()
    {
        var task = new TaskItem { Start = DateTime.Now.AddMinutes(-5), End = DateTime.Now.AddMinutes(45) };
        var result = TimeFormatter.FormatRemaining(task.End);
        Assert.True(result.Contains("44 minutes") || result.Contains("45 minutes"), $"Unexpected: {result}");
    }

    [Fact]
    public void FormatUntilStart_FutureTask_ContainsIn()
    {
        var task = new TaskItem { Start = DateTime.Now.AddHours(3), End = DateTime.Now.AddHours(4) };
        var result = TimeFormatter.FormatUntilStart(task.Start);
        Assert.True(result.Contains("2 hours") || result.Contains("3 hours"), $"Unexpected: {result}");
    }

    [Fact]
    public void FormatRemaining_PastEnd_ReturnsEndingNow()
    {
        var end    = DateTime.Now.AddSeconds(-1);
        var result = TimeFormatter.FormatRemaining(end);
        Assert.Equal("ending now", result);
    }

    [Fact]
    public void Format_SecondsIgnored_RoundsDownToMinutes()
    {
        // 59 seconds → rounds down to 0 minutes → "less than a minute"
        var span   = TimeSpan.FromSeconds(59);
        var result = TimeFormatter.Format(span);
        Assert.Equal("less than a minute", result);
    }
}
