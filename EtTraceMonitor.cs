using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Session;

namespace NetMonitor;

/// <summary>
/// Real-time per-process network byte accounting via the kernel ETW
/// "Microsoft-Windows-Kernel-Network" provider. Requires an elevated process.
/// </summary>
public sealed class EtTraceMonitor : IDisposable
{
    private const string SessionName = "NetMonitorETWTrace";

    private readonly object _gate = new();
    private Dictionary<uint, (long recv, long sent)> _current = new();
    private TraceEventSession? _session;
    private Thread? _processing;

    public bool Available { get; private set; }

    public void Start()
    {
        if (Available) return;

        if (TraceEventSession.IsElevated() != true) return;

        try
        {
            var session = new TraceEventSession(SessionName);
            session.BufferSizeMB = 8;
            session.EnableKernelProvider(KernelTraceEventParser.Keywords.NetworkTCPIP);

            session.Source.UnhandledEvents += _ => { };
            session.Source.Kernel.TcpIpSend += e => Add(e.ProcessID, e.size, sent: true);
            session.Source.Kernel.TcpIpRecv += e => Add(e.ProcessID, e.size, sent: false);
            session.Source.Kernel.UdpIpSend += e => Add(e.ProcessID, e.size, sent: true);
            session.Source.Kernel.UdpIpRecv += e => Add(e.ProcessID, e.size, sent: false);
            session.Source.Kernel.TcpIpSendIPV6 += e => Add(e.ProcessID, e.size, sent: true);
            session.Source.Kernel.TcpIpRecvIPV6 += e => Add(e.ProcessID, e.size, sent: false);
            session.Source.Kernel.UdpIpSendIPV6 += e => Add(e.ProcessID, e.size, sent: true);
            session.Source.Kernel.UdpIpRecvIPV6 += e => Add(e.ProcessID, e.size, sent: false);

            _session = session;
            _processing = new Thread(() =>
            {
                try { session.Source.Process(); }
                catch { /* session stopped/removed */ }
            })
            {
                IsBackground = true,
                Name = "NetMonitorEtTrace"
            };
            _processing.Start();
            Available = true;
        }
        catch
        {
            StopInternal();
            Available = false;
        }
    }

    public void Stop()
    {
        StopInternal();
        Available = false;
    }

    public Dictionary<uint, (long recv, long sent)> TakeDelta()
    {
        lock (_gate)
        {
            var snap = _current;
            _current = new Dictionary<uint, (long, long)>();
            return snap;
        }
    }

    private void Add(int pid, int size, bool sent)
    {
        if (pid <= 0 || pid == 4 || size < 0) return;

        lock (_gate)
        {
            if (_current.TryGetValue((uint)pid, out var acc))
                _current[(uint)pid] = sent
                    ? (acc.recv, acc.sent + size)
                    : (acc.recv + size, acc.sent);
            else
                _current[(uint)pid] = sent ? (0, size) : (size, 0);
        }
    }

    private void StopInternal()
    {
        var session = _session;
        _session = null;
        if (session != null)
        {
            try { session.Stop(); } catch { }
            session.Dispose();
        }

        lock (_gate)
        {
            _current.Clear();
        }
    }

    public void Dispose()
    {
        StopInternal();
        Available = false;
    }
}