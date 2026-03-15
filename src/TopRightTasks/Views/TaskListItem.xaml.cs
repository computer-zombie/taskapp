using System;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using TopRightTasks.ViewModels;
using Windows.UI;

namespace TopRightTasks.Views;

public sealed partial class TaskListItem : UserControl
{
    private readonly TaskViewModel _vm;

    public event Action<int, TimeSpan>? ExtendRequested;
    public event Action<int>? EditRequested;
    public event Action<int>? DeleteRequested;

    public TaskListItem(TaskViewModel vm)
    {
        _vm = vm;
        InitializeComponent();
        ApplyTask();

        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(_vm.IsActive)
                               or nameof(_vm.TimeLabel)
                               or nameof(_vm.Progress))
                ApplyTask();
        };
    }

    private void ApplyTask()
    {
        TitleText.Text = _vm.Title;
        TimeLabelText.Text = _vm.TimeLabel;

        var accentColor = ParseColor(_vm.Color);
        ColorStripe.Background = new SolidColorBrush(accentColor);

        if (_vm.IsActive)
        {
            RootBorder.BorderBrush = new SolidColorBrush(accentColor);
            RootBorder.Background = new SolidColorBrush(Color.FromArgb(40, accentColor.R, accentColor.G, accentColor.B));
            TimeLabelText.Foreground = new SolidColorBrush(Colors.White);
            ExtendButton.Visibility = Visibility.Visible;

            // Show glowing dot
            StatusDot.Visibility = Visibility.Visible;
            UpdateDotColor();
        }
        else
        {
            RootBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
            RootBorder.Background = new SolidColorBrush(Color.FromArgb(255, 37, 37, 37));
            TimeLabelText.Foreground = new SolidColorBrush(Color.FromArgb(255, 170, 170, 170));
            ExtendButton.Visibility = Visibility.Collapsed;
            StatusDot.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateDotColor()
    {
        var remaining = _vm.Task.End - DateTime.Now;

        Color dotColor;
        bool glow;

        if (remaining.TotalMinutes <= 0)
        {
            // Expired — solid red, no glow
            dotColor = Color.FromArgb(255, 220, 50, 50);
            glow = false;
        }
        else if (remaining.TotalMinutes <= 5)
        {
            // Critical — red glow
            dotColor = Color.FromArgb(255, 220, 50, 50);
            glow = true;
        }
        else if (remaining.TotalMinutes <= 30)
        {
            // Warning — orange glow
            dotColor = Color.FromArgb(255, 255, 140, 0);
            glow = true;
        }
        else
        {
            // Healthy — green glow
            dotColor = Color.FromArgb(255, 0, 200, 100);
            glow = true;
        }

        var brush = new SolidColorBrush(dotColor);
        var outerBrush = new SolidColorBrush(Color.FromArgb(60, dotColor.R, dotColor.G, dotColor.B));
        var innerBrush = new SolidColorBrush(Color.FromArgb(120, dotColor.R, dotColor.G, dotColor.B));

        DotCore.Fill = brush;
        DotGlowInner.Fill = glow ? innerBrush : new SolidColorBrush(Colors.Transparent);
        DotGlowOuter.Fill = glow ? outerBrush : new SolidColorBrush(Colors.Transparent);

        // Pulse animation on glow rings
        if (glow)
            StartPulse();
        else
            StopPulse();
    }

    private void StartPulse()
    {
        var anim = new DoubleAnimation
        {
            From = 0.2,
            To = 1.0,
            Duration = new Duration(TimeSpan.FromSeconds(1.2)),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };

        Storyboard.SetTarget(anim, DotGlowOuter);
        Storyboard.SetTargetProperty(anim, "Opacity");

        var sb = new Storyboard();
        sb.Children.Add(anim);
        sb.Begin();
    }

    private void StopPulse()
    {
        DotGlowOuter.Opacity = 0;
        DotGlowInner.Opacity = 0;
    }

    private static Color ParseColor(string hex)
    {
        try
        {
            hex = hex.TrimStart('#');
            if (hex.Length == 6)
                return Color.FromArgb(255,
                    Convert.ToByte(hex[0..2], 16),
                    Convert.ToByte(hex[2..4], 16),
                    Convert.ToByte(hex[4..6], 16));
            if (hex.Length == 8)
                return Color.FromArgb(
                    Convert.ToByte(hex[0..2], 16),
                    Convert.ToByte(hex[2..4], 16),
                    Convert.ToByte(hex[4..6], 16),
                    Convert.ToByte(hex[6..8], 16));
        }
        catch { }
        return Color.FromArgb(255, 0, 120, 215);
    }

    private void RootBorder_PointerEntered(object sender, PointerRoutedEventArgs e)
    {
        MoreButton.Visibility = Visibility.Visible;
        if (!_vm.IsActive)
            RootBorder.Background = new SolidColorBrush(Color.FromArgb(255, 50, 50, 50));
    }

    private void RootBorder_PointerExited(object sender, PointerRoutedEventArgs e)
    {
        MoreButton.Visibility = Visibility.Collapsed;
        if (!_vm.IsActive)
            RootBorder.Background = new SolidColorBrush(Color.FromArgb(255, 37, 37, 37));
    }

    private void Extend10_Click(object s, RoutedEventArgs e) =>
        ExtendRequested?.Invoke(_vm.Id, TimeSpan.FromMinutes(10));

    private void Extend30_Click(object s, RoutedEventArgs e) =>
        ExtendRequested?.Invoke(_vm.Id, TimeSpan.FromMinutes(30));

    private void Extend60_Click(object s, RoutedEventArgs e) =>
        ExtendRequested?.Invoke(_vm.Id, TimeSpan.FromHours(1));

    private async void ExtendCustom_Click(object s, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            Title = "Extend by…",
            PrimaryButtonText = "Extend",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot
        };
        var box = new NumberBox
        {
            Value = 15,
            Minimum = 1,
            Maximum = 480,
            Header = "Minutes",
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline
        };
        dialog.Content = box;

        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            ExtendRequested?.Invoke(_vm.Id, TimeSpan.FromMinutes(box.Value));
    }

    private void Edit_Click(object s, RoutedEventArgs e) => EditRequested?.Invoke(_vm.Id);
    private void Delete_Click(object s, RoutedEventArgs e) => DeleteRequested?.Invoke(_vm.Id);
}
