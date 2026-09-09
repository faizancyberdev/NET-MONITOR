using System.Net.NetworkInformation;

namespace NetMonitor;

public sealed class LatencyMonitor : IDisposable
{
    private readonly System.Windows.Forms.Timer _timer;
    private bool _busy;

    public string Host { get; set; } = "8.8.8.8";
    public int TimeoutMs { get; set; } = 1000;

    public event Action<long?>? Tick;

    public LatencyMonitor(Settings settings)
    {
        _timer = new System.Windows.Forms.Timer { Interval = settings.UpdateIntervalMs };
        _timer.Tick += Timer_Tick;
    }

    public void Start() => _timer.Start();
    public void Stop() => _timer.Stop();

    public void Restart()
    {
        _timer.Stop();
        _timer.Interval = _timer.Interval;
        _timer.Start();
    }

    private async void Timer_Tick(object? sender, EventArgs e)
    {
        if (_busy) return;
        _busy = true;

        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(Host, TimeoutMs);
            if (reply.Status == IPStatus.Success)
                Tick?.Invoke(reply.RoundtripTime);
            else
                Tick?.Invoke(null);
        }
        catch
        {
            Tick?.Invoke(null);
        }
        finally
        {
            _busy = false;
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= Timer_Tick;
        _timer.Dispose();
    }
}
