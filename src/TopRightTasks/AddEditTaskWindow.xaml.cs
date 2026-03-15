using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using TopRightTasks.Models;
using TopRightTasks.Services;
using Windows.UI;

namespace TopRightTasks;

public sealed partial class AddEditTaskWindow : Window
{
    private readonly TaskItem? _editTask;
    private bool _isEdit => _editTask != null;
    private string _selectedColor = "#0078D7";
    private Border? _activeSwatch;

    public AddEditTaskWindow(TaskItem? task)
    {
        _editTask = task;
        InitializeComponent();
        SetSize(400, _isEdit ? 620 : 620);
        PopulateForm();
    }

    private void SetSize(int w, int h)
    {
        var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var id = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hWnd);
        var aw = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(id);
        aw.Resize(new Windows.Graphics.SizeInt32(w, h));
    }

    private void PopulateForm()
    {
        if (_editTask == null)
        {
            var now = DateTime.Now.AddMinutes(5);
            StartDatePicker.Date = now.Date;
            StartTimePicker.Time = now.TimeOfDay;
            EndDatePicker.Date = now.Date;
            EndTimePicker.Time = now.AddHours(1).TimeOfDay;
            SelectSwatchByColor("#0078D7");
            return;
        }

        TitleBox.Text = _editTask.Title;
        StartDatePicker.Date = _editTask.Start.Date;
        StartTimePicker.Time = _editTask.Start.TimeOfDay;
        EndDatePicker.Date = _editTask.End.Date;
        EndTimePicker.Time = _editTask.End.TimeOfDay;
        SelectSwatchByColor(_editTask.Color);

        if (_editTask.IsRecurring)
        {
            RecurringToggle.IsOn = true;
            RecurrencePanel.Visibility = Visibility.Visible;

            int idx = _editTask.RecurrenceType switch { "weekly" => 1, "custom" => 2, _ => 0 };
            RecurrenceTypeBox.SelectedIndex = idx;

            foreach (var day in _editTask.RecurrenceDays)
            {
                switch (day)
                {
                    case "Mon": MonBtn.IsChecked = true; break;
                    case "Tue": TueBtn.IsChecked = true; break;
                    case "Wed": WedBtn.IsChecked = true; break;
                    case "Thu": ThuBtn.IsChecked = true; break;
                    case "Fri": FriBtn.IsChecked = true; break;
                    case "Sat": SatBtn.IsChecked = true; break;
                    case "Sun": SunBtn.IsChecked = true; break;
                }
            }

            if (_editTask.RecurrenceEnd.HasValue)
                RecurrenceEndPicker.Date = _editTask.RecurrenceEnd.Value.Date;
        }
    }

    private void SelectSwatchByColor(string hex)
    {
        // Find swatch whose background matches and select it
        foreach (var child in ColorSwatchPanel.Children)
        {
            if (child is Border b)
            {
                var bg = (b.Background as SolidColorBrush)?.Color;
                if (bg.HasValue && HexFromColor(bg.Value).Equals(hex, StringComparison.OrdinalIgnoreCase))
                {
                    SetActiveSwatch(b);
                    return;
                }
            }
        }
        // If no match, just select first swatch
        if (ColorSwatchPanel.Children.FirstOrDefault() is Border first)
            SetActiveSwatch(first);
    }

    private void Swatch_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is Border b)
            SetActiveSwatch(b);
    }

    private void SetActiveSwatch(Border b)
    {
        // Clear previous selection
        if (_activeSwatch != null)
            _activeSwatch.BorderBrush = new SolidColorBrush(Colors.Transparent);

        _activeSwatch = b;
        b.BorderBrush = new SolidColorBrush(Colors.White);

        var color = (b.Background as SolidColorBrush)?.Color ?? Colors.Blue;
        _selectedColor = HexFromColor(color);
    }

    private static string HexFromColor(Color c) =>
        $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    private void RecurringToggle_Toggled(object sender, RoutedEventArgs e)
    {
        RecurrencePanel.Visibility =
            RecurringToggle.IsOn ? Visibility.Visible : Visibility.Collapsed;
        SetSize(400, RecurringToggle.IsOn ? 700 : 620);
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!Validate(out var task)) return;

        var conflicts = App.ViewModel.FindOverlaps(task.Start, task.End, _isEdit ? task.Id : -1);
        if (conflicts.Count > 0 && OverrideCheck.IsChecked != true)
        {
            var first = conflicts[0];
            ConflictBar.Message =
                $"Overlaps with \"{first.Task.Title}\" " +
                $"({first.Start:MM/dd/yyyy HH:mm}–{first.End:HH:mm}). " +
                $"Resolve or check 'Allow overlap'.";
            ConflictBar.IsOpen = true;
            OverrideCheck.Visibility = Visibility.Visible;
            return;
        }

        if (_isEdit)
            App.ViewModel.ForceAddTask(task);
        else if (OverrideCheck.IsChecked == true)
            App.ViewModel.ForceAddTask(task);
        else
            App.ViewModel.TryAddTask(task);

        Close();
    }

    private bool Validate(out TaskItem task)
    {
        task = null!;

        if (string.IsNullOrWhiteSpace(TitleBox.Text))
        {
            ShowError("Title is required.");
            return false;
        }

        var start = StartDatePicker.Date.Date + StartTimePicker.Time;
        var end = EndDatePicker.Date.Date + EndTimePicker.Time;

        if (end <= start)
        {
            ShowError("End must be after start.");
            return false;
        }

        var t = new TaskItem
        {
            Id = _editTask?.Id ?? 0,
            Title = TitleBox.Text.Trim(),
            Start = start,
            End = end,
            Enabled = true,
            IsRecurring = RecurringToggle.IsOn,
            Color = _selectedColor,
        };

        if (t.IsRecurring)
        {
            var selItem = RecurrenceTypeBox.SelectedItem as ComboBoxItem;
            t.RecurrenceType = selItem?.Tag as string ?? "daily";
            t.RecurrenceDays = GetSelectedDays();
            t.RecurrenceEnd = RecurrenceEndPicker.Date.Date;
        }

        task = t;
        return true;
    }

    private List<string> GetSelectedDays()
    {
        var days = new List<string>();
        if (MonBtn.IsChecked == true) days.Add("Mon");
        if (TueBtn.IsChecked == true) days.Add("Tue");
        if (WedBtn.IsChecked == true) days.Add("Wed");
        if (ThuBtn.IsChecked == true) days.Add("Thu");
        if (FriBtn.IsChecked == true) days.Add("Fri");
        if (SatBtn.IsChecked == true) days.Add("Sat");
        if (SunBtn.IsChecked == true) days.Add("Sun");
        return days;
    }

    private void ShowError(string msg)
    {
        ConflictBar.Severity = Microsoft.UI.Xaml.Controls.InfoBarSeverity.Error;
        ConflictBar.Title = msg;
        ConflictBar.IsOpen = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => Close();
}
