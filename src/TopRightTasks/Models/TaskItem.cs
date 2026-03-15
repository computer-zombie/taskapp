using System;
using System.Collections.Generic;

namespace TopRightTasks.Models;

public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public bool Enabled { get; set; } = true;
    public bool IsRecurring { get; set; }
    public string? RecurrenceType { get; set; }   // 'daily' | 'weekly' | 'custom'
    public List<string> RecurrenceDays { get; set; } = new(); // ["Mon","Wed"]
    public DateTime? RecurrenceEnd { get; set; }
    public string Color { get; set; } = "#FF0078D7";
    public int OrderIndex { get; set; }

    public TimeSpan Duration => End - Start;

    public bool IsActiveAt(DateTime dt) => dt >= Start && dt < End;

    public bool OverlapsWith(DateTime otherStart, DateTime otherEnd) =>
        Start < otherEnd && End > otherStart;
}
