using HitokotoTaskbar.Core;
using HitokotoTaskbar.Native;

namespace HitokotoTaskbar.UI;

/// <summary>Each taskbar owns its content and sends interactions with its display ID.</summary>
public sealed class TaskbarOverlays(Action<string> next, Action<string> menu) : IDisposable
{
    private readonly Dictionary<string, OverlayWindow> _windows = new(StringComparer.OrdinalIgnoreCase);
    private AppSettings _settings = new();
    private IReadOnlyDictionary<string, HitokotoQuote> _quotes = new Dictionary<string, HitokotoQuote>();
    private IReadOnlyDictionary<string, string> _statuses = new Dictionary<string, string>();

    public void Apply(AppSettings settings, IReadOnlyDictionary<string, HitokotoQuote> quotes,
        IReadOnlyDictionary<string, string> statuses)
    {
        (_settings, _quotes, _statuses) = (settings, quotes, statuses);
        foreach (var (device, window) in _windows) ApplyTo(device, window);
    }

    public void Place(IReadOnlyList<TaskbarSnapshot> snapshots, Func<PixelRect, bool>? isFullscreen = null)
    {
        isFullscreen ??= FullscreenDetector.IsFullscreenOnMonitor;
        var active = snapshots.Select(s => s.Monitor.DeviceName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var device in _windows.Keys.Where(device => !active.Contains(device)).ToArray())
        {
            _windows[device].Close();
            _windows.Remove(device);
        }
        foreach (var snapshot in snapshots)
        {
            var device = snapshot.Monitor.DeviceName;
            _windows.TryGetValue(device, out var window);
            // Recheck fullscreen immediately before placement: another monitor may have
            // required an asynchronous scan since this snapshot was collected.
            if (!snapshot.IsVisible || snapshot.IsFullscreen || isFullscreen(snapshot.Monitor.Bounds))
            {
                window?.Conceal();
                continue;
            }
            if (window is null)
            {
                window = new OverlayWindow();
                _windows.Add(device, window);
                window.Closed += (_, _) => _windows.Remove(device);
                window.InitializeHandle();
                window.NextRequested += () => next(device);
                window.MenuRequested += () => menu(device);
                ApplyTo(device, window);
            }
            window.ShowAt(window.MeasurePlacement(snapshot), snapshot.Monitor.Scale);
        }
    }

    private void ApplyTo(string device, OverlayWindow window) =>
        window.Apply(_settings, _quotes.GetValueOrDefault(device), _statuses.GetValueOrDefault(device));

    public bool Conceal(string device)
    {
        if (!_windows.TryGetValue(device, out var window) || !window.IsVisible) return false;
        window.Conceal();
        return true;
    }

    public void ConcealAll()
    {
        foreach (var window in _windows.Values) window.Conceal();
    }

    public IReadOnlyDictionary<string, WindowDiagnostic> Inspect() =>
        _windows.ToDictionary(entry => entry.Key, entry => NativeWindow.Inspect(entry.Value.Handle), StringComparer.OrdinalIgnoreCase);

    public void Dispose()
    {
        foreach (var window in _windows.Values.ToArray()) window.Close();
        _windows.Clear();
    }
}
