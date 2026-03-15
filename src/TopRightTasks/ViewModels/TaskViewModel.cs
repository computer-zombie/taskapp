using System;
using CommunityToolkit.Mvvm.ComponentModel;
using TopRightTasks.Models;
using TopRightTasks.Services;

namespace TopRightTasks.ViewModels;

public sealed partial class TaskViewModel : ObservableObject
{
    private readonly TaskOccurrence _occurrence;

    public TaskItem Task => _occurrence.Task;
    public DateTime OccurrenceStart => _occurrence.Start;
    public DateTime OccurrenceEnd   => _occurrence.End;

    [ObservableProperty] private bool _isActive;
    [ObservableProperty] private string _timeLabel   = string.Empty;
    [ObservableProperty] private double _progress;   // 0-100
    [ObservableProperty] private string _color       = "#FF0078D7";

    public int    Id    => Task.Id;
    public string Title => Task.Title;

    public TaskViewModel(TaskOccurrence occ)
    {
        _occurrence = occ;
        _color = occ.Task.Color;
        Refresh();
    }

    public void Refresh()
    {
        var now = DateTime.Now;
        IsActive = _occurrence.IsActiveAt(now);

        if (IsActive)
        {
            TimeLabel = TimeFormatter.FormatRemaining(OccurrenceEnd);
            var total   = (OccurrenceEnd - OccurrenceStart).TotalSeconds;
            var elapsed = (now - OccurrenceStart).TotalSeconds;
            Progress = total > 0 ? Math.Clamp(elapsed / total * 100.0, 0, 100) : 0;
        }
        else if (OccurrenceStart > now)
        {
            TimeLabel = TimeFormatter.FormatUntilStart(OccurrenceStart);
            Progress = 0;
        }
        else
        {
            TimeLabel = "done";
            Progress = 100;
        }
    }
}
