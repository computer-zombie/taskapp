using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using TopRightTasks.Models;
using TopRightTasks.Services;

namespace TopRightTasks.ViewModels;

public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly DatabaseService  _db;
    private readonly SchedulerService _scheduler;
    private readonly SoundService     _sound;
    private readonly DispatcherQueue  _dispatcher;

    private List<TaskItem> _allTasks = new();

    [ObservableProperty] private string _clockText = string.Empty;
    [ObservableProperty] private TaskViewModel? _activeTask;
    [ObservableProperty] private string _statusMessage = string.Empty;

    public ObservableCollection<TaskViewModel> UpcomingTasks { get; } = new();

    // Settings
    [ObservableProperty] private bool _autoStart;
    [ObservableProperty] private string _soundPath = string.Empty;

    public MainViewModel(
        DatabaseService db,
        SchedulerService scheduler,
        SoundService sound,
        DispatcherQueue dispatcher)
    {
        _db         = db;
        _scheduler  = scheduler;
        _sound      = sound;
        _dispatcher = dispatcher;

        _scheduler.Tick              += OnTick;
        _scheduler.ActiveTaskChanged += OnActiveTaskChanged;

        LoadSettings();
        Reload();
        _scheduler.Start();
    }

    private void Reload()
    {
        _allTasks = _db.LoadAllTasks();
        _scheduler.LoadTasks(_allTasks);
        RefreshList();
    }

    private void RefreshList()
    {
        var upcoming = _scheduler.GetUpcoming(30);
        _dispatcher.TryEnqueue(() =>
        {
            UpcomingTasks.Clear();
            foreach (var occ in upcoming)
                UpcomingTasks.Add(new TaskViewModel(occ));
        });
    }

    private void OnTick()
    {
        _dispatcher.TryEnqueue(() =>
        {
            ClockText = DateTime.Now.ToString("HH:mm");
            foreach (var vm in UpcomingTasks) vm.Refresh();
            ActiveTask?.Refresh();
        });
    }

    private void OnActiveTaskChanged(TaskOccurrence? occ)
    {
        _dispatcher.TryEnqueue(() =>
        {
            if (occ != null)
            {
                _sound.PlayAlert();
                ActiveTask = UpcomingTasks.FirstOrDefault(v => v.Id == occ.Task.Id && v.OccurrenceStart == occ.Start);
            }
            else
            {
                ActiveTask = null;
            }
        });
    }

    // ── CRUD ───────────────────────────────────────────────────────────────

    public (bool ok, List<TaskOccurrence> conflicts) TryAddTask(TaskItem t)
    {
        var conflicts = _scheduler.FindOverlaps(t.Start, t.End);
        if (conflicts.Count > 0) return (false, conflicts);
        var id = _db.InsertTask(t);
        t.Id = id;
        _allTasks.Add(t);
        _scheduler.UpdateTask(t, _allTasks);
        RefreshList();
        return (true, conflicts);
    }

    public (bool ok, List<TaskOccurrence> conflicts) TryUpdateTask(TaskItem t)
    {
        var conflicts = _scheduler.FindOverlaps(t.Start, t.End, excludeId: t.Id);
        if (conflicts.Count > 0) return (false, conflicts);
        _db.UpdateTask(t);
        var idx = _allTasks.FindIndex(x => x.Id == t.Id);
        if (idx >= 0) _allTasks[idx] = t;
        _scheduler.UpdateTask(t, _allTasks);
        RefreshList();
        return (true, conflicts);
    }

    public void ForceAddTask(TaskItem t)
    {
        if (t.Id == 0)
        {
            t.Id = _db.InsertTask(t);
            _allTasks.Add(t);
        }
        else
        {
            _db.UpdateTask(t);
            var idx = _allTasks.FindIndex(x => x.Id == t.Id);
            if (idx >= 0) _allTasks[idx] = t;
        }
        _scheduler.UpdateTask(t, _allTasks);
        RefreshList();
    }

    public void DeleteTask(int id)
    {
        _db.DeleteTask(id);
        _allTasks.RemoveAll(t => t.Id == id);
        _scheduler.RemoveTask(id, _allTasks);
        RefreshList();
    }

    public void ExtendTask(int id, TimeSpan extra)
    {
        var task = _allTasks.FirstOrDefault(t => t.Id == id);
        if (task == null) return;
        task.End = task.End + extra;
        _db.UpdateEndTime(id, task.End);
        _scheduler.UpdateTask(task, _allTasks);
        RefreshList();
    }

    public List<TaskOccurrence> FindOverlaps(DateTime start, DateTime end, int excludeId = -1)
        => _scheduler.FindOverlaps(start, end, excludeId);

    // ── Settings ───────────────────────────────────────────────────────────

    private void LoadSettings()
    {
        AutoStart = StartupService.IsEnabled();
        SoundPath = _db.GetSetting("sound_path") ?? string.Empty;
    }

    partial void OnAutoStartChanged(bool value)
    {
        StartupService.SetEnabled(value);
    }

    partial void OnSoundPathChanged(string value)
    {
        _db.SetSetting("sound_path", value);
        _sound.UpdatePath(value);
    }

    public void Dispose()
    {
        _scheduler.Tick              -= OnTick;
        _scheduler.ActiveTaskChanged -= OnActiveTaskChanged;
    }
}
