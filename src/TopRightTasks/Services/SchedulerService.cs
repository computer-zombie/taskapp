using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using TopRightTasks.Models;
using System.Text.Json;


namespace TopRightTasks.Services;

/// <summary>
/// Manages in-memory sorted occurrences. Fires events when active task changes.
/// Uses a single DispatcherTimer that reschedules itself to fire exactly at
/// the next event boundary (start/end of any occurrence), with a 1-second
/// fallback for UI clock updates.
/// </summary>
public sealed class SchedulerService : IDisposable
{
    // Horizon for recurring expansion: 1 year ahead
    private static readonly TimeSpan Horizon = TimeSpan.FromDays(365);

    private List<TaskOccurrence> _occurrences = new();
    private readonly object _lock = new();

    private readonly DispatcherTimer _timer;
    private TaskOccurrence? _currentActive;

    public event Action<TaskOccurrence?>? ActiveTaskChanged;
    public event Action? Tick; // fires every second for UI clock

    public SchedulerService(DispatcherQueue dispatcherQueue)
    {
        _timer = new DispatcherTimer();
        _timer.Tick += OnTimerTick;
    }

    public void LoadTasks(IEnumerable<TaskItem> tasks)
    {
        lock (_lock) RebuildOccurrences(tasks);
        ScheduleNextFire();
    }

    public void UpdateTask(TaskItem updated, IEnumerable<TaskItem> allTasks)
    {
        lock (_lock) RebuildOccurrences(allTasks);
        ScheduleNextFire();
    }

    public void RemoveTask(int id, IEnumerable<TaskItem> allTasks)
    {
        lock (_lock) RebuildOccurrences(allTasks);
        ScheduleNextFire();
    }

    public TaskOccurrence? GetActiveNow() => GetActiveAt(DateTime.Now);

    public TaskOccurrence? GetActiveAt(DateTime dt)
    {
        lock (_lock)
            return _occurrences.FirstOrDefault(o => o.IsActiveAt(dt));
    }

    public IReadOnlyList<TaskOccurrence> GetUpcoming(int count = 20)
    {
        var now = DateTime.Now;
        lock (_lock)
            return _occurrences
                .Where(o => o.End > now)
                .OrderBy(o => o.Start)
                .GroupBy(o => o.Task.Id)        // one per task
                .Select(g => g.First())         // next occurrence only
                .OrderBy(o => o.IsActiveAt(now) ? 0 : 1)  // active first
                .ThenBy(o => o.Start)           // then soonest
                .Take(count)
                .ToList();
    }

    /// <summary>
    /// Detect overlaps for a candidate interval [start, end) among existing tasks,
    /// optionally excluding a task by id (for edits).
    /// </summary>
    public List<TaskOccurrence> FindOverlaps(DateTime start, DateTime end, int excludeId = -1)
    {
        lock (_lock)
            return _occurrences
                .Where(o => o.Task.Id != excludeId && o.OverlapsWith(start, end))
                .ToList();
    }

    private void RebuildOccurrences(IEnumerable<TaskItem> tasks)
    {
        var now = DateTime.Now;
        var windowStart = now.AddHours(-1); // include slightly past to catch in-progress
        var windowEnd   = now + Horizon;

        var all = new List<TaskOccurrence>();
        foreach (var t in tasks)
            all.AddRange(RecurrenceExpander.Expand(t, windowStart, windowEnd));

        all.Sort();
        _occurrences = all;
    }

    private void ScheduleNextFire()
    {
        var now = DateTime.Now;
        var upcoming = GetUpcoming(50);

        // Find next boundary (start or end of any occurrence)
        var boundaries = upcoming
            .SelectMany(o => new[] { o.Start, o.End })
            .Where(t => t > now)
            .OrderBy(t => t)
            .ToList();

        TimeSpan interval;
        if (boundaries.Count > 0)
        {
            var next = boundaries[0];
            var gap = next - now;
            // Fire at boundary but cap at 1s so clock always updates
            interval = gap < TimeSpan.FromSeconds(1) ? TimeSpan.FromMilliseconds(200) : TimeSpan.FromSeconds(1);
        }
        else
        {
            interval = TimeSpan.FromSeconds(1);
        }

        _timer.Stop();
        _timer.Interval = interval;
        _timer.Start();
    }

    private void OnTimerTick(object? sender, object e)
    {
        Tick?.Invoke();

        var active = GetActiveNow();
        if (active?.Task.Id != _currentActive?.Task.Id ||
            active?.Start != _currentActive?.Start)
        {
            _currentActive = active;
            ActiveTaskChanged?.Invoke(active);
        }

        ScheduleNextFire();
    }

    public void Start() => _timer.Start();
    public void Stop()  => _timer.Stop();
    public void Dispose() => _timer.Stop();
}
