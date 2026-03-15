using System;
using System.Collections.Specialized;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using TopRightTasks.Services;
using TopRightTasks.ViewModels;
using TopRightTasks.Views;
using Windows.Graphics;
using WinUIEx;

namespace TopRightTasks;

public sealed partial class MainWindow : Window
{
    private readonly MainViewModel _vm = App.ViewModel;
    private AppWindow? _appWindow;

    public MainWindow()
    {
        InitializeComponent();
        SetupWindow();
        BindViewModel();
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject parent)
    {
        var count = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            var child = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is ScrollViewer sv) return sv;
            var result = FindScrollViewer(child);
            if (result != null) return result;
        }
        return null;
    }


    private void SetupWindow()
    {
        // Get AppWindow for positioning
        var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var winId = Win32Interop.GetWindowIdFromWindow(hWnd);
        _appWindow = AppWindow.GetFromWindowId(winId);

        // Remove title bar, make frameless
        _appWindow.TitleBar.ExtendsContentIntoTitleBar = true;
        _appWindow.TitleBar.ButtonBackgroundColor = Colors.Transparent;
        _appWindow.TitleBar.ButtonInactiveBackgroundColor = Colors.Transparent;

        // Pin top-right
        PositionTopRight();

        // Presenter: no chrome
        var presenter = OverlappedPresenter.Create();
        presenter.IsResizable  = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = true;
        presenter.SetBorderAndTitleBar(hasBorder: true, hasTitleBar: true);
        _appWindow.SetPresenter(presenter);

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        int exStyle = GetWindowLong(hwnd, -20);
        SetWindowLong(hwnd, -20, exStyle | 0x20);

        // Make window background transparent so rounded corners show cleanly
        this.SystemBackdrop = null;

        _appWindow.Resize(new SizeInt32(320, 520));
        PositionTopRight();

        // Always on top
        presenter.IsAlwaysOnTop = true;

        // Restore saved position if any
        var db = App.Db;
        var posX = db.GetSetting("win_x");
        var posY = db.GetSetting("win_y");
        if (posX != null && posY != null &&
            int.TryParse(posX, out int x) && int.TryParse(posY, out int y))
        {
            _appWindow.Move(new PointInt32(x, y));
        }

        // Save position on close
        this.Closed += (_, _) =>
        {
            var pos = _appWindow.Position;
            db.SetSetting("win_x", pos.X.ToString());
            db.SetSetting("win_y", pos.Y.ToString());
        };

        TaskScrollViewer.PointerWheelChanged += (s, e) =>
        {
            var delta = e.GetCurrentPoint(TaskScrollViewer).Properties.MouseWheelDelta;
            TaskScrollViewer.ChangeView(null, TaskScrollViewer.VerticalOffset - delta, null);
            e.Handled = true;
        };

    }

    private void PositionTopRight()
    {
        var display = DisplayArea.GetFromWindowId(
            Win32Interop.GetWindowIdFromWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)),
            DisplayAreaFallback.Primary);
        var workArea = display.WorkArea;
        var size = _appWindow!.Size;
        int margin = 16;
        _appWindow.Move(new PointInt32(workArea.X + workArea.Width - size.Width - margin, workArea.Y + margin));
    }

    private void BindViewModel()
    {
        // Clock
        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(_vm.ClockText))
                ClockText.Text = _vm.ClockText;
        };
        ClockText.Text = _vm.ClockText;

        // Rebuild task list when collection changes
        _vm.UpcomingTasks.CollectionChanged += (_, _) => RebuildTaskList();
        RebuildTaskList();
    }



    private void RebuildTaskList()
    {
        TaskListPanel.Children.Clear();
        foreach (var taskVm in _vm.UpcomingTasks)
        {
            var item = new TaskListItem(taskVm);
            item.ExtendRequested += (id, extra) => _vm.ExtendTask(id, extra);
            item.EditRequested   += (id) => OpenEdit(id);
            item.DeleteRequested += (id) => _vm.DeleteTask(id);
            TaskListPanel.Children.Add(item);
            item.PointerWheelChanged += (s, e) =>
            {
                var scrollViewer = FindScrollViewer(TaskListPanel);
                scrollViewer?.ChangeView(null, scrollViewer.VerticalOffset - e.GetCurrentPoint(null).Properties.MouseWheelDelta, null);
                e.Handled = true;
            };
        }
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var win = new AddEditTaskWindow(null);
        win.Activate();
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var win = new SettingsWindow();
        win.Activate();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }
    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        this.Minimize();
    }

    private void OpenEdit(int taskId)
    {
        var task = App.ViewModel.UpcomingTasks
            .FirstOrDefault(v => v.Id == taskId)?.Task;
        if (task == null) return;
        var win = new AddEditTaskWindow(task);
        win.Activate();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
}
