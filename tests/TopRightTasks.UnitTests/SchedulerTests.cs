using System;
using System.Collections.Generic;
using System.Linq;
using TopRightTasks.Models;
using TopRightTasks.Services;
using Xunit;

namespace TopRightTasks.UnitTests;

public class SchedulerTests
{
    private static List<TaskOccurrence> ExpandAll(IEnumerable<TaskItem> tasks)
    {
        var now = DateTime.Now;
        var list = new List<TaskOccurrence>();
        foreach (var t in tasks)
            list.AddRange(RecurrenceExpander.Expand(t, now.AddHours(-1), now.AddDays(365)));
        list.Sort();
        return list;
    }

    [Fact]
    public void Occurrences_SortedByStart()
    {
        var t1 = new TaskItem { Id=1, Title="Late",  Start=DateTime.Now.AddHours(2), End=DateTime.Now.AddHours(3), Enabled=true };
        var t2 = new TaskItem { Id=2, Title="Early", Start=DateTime.Now.AddHours(1), End=DateTime.Now.AddHours(2), Enabled=true };
        var sorted = ExpandAll(new[] { t1, t2 });
        Assert.True(sorted[0].Start <= sorted[1].Start);
    }

    [Fact]
    public void ActiveOccurrence_FoundCorrectly()
    {
        var now = DateTime.Now;
        var active = new TaskItem
        {
            Id=1, Title="Active", Enabled=true,
            Start = now.AddMinutes(-10),
            End   = now.AddMinutes(50),
        };
        var occs = ExpandAll(new[] { active });
        var found = occs.FirstOrDefault(o => o.IsActiveAt(now));
        Assert.NotNull(found);
        Assert.Equal("Active", found!.Task.Title);
    }

    [Fact]
    public void NoActiveTask_WhenAllFuture()
    {
        var now = DateTime.Now;
        var future = new TaskItem
        {
            Id=1, Title="Future", Enabled=true,
            Start = now.AddHours(1),
            End   = now.AddHours(2),
        };
        var occs = ExpandAll(new[] { future });
        var found = occs.FirstOrDefault(o => o.IsActiveAt(now));
        Assert.Null(found);
    }

    [Fact]
    public void ExtendEndTime_UpdatesOccurrenceEnd()
    {
        var start      = DateTime.Now.AddMinutes(-5);
        var original   = DateTime.Now.AddMinutes(25);
        var extended   = original + TimeSpan.FromMinutes(30);

        // Simulate extend by rebuilding task
        var task = new TaskItem { Id=1, Title="T", Enabled=true, Start=start, End=extended };
        var occs = ExpandAll(new[] { task });

        var occ = occs.FirstOrDefault();
        Assert.NotNull(occ);
        Assert.Equal(extended, occ!.End);
    }

    [Fact]
    public void DeleteTask_RemovedFromOccurrences()
    {
        var t1 = new TaskItem { Id=1, Title="A", Enabled=true, Start=DateTime.Now.AddHours(1), End=DateTime.Now.AddHours(2) };
        var t2 = new TaskItem { Id=2, Title="B", Enabled=true, Start=DateTime.Now.AddHours(3), End=DateTime.Now.AddHours(4) };

        var all  = new List<TaskItem> { t1, t2 };
        var occs = ExpandAll(all);
        Assert.Equal(2, occs.Count);

        // Remove task 1
        all.RemoveAll(t => t.Id == 1);
        var after = ExpandAll(all);
        Assert.Single(after);
        Assert.Equal("B", after[0].Task.Title);
    }
}
