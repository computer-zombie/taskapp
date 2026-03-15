using System;

namespace TopRightTasks.Models;

/// <summary>
/// A concrete (expanded) time window for a task, used by the scheduler.
/// </summary>
public sealed class TaskOccurrence : IComparable<TaskOccurrence>
{
    public TaskItem Task { get; }
    public DateTime Start { get; }
    public DateTime End { get; }

    public TaskOccurrence(TaskItem task, DateTime start, DateTime end)
    {
        Task = task;
        Start = start;
        End = end;
    }

    public bool IsActiveAt(DateTime dt) => dt >= Start && dt < End;
    public bool OverlapsWith(DateTime s, DateTime e) => Start < e && End > s;

    public int CompareTo(TaskOccurrence? other) =>
        other is null ? 1 : Start.CompareTo(other.Start);
}
