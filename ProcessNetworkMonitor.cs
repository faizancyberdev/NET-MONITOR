using System.Diagnostics;
using System.Runtime.InteropServices;

namespace NetMonitor;

public sealed class ProgramSpeedInfo
{
    public string DisplayName { get; init; } = "";
    public string ProcessName { get; init; } = "";
    public long DownloadBytesPerSec { get; init; }
    public long UploadBytesPerSec { get; init; }
    public long TotalBytesPerSec => DownloadBytesPerSec + UploadBytesPerSec;
}

public sealed class ProcessNetworkMonitor : IDisposable
{
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Settings _settings;
    private readonly EtTraceMonitor _et = new();
    private Dictionary<uint, (long recv, long sent)> _prevByPid = new();
    private readonly Dictionary<uint, string> _processNameCache = new();
    private readonly Dictionary<uint, string> _processFileCache = new();
    private readonly HashSet<string> _enabledConnections = new();
    private readonly Dictionary<uint, double> _smoothRecv = new();
    private readonly Dictionary<uint, double> _smoothSent = new();
    private readonly Dictionary<uint, long> _lastTrafficByPid = new();
    private readonly double _smoothAlpha;
    private bool _sawValidSpeedData;

    private const double SmoothTauSeconds = 3.5;
    private const long HoldMillis = 6000;

    public event Action<List<ProgramSpeedInfo>>? Tick;

    public bool SupportsIPv6 { get; private set; } = true;

    /// <summary>True if a real per-process speed source (ETW or EStats) is producing data.</summary>
    public bool SpeedSourceAvailable => _et.Available || _sawValidSpeedData;

    #region P/Invoke

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedTcpTable(IntPtr pTcpTable, ref uint dwOutBufLen,
        bool bOrder, int ulAf, int tableClass, uint reserved);

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedTcp6Table(IntPtr pTcpTable, ref uint dwOutBufLen,
        bool bOrder, int ulAf, int tableClass, uint reserved);

    [DllImport("iphlpapi.dll")]
    private static extern uint SetPerTcpConnectionEStats(
        [In] ref MIB_TCPROW pRow, uint dwType,
        [In] IntPtr pStats, uint dwSize, uint dwOffset);

    [DllImport("iphlpapi.dll")]
    private static extern uint GetPerTcpConnectionEStats(
        [In] ref MIB_TCPROW pRow, uint dwType,
        [In, Out] IntPtr pStats, uint dwSize, uint dwOffset);

    [DllImport("iphlpapi.dll")]
    private static extern uint SetPerTcp6ConnectionEStats(
        [In] ref MIB_TCP6ROW pRow, uint dwType,
        [In] IntPtr pStats, uint dwSize, uint dwOffset);

    [DllImport("iphlpapi.dll")]
    private static extern uint GetPerTcp6ConnectionEStats(
        [In] ref MIB_TCP6ROW pRow, uint dwType,
        [In, Out] IntPtr pStats, uint dwSize, uint dwOffset);

    private const int AF_INET = 2;
    private const int AF_INET6 = 23;
    private const int TCP_TABLE_OWNER_PID_ALL = 5;
    private const uint KES_DATA_PROJECTION_STATS = 2;
    private const int ERROR_INSUFFICIENT_BUFFER = 122;
    private const int NO_ERROR = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct MIB_TCPROW
    {
        public uint dwState;
        public uint dwLocalAddr;
        public uint dwLocalPort;
        public uint dwRemoteAddr;
        public uint dwRemotePort;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MIB_TCPROW_OWNER_PID
    {
        public uint dwState;
        public uint dwLocalAddr;
        public uint dwLocalPort;
        public uint dwRemoteAddr;
        public uint dwRemotePort;
        public uint dwOwningPid;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MIB_TCP6ROW
    {
        public uint State;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] LocalAddr;
        public uint LocalScopeId;
        public uint LocalPort;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] RemoteAddr;
        public uint RemoteScopeId;
        public uint RemotePort;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MIB_TCP6ROW_OWNER_PID
    {
        public uint State;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] LocalAddr;
        public uint LocalScopeId;
        public uint LocalPort;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] RemoteAddr;
        public uint RemoteScopeId;
        public uint RemotePort;
        public uint OwningPid;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TCP_ESTATS_DATA_ROD_v0
    {
        public ulong DataBytesOut;
        public ulong DataBytesIn;
        public ulong NonComplianceDatagrams;
        public ulong OutSegs;
        public ulong RetransSegs;
        public ulong InSegs;
        public ulong InDatagrams;
        public ulong NumECN;
        public ulong OutDatagramsRcvd;
    }

    #endregion

    #region Friendly name mapping

    private static readonly Dictionary<string, string> FriendlyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["brave"] = "Brave Browser",
        ["bravebrowser"] = "Brave Browser",
        ["chrome"] = "Google Chrome",
        ["firefox"] = "Mozilla Firefox",
        ["msedge"] = "Microsoft Edge",
        ["opera"] = "Opera",
        ["operaGX"] = "Opera GX",
        ["vivaldi"] = "Vivaldi",
        ["discord"] = "Discord",
        ["spotify"] = "Spotify",
        ["code"] = "VS Code",
        ["teams"] = "Microsoft Teams",
        ["slack"] = "Slack",
        ["telegram"] = "Telegram",
        ["whatsapp"] = "WhatsApp",
        ["steam"] = "Steam",
        ["thunderbird"] = "Thunderbird",
        ["outlook"] = "Outlook",
        ["zoom"] = "Zoom",
        ["skype"] = "Skype",
        ["devenv"] = "Visual Studio",
        ["powershell"] = "PowerShell",
        ["explorer"] = "File Explorer",
        ["widget"] = "Windows Widgets",
        ["searchhost"] = "Windows Search",
        ["copilot"] = "Windows Copilot",
        ["onedrive"] = "OneDrive",
        ["onedrivestandalone"] = "OneDrive",
        ["dropbox"] = "Dropbox",
        ["qbittorrent"] = "qBittorrent",
        ["transmission"] = "Transmission",
        ["deluge"] = "Deluge",
        ["putty"] = "PuTTY",
        ["windscp"] = "WinSCP",
        ["filezilla"] = "FileZilla",
        ["curl"] = "cURL",
        ["nordvpn"] = "NordVPN",
        ["wireguard"] = "WireGuard",
        ["openvpn"] = "OpenVPN",
        ["protonvpn"] = "Proton VPN",
        ["surfeasy"] = "SurfEasy",
        ["tor"] = "Tor Browser",
        ["torbrowser"] = "Tor Browser",
        ["epic"] = "Epic Browser",
        ["browser"] = "Browser",
        ["java"] = "Java",
        ["javaw"] = "Java",
        ["python"] = "Python",
        ["python3"] = "Python",
        ["node"] = "Node.js",
        ["dotnet"] = ".NET",
        ["npm"] = "NPM",
        ["git"] = "Git",
        ["docker"] = "Docker",
        ["postman"] = "Postman",
        ["obsidian"] = "Obsidian",
        ["notion"] = "Notion",
        ["figma"] = "Figma",
        ["canva"] = "Canva",
        ["twitch"] = "Twitch",
        ["youtube"] = "YouTube",
        ["netflix"] = "Netflix",
        ["vlc"] = "VLC",
        ["photoshop"] = "Photoshop",
        ["blender"] = "Blender",
        ["warp-svc"] = "Cloudflare WARP",
        ["warp-cli"] = "Cloudflare WARP",
        ["Cloudflare WARP"] = "Cloudflare WARP",
        ["cloudflared"] = "Cloudflare Tunnel",
    };

    #endregion

    public ProcessNetworkMonitor(Settings settings)
    {
        _settings = settings;
        _timer = new System.Windows.Forms.Timer { Interval = settings.UpdateIntervalMs };
        _timer.Tick += Timer_Tick;
        double intervalSec = Math.Max(50, settings.UpdateIntervalMs) / 1000.0;
        _smoothAlpha = 1 - Math.Exp(-intervalSec / SmoothTauSeconds);
    }

    public void Start()
    {
        _et.Start();
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
        _et.Stop();
    }

    public void Restart()
    {
        _timer.Stop();
        _et.Stop();
        _et.Start();
        _timer.Interval = _settings.UpdateIntervalMs;
        _prevByPid.Clear();
        _processNameCache.Clear();
        _processFileCache.Clear();
        _enabledConnections.Clear();
        _smoothRecv.Clear();
        _smoothSent.Clear();
        _lastTrafficByPid.Clear();
        _sawValidSpeedData = false;
        _timer.Start();
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        try
        {
            var connections = GetTcpConnections();
            var connectedPids = new HashSet<uint>(connections.Select(c => c.Pid));

            Dictionary<uint, (long recv, long sent)> currentByPid;
            if (_et.Available)
            {
                currentByPid = _et.TakeDelta();
            }
            else
            {
                currentByPid = new Dictionary<uint, (long recv, long sent)>();
                foreach (var conn in connections)
                {
                    if (_enabledConnections.Add(conn.Key))
                        EnableEStats(conn);
                }

                var currentKeys = new HashSet<string>(connections.Select(c => c.Key));
                _enabledConnections.IntersectWith(currentKeys);

                foreach (var conn in connections)
                {
                    if (TryGetBytes(conn, out long recv, out long sent))
                    {
                        if (currentByPid.TryGetValue(conn.Pid, out var acc))
                            currentByPid[conn.Pid] = (acc.recv + recv, acc.sent + sent);
                        else
                            currentByPid[conn.Pid] = (recv, sent);
                        _sawValidSpeedData = true;
                    }
                }
            }

            foreach (var pid in connectedPids)
            {
                if (!currentByPid.ContainsKey(pid))
                    currentByPid[pid] = (0, 0);
            }

            if (currentByPid.Count == 0)
            {
                _prevByPid.Clear();
                _smoothRecv.Clear();
                _smoothSent.Clear();
                _lastTrafficByPid.Clear();
                Tick?.Invoke(new List<ProgramSpeedInfo>());
                return;
            }

            var result = new List<ProgramSpeedInfo>();
            long now = Environment.TickCount64;
            var allPids = new HashSet<uint>(_prevByPid.Keys);
            allPids.UnionWith(currentByPid.Keys);

            foreach (uint pid in allPids)
            {
                long curRecv = currentByPid.TryGetValue(pid, out var c) ? c.recv : 0;
                long curSent = currentByPid.TryGetValue(pid, out var c2) ? c2.sent : 0;
                long prevRecv = _prevByPid.TryGetValue(pid, out var p) ? p.recv : 0;
                long prevSent = _prevByPid.TryGetValue(pid, out var p2) ? p2.sent : 0;

                long downBps = Math.Max(0, curRecv - prevRecv);
                long upBps = Math.Max(0, curSent - prevSent);

                if (downBps > 0 || upBps > 0)
                    _lastTrafficByPid[pid] = now;

                bool stillListed = currentByPid.ContainsKey(pid) ||
                                   now - _lastTrafficByPid.GetValueOrDefault(pid) < HoldMillis;
                if (!stillListed)
                    continue;

                double sRecv = _smoothRecv.TryGetValue(pid, out double r) ? r : 0;
                double sSent = _smoothSent.TryGetValue(pid, out double s) ? s : 0;
                sRecv += _smoothAlpha * (downBps - sRecv);
                sSent += _smoothAlpha * (upBps - sSent);
                _smoothRecv[pid] = sRecv;
                _smoothSent[pid] = sSent;

                result.Add(new ProgramSpeedInfo
                {
                    DisplayName = GetDisplayNameForPid(pid),
                    ProcessName = GetProcessFileNameForPid(pid),
                    DownloadBytesPerSec = (long)Math.Round(sRecv),
                    UploadBytesPerSec = (long)Math.Round(sSent)
                });
            }

            _prevByPid = currentByPid;

            var stale = _smoothRecv.Keys.ToList();
            foreach (uint pid in stale)
            {
                if (currentByPid.ContainsKey(pid)) continue;
                if (now - _lastTrafficByPid.GetValueOrDefault(pid) >= HoldMillis)
                {
                    _smoothRecv.Remove(pid);
                    _smoothSent.Remove(pid);
                    _lastTrafficByPid.Remove(pid);
                }
            }

            Tick?.Invoke(result);
        }
        catch
        {
            Tick?.Invoke(new List<ProgramSpeedInfo>());
        }
    }

    private List<Connection> GetTcpConnections()
    {
        var result = GetTcp4Connections();
        try
        {
            result.AddRange(GetTcp6Connections());
        }
        catch (EntryPointNotFoundException)
        {
            SupportsIPv6 = false;
        }
        catch
        {
            SupportsIPv6 = false;
        }
        return result;
    }

    private static List<Connection> GetTcp4Connections()
    {
        var result = new List<Connection>();
        uint bufferSize = 0;

        uint ret = GetExtendedTcpTable(IntPtr.Zero, ref bufferSize, false, AF_INET, TCP_TABLE_OWNER_PID_ALL, 0);
        if (ret != ERROR_INSUFFICIENT_BUFFER)
            return result;

        IntPtr tablePtr = Marshal.AllocHGlobal((int)bufferSize);
        try
        {
            ret = GetExtendedTcpTable(tablePtr, ref bufferSize, false, AF_INET, TCP_TABLE_OWNER_PID_ALL, 0);
            if (ret != NO_ERROR)
                return result;

            int rowCount = Marshal.ReadInt32(tablePtr);
            IntPtr rowPtr = tablePtr + 4;

            for (int i = 0; i < rowCount; i++)
            {
                var row = Marshal.PtrToStructure<MIB_TCPROW_OWNER_PID>(rowPtr);
                var conn = new Connection
                {
                    IsIPv6 = false,
                    Pid = row.dwOwningPid,
                    Row4 = new MIB_TCPROW
                    {
                        dwState = row.dwState,
                        dwLocalAddr = row.dwLocalAddr,
                        dwLocalPort = row.dwLocalPort,
                        dwRemoteAddr = row.dwRemoteAddr,
                        dwRemotePort = row.dwRemotePort
                    },
                    Row6 = default
                };
                conn.Key = ConnectionKey(conn);
                result.Add(conn);
                rowPtr += Marshal.SizeOf<MIB_TCPROW_OWNER_PID>();
            }
        }
        finally
        {
            Marshal.FreeHGlobal(tablePtr);
        }

        return result;
    }

    private static List<Connection> GetTcp6Connections()
    {
        var result = new List<Connection>();
        uint bufferSize = 0;

        uint ret = GetExtendedTcp6Table(IntPtr.Zero, ref bufferSize, false, AF_INET6, TCP_TABLE_OWNER_PID_ALL, 0);
        if (ret != ERROR_INSUFFICIENT_BUFFER)
            return result;

        IntPtr tablePtr = Marshal.AllocHGlobal((int)bufferSize);
        try
        {
            ret = GetExtendedTcp6Table(tablePtr, ref bufferSize, false, AF_INET6, TCP_TABLE_OWNER_PID_ALL, 0);
            if (ret != NO_ERROR)
                return result;

            int rowCount = Marshal.ReadInt32(tablePtr);
            IntPtr rowPtr = tablePtr + 4;

            for (int i = 0; i < rowCount; i++)
            {
                var row = Marshal.PtrToStructure<MIB_TCP6ROW_OWNER_PID>(rowPtr);
                var conn = new Connection
                {
                    IsIPv6 = true,
                    Pid = row.OwningPid,
                    Row4 = default,
                    Row6 = new MIB_TCP6ROW
                    {
                        State = row.State,
                        LocalAddr = row.LocalAddr,
                        LocalScopeId = row.LocalScopeId,
                        LocalPort = row.LocalPort,
                        RemoteAddr = row.RemoteAddr,
                        RemoteScopeId = row.RemoteScopeId,
                        RemotePort = row.RemotePort
                    }
                };
                conn.Key = ConnectionKey(conn);
                result.Add(conn);
                rowPtr += Marshal.SizeOf<MIB_TCP6ROW_OWNER_PID>();
            }
        }
        finally
        {
            Marshal.FreeHGlobal(tablePtr);
        }

        return result;
    }

    private void EnableEStats(Connection conn)
    {
        IntPtr ptr = Marshal.AllocHGlobal(1);
        try
        {
            Marshal.WriteByte(ptr, 0, 1);
            if (conn.IsIPv6)
                SetPerTcp6ConnectionEStats(ref conn.Row6, KES_DATA_PROJECTION_STATS, ptr, 1, 0);
            else
                SetPerTcpConnectionEStats(ref conn.Row4, KES_DATA_PROJECTION_STATS, ptr, 1, 0);
        }
        catch { }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    private static bool TryGetBytes(Connection conn, out long recv, out long sent)
    {
        recv = sent = 0;
        int sz = Marshal.SizeOf<TCP_ESTATS_DATA_ROD_v0>();
        IntPtr ptr = Marshal.AllocHGlobal(sz);
        try
        {
            uint ret = conn.IsIPv6
                ? GetPerTcp6ConnectionEStats(ref conn.Row6, KES_DATA_PROJECTION_STATS, ptr, (uint)sz, 0)
                : GetPerTcpConnectionEStats(ref conn.Row4, KES_DATA_PROJECTION_STATS, ptr, (uint)sz, 0);
            if (ret != NO_ERROR) return false;
            var rod = Marshal.PtrToStructure<TCP_ESTATS_DATA_ROD_v0>(ptr);
            recv = (long)rod.DataBytesIn;
            sent = (long)rod.DataBytesOut;
            return true;
        }
        catch { return false; }
        finally { Marshal.FreeHGlobal(ptr); }
    }

    private static string ConnectionKey(Connection conn)
    {
        if (conn.IsIPv6)
        {
            string la = string.Concat(conn.Row6.LocalAddr.Select(b => b.ToString("X2")));
            string ra = string.Concat(conn.Row6.RemoteAddr.Select(b => b.ToString("X2")));
            return $"6:{la}:{conn.Row6.LocalScopeId}:{conn.Row6.LocalPort}:{ra}:{conn.Row6.RemoteScopeId}:{conn.Row6.RemotePort}";
        }
        return $"4:{conn.Row4.dwLocalAddr}:{conn.Row4.dwLocalPort}:{conn.Row4.dwRemoteAddr}:{conn.Row4.dwRemotePort}";
    }

    private string GetDisplayNameForPid(uint pid)
    {
        if (_processNameCache.TryGetValue(pid, out string? cached))
            return cached;

        try
        {
            var proc = Process.GetProcessById((int)pid);
            string name = proc.ProcessName;
            string display = FriendlyNames.TryGetValue(name, out string? f) ? f : ToTitleCase(name);
            _processNameCache[pid] = display;
            return display;
        }
        catch
        {
            string fallback = $"PID {pid}";
            _processNameCache[pid] = fallback;
            return fallback;
        }
    }

    private static string ToTitleCase(string s) =>
        string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s[1..];

    private string GetProcessFileNameForPid(uint pid)
    {
        if (_processFileCache.TryGetValue(pid, out string? cached))
            return cached;

        string name;
        try
        {
            var proc = Process.GetProcessById((int)pid);
            name = string.IsNullOrWhiteSpace(proc.ProcessName) ? "" : proc.ProcessName + ".exe";
        }
        catch
        {
            name = "";
        }
        _processFileCache[pid] = name;
        return name;
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= Timer_Tick;
        _timer.Dispose();
        _et.Dispose();
    }

    private sealed class Connection
    {
        public uint Pid;
        public bool IsIPv6;
        public MIB_TCPROW Row4;
        public MIB_TCP6ROW Row6;
        public string Key = "";
    }
}