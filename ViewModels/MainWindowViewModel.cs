using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YoutubeDLSharp;
using YoutubeDLSharp.Options;

namespace YoutubeDownloader.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private YoutubeDL? _ytdl;
    private CancellationTokenSource? _cts;

    [ObservableProperty] private string _url = string.Empty;
    [ObservableProperty] private string _status = "Готов";
    [ObservableProperty] private string _outputFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "YoutubeDownloads");
    [ObservableProperty] private double _progress = 0;
    [ObservableProperty] private bool _isDownloading = false;

    private async Task EnsureInitializedAsync()
    {
        if (_ytdl != null) return;

        Status = "Загрузка yt-dlp, FFmpeg и Deno...";
        try
        {
            // Скачиваем бинарники во временную папку приложения
            var binDir = Path.Combine(AppContext.BaseDirectory, "bin");
            Directory.CreateDirectory(binDir);

            await Utils.DownloadYtDlp(binDir);
            await Utils.DownloadFFmpeg(binDir);
            await Utils.DownloadDeno(binDir); // для YouTube

            _ytdl = new YoutubeDL
            {
                YoutubeDLPath = Path.Combine(binDir, "yt-dlp.exe"),
                FFmpegPath = Path.Combine(binDir, "ffmpeg.exe"),
                OutputFolder = OutputFolder
            };

            Status = "Готов к скачиванию";
        }
        catch (Exception ex)
        {
            Status = $"Ошибка инициализации: {ex.Message}";
            throw;
        }
    }

    [RelayCommand]
    private async Task DownloadVideoAsync()
    {
        if (string.IsNullOrWhiteSpace(Url)) { Status = "Введите ссылку"; return; }

        try
        {
            await EnsureInitializedAsync();
            _cts = new CancellationTokenSource();
            IsDownloading = true;
            Progress = 0;
            Status = "Скачивание видео...";

            var progress = new Progress<DownloadProgress>(p =>
            {
                Progress = p.Progress * 100;
                Status = $"Скачивание: {p.Progress:P0}";
            });

            var res = await _ytdl!.RunVideoDownload(Url, progress: progress, ct: _cts.Token);

            if (res.Success)
            {
                Status = $"Готово: {res.Data}";
                Progress = 100;
            }
            else
            {
                Status = $"Ошибка: {string.Join(", ", res.ErrorOutput)}";
            }
        }
        catch (OperationCanceledException)
        {
            Status = "Отменено";
        }
        catch (Exception ex)
        {
            Status = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsDownloading = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    [RelayCommand]
    private async Task DownloadAudioAsync()
    {
        if (string.IsNullOrWhiteSpace(Url)) { Status = "Введите ссылку"; return; }

        try
        {
            await EnsureInitializedAsync();
            _cts = new CancellationTokenSource();
            IsDownloading = true;
            Progress = 0;
            Status = "Скачивание аудио (MP3)...";

            var progress = new Progress<DownloadProgress>(p =>
            {
                Progress = p.Progress * 100;
                Status = $"Скачивание: {p.Progress:P0}";
            });

            var res = await _ytdl!.RunAudioDownload(Url, AudioConversionFormat.Mp3, progress: progress, ct: _cts.Token);

            if (res.Success)
            {
                Status = $"Готово: {res.Data}";
                Progress = 100;
            }
            else
            {
                Status = $"Ошибка: {string.Join(", ", res.ErrorOutput)}";
            }
        }
        catch (OperationCanceledException)
        {
            Status = "Отменено";
        }
        catch (Exception ex)
        {
            Status = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsDownloading = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    [RelayCommand]
    private void CancelDownload()
    {
        _cts?.Cancel();
        Status = "Отмена...";
    }
}