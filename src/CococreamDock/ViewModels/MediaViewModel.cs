using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CococreamDock.Services;
using Windows.Media.Control;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;

namespace CococreamDock.ViewModels;

/// <summary>Bài đang phát từ bất kỳ app nào báo lên Windows (Spotify, trình duyệt, Media Player…).</summary>
public sealed class MediaViewModel : ObservableObject
{
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private Session? _session;
    private string _title = "", _artist = "";
    private bool _playing, _hasMedia;
    private ImageSource? _art;
    private int _version;
    private readonly Lock _gate = new();

    public string Title { get => _title; private set => Set(ref _title, value); }
    public string Artist { get => _artist; private set => Set(ref _artist, value); }
    public bool IsPlaying { get => _playing; private set => Set(ref _playing, value); }
    public bool HasMedia { get => _hasMedia; private set => Set(ref _hasMedia, value); }
    public ImageSource? Art { get => _art; private set => Set(ref _art, value); }

    public MediaViewModel()
    {
        PlayPause = new RelayCommand(_ => Run(s => s.TryTogglePlayPauseAsync()));
        Next = new RelayCommand(_ => Run(s => s.TrySkipNextAsync()));
    }

    public RelayCommand PlayPause { get; }
    public RelayCommand Next { get; }

    public async Task StartAsync()
    {
        try
        {
            _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _manager.CurrentSessionChanged += (_, _) => Attach();
            Attach();
        }
        catch (Exception e) { Log.Error("Không đọc được trình phát nhạc", e); }
    }

    /// <summary>Gọi từ luồng nền của WinRT, có thể chồng nhau khi đổi trình phát.</summary>
    private void Attach()
    {
        lock (_gate) AttachLocked();
        _ = RefreshAsync();
    }

    private void AttachLocked()
    {
        if (_session != null)
        {
            _session.MediaPropertiesChanged -= OnChanged;
            _session.PlaybackInfoChanged -= OnChanged;
        }
        _session = _manager?.GetCurrentSession();
        if (_session != null)
        {
            _session.MediaPropertiesChanged += OnChanged;
            _session.PlaybackInfoChanged += OnChanged;
        }
    }

    private void OnChanged(Session s, object e) => _ = RefreshAsync();

    private async Task RefreshAsync()
    {
        // Sự kiện tới dồn dập: chỉ kết quả của lần đọc mới nhất được ghi lên giao diện.
        int version = Interlocked.Increment(ref _version);
        var s = _session;
        try
        {
            if (s == null) { await OnUi(() => { if (version == _version) { HasMedia = false; IsPlaying = false; Art = null; } }); return; }
            var props = await s.TryGetMediaPropertiesAsync();
            bool playing = s.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            byte[]? thumb = null;
            if (props.Thumbnail != null)
            {
                using var stream = (await props.Thumbnail.OpenReadAsync()).AsStream();
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms);
                thumb = ms.ToArray();
            }
            await OnUi(() =>
            {
                if (version != _version) return;
                Title = string.IsNullOrWhiteSpace(props.Title) ? "Đang phát" : props.Title;
                Artist = props.Artist ?? "";
                IsPlaying = playing;
                HasMedia = true;
                Art = thumb == null ? null : Decode(thumb);
            });
        }
        catch (Exception e) { Log.Error("Đọc bài đang phát", e); }
    }

    private void Run(Func<Session, Windows.Foundation.IAsyncOperation<bool>> action)
    {
        if (_session is { } s) _ = action(s).AsTask();
    }

    private static ImageSource? Decode(byte[] data)
    {
        try
        {
            var img = new BitmapImage();
            img.BeginInit();
            img.StreamSource = new MemoryStream(data);
            img.DecodePixelWidth = 96;
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.EndInit();
            img.Freeze();
            return img;
        }
        catch (Exception e) when (e is NotSupportedException or IOException or FileFormatException) { return null; }
    }

    private static Task OnUi(Action a) => Application.Current?.Dispatcher.InvokeAsync(a).Task ?? Task.CompletedTask;
}
