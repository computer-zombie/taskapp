using System;
using System.IO;
using Windows.Media.Playback;
using Windows.Media.Core;

namespace TopRightTasks.Services;

public sealed class SoundService : IDisposable
{
    private MediaPlayer? _player;
    private string _soundPath;

    public SoundService(string? customPath = null)
    {
        _soundPath = ResolveDefaultPath(customPath);
    }

    private static string ResolveDefaultPath(string? customPath)
    {
        if (!string.IsNullOrWhiteSpace(customPath) && File.Exists(customPath))
            return customPath;

        var exeDir = AppContext.BaseDirectory;
        return Path.Combine(exeDir, "Assets", "alert.wav");
    }

    public void UpdatePath(string? path)
    {
        _soundPath = ResolveDefaultPath(path);
    }

    public void PlayAlert()
    {
        if (!File.Exists(_soundPath)) return;

        try
        {
            _player?.Dispose();
            _player = new MediaPlayer();
            _player.Source = MediaSource.CreateFromUri(new Uri(_soundPath));
            _player.Play();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"SoundService error: {ex.Message}");
        }
    }

    public void Dispose() => _player?.Dispose();
}
