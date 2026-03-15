using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TopRightTasks.Services;
using Windows.Storage.Pickers;

namespace TopRightTasks;

public sealed partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        SetSize(400, 320);

        AutoStartToggle.IsOn = StartupService.IsEnabled();
        SoundPathBox.Text    = App.Db.GetSetting("sound_path") ?? string.Empty;
    }

    private void SetSize(int w, int h)
    {
        var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var id   = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hWnd);
        var aw   = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(id);
        aw.Resize(new Windows.Graphics.SizeInt32(w, h));
    }

    private void AutoStartToggle_Toggled(object sender, RoutedEventArgs e)
    {
        // Preview only — saved on button click
    }

    private async void BrowseSound_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        var hWnd   = WinRT.Interop.WindowNative.GetWindowHandle(this);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hWnd);
        picker.FileTypeFilter.Add(".wav");
        picker.SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.MusicLibrary;
        var file = await picker.PickSingleFileAsync();
        if (file != null) SoundPathBox.Text = file.Path;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        StartupService.SetEnabled(AutoStartToggle.IsOn);
        App.ViewModel.SoundPath = SoundPathBox.Text;
        SavedBar.IsOpen = true;
    }
}
