using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace NetMonitor;

public sealed class NetworkSpeedInfo
{
    public long ReceivedBytesPerSec { get; set; }
    public long SentBytesPerSec { get; set; }
}

public sealed class NetworkMonitor : IDisposable
{
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Settings _settings;
    private Dictionary<string, (long recv, long sent)> _prev = new();

    public event Action<NetworkSpeedInfo>? Tick;

    public NetworkMonitor(Settings settings)
    {
        _settings = settings;
        _timer = new System.Windows.Forms.Timer { Interval = settings.UpdateIntervalMs };
        _timer.Tick += Timer_Tick;
    }

    public void Start() => _timer.Start();
    public void Stop() => _timer.Stop();

    public void Restart()
    {
        _timer.Stop();
        _timer.Interval = _settings.UpdateIntervalMs;
        _prev.Clear();
        _timer.Start();
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        try
        {
            long recv = 0, sent = 0;
            bool any = false;

            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up)
                    continue;
                if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    continue;

                if (!string.IsNullOrEmpty(_settings.InterfaceName) &&
                    !string.Equals(nic.Name, _settings.InterfaceName, StringComparison.OrdinalIgnoreCase))
                    continue;

                var stats = nic.GetIPv4Statistics();
                recv += stats.BytesReceived;
                sent += stats.BytesSent;
                any = true;
            }

            if (!any)
            {
                _prev.Clear();
                Tick?.Invoke(new NetworkSpeedInfo());
                return;
            }

            long down = 0, up = 0;
            if (_prev.Count > 0)
            {
                long recvPrev = 0, sentPrev = 0;
                foreach (var kv in _prev)
                {
                    recvPrev += kv.Value.recv;
                    sentPrev += kv.Value.sent;
                }
                down = Math.Max(0, (recv - recvPrev) * 1000 / _timer.Interval);
                up = Math.Max(0, (sent - sentPrev) * 1000 / _timer.Interval);
            }

            _prev.Clear();
            _prev["total"] = (recv, sent);

            Tick?.Invoke(new NetworkSpeedInfo
            {
                ReceivedBytesPerSec = down,
                SentBytesPerSec = up
            });
        }
        catch
        {
            // Ignore sampling errors; keep running.
        }
    }

    public List<string> GetActiveInterfaces() => NetworkInterfaceProvider.GetAll().Select(n => n.Name).ToList();

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= Timer_Tick;
        _timer.Dispose();
    }
}

public sealed class InterfaceItem
{
    public string Name { get; }
    public string Display { get; }
    public InterfaceItem(string name, string display) { Name = name; Display = display; }
    public override string ToString() => Display;
}

public static class NetworkInterfaceProvider
{
    public static IEnumerable<NetworkInterface> GetAll()
    {
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                continue;
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                continue;
            yield return nic;
        }
    }
}
