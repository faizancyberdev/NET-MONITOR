using Microsoft.Win32;
using System.ComponentModel;

namespace NetMonitor;

public partial class Form1 : Form
{
    private readonly Settings _settings;
    private readonly NetworkMonitor _monitor;
    private readonly Label _title;
    private readonly Label _downLabel;
    private readonly Label _upLabel;
    private readonly Button _menuBtn;
    private readonly Panel _dragBar;
    private readonly ContextMenuStrip _widgetMenu;
    private readonly ToolStripMenuItem _autoStartItem;
    private readonly ToolStripMenuItem _dockItem;
    private readonly ToolStripMenuItem _lockItem;
    private readonly ToolStripMenuItem _widgetThemeMenu;
    private readonly ToolStripMenuItem _expandMenuItem;
    private AppTheme _theme = AppTheme.Dark;
    private bool _dragging;
    private Point _dragOffset;

    // ---- Expand / collapse ----
    private bool _isExpanded;
    private Point _preExpandLocation;
    private const int CollapsedWidth = 150;
    private const int CollapsedHeight = 78;
    private const int ExpandedWidth = 380;
    private const int ExpandedHeight = 500;
    private const int ProgramRowHeight = 44;

    private readonly IconButton _expandBtn;
    private readonly Label _pingLabel;
    private readonly Panel _headerPanel;
    private readonly Label _hdrProgram;
    private readonly Label _hdrDown;
    private readonly Label _hdrUp;
    private readonly FlowLayoutPanel _programPanel;
    private readonly IconButton _minimizeBtn;

    private readonly ProcessNetworkMonitor _procMonitor;
    private readonly LatencyMonitor _latencyMonitor;
    private List<ProgramSpeedInfo> _programSpeeds = new();
    private bool _sortBySpeed = true;
    private long? _lastPing;

private readonly TrayTooltipForm _trayTooltip;
        private readonly System.Windows.Forms.Timer _hoverWatch;
        private Point _trayHoverPos;
        private string _lastDown = "0 B/s";
        private string _lastUp = "0 B/s";

    public Form1()
    {
        InitializeComponent();
        _settings = Settings.Load();
        _theme = AppTheme.Resolve(_settings);
        _sortBySpeed = _settings.ProgramSortMode != "Alphabetical";

        Text = "Net Monitor";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Location = new Point(_settings.DockToTray ? 0 : _settings.WidgetX, _settings.DockToTray ? 0 : _settings.WidgetY);
        Size = new Size(CollapsedWidth, CollapsedHeight);
        TopMost = _settings.AlwaysOnTop;
        ShowInTaskbar = false;

        // ---- Live tray tooltip (refreshes while hovering) ----
        _trayTooltip = new TrayTooltipForm();
        _hoverWatch = new System.Windows.Forms.Timer { Interval = 250 };
        _hoverWatch.Tick += (s, e) => OnHoverWatchTick();
        notifyIcon.MouseMove += (s, e) => OnTrayHover();

        // ---- Top drag bar (title + buttons) ----
        _dragBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 24,
            Cursor = Cursors.Default
        };

        _menuBtn = new Button
        {
            Text = "\u22EF",
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.Silver,
            Cursor = Cursors.Hand,
            Size = new Size(22, 20),
            Dock = DockStyle.Right,
            TabStop = false,
            Tag = "WidgetMenu"
        };
        _menuBtn.FlatAppearance.BorderSize = 0;
        _menuBtn.Click += (s, e) => ShowWidgetMenu(_menuBtn);

        _expandBtn = new IconButton
        {
            Mode = IconButtonMode.Expand,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.Silver,
            Cursor = Cursors.Hand,
            Size = new Size(22, 20),
            Dock = DockStyle.Right,
            TabStop = false,
            Tag = "Expand"
        };
        _expandBtn.FlatAppearance.BorderSize = 0;
        _expandBtn.Click += (s, e) => ToggleExpand();

        _title = new Label
        {
            Text = "Net Monitor",
            ForeColor = Color.FromArgb(200, 200, 200),
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(6, 0, 0, 0)
        };

        _dragBar.Controls.Add(_title);
        _dragBar.Controls.Add(_expandBtn);
        _dragBar.Controls.Add(_menuBtn);
        _title.BringToFront();

        _dragBar.MouseDown += (s, e) => BeginDrag(e);
        _dragBar.MouseMove += (s, e) => DoDrag(e);
        _dragBar.MouseUp += (s, e) => EndDrag(e);
        _title.MouseDown += (s, e) => { BeginDrag(e); };
        _title.MouseMove += (s, e) => DoDrag(e);
        _title.DoubleClick += (s, e) => ToggleExpand();

        // ---- Speed labels ----
        _downLabel = new Label
        {
            ForeColor = _theme.DownColor,
            Font = new Font("Consolas", 12f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(8, 28),
            Text = "\u2193 0 B/s"
        };

        _upLabel = new Label
        {
            ForeColor = _theme.UpColor,
            Font = new Font("Consolas", 12f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(8, 52),
            Text = "\u2191 0 B/s"
        };

        // ---- Expanded-view controls ----
        _pingLabel = new Label
        {
            ForeColor = _theme.TextDim,
            Font = new Font("Consolas", 12f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(8, 88),
            Text = "Ping: -- ms",
            Visible = false
        };

        _headerPanel = new Panel
        {
            Location = new Point(0, 116),
            Size = new Size(ExpandedWidth, 42),
            Visible = false
        };
        _hdrProgram = new Label { Text = "Program", Location = new Point(8, 4), AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = _theme.TextDim, BackColor = Color.Transparent, Cursor = Cursors.Hand };
        _hdrDown = new Label { Text = "\u2193 Speed", Location = new Point(190, 4), AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = _theme.TextDim, BackColor = Color.Transparent, Cursor = Cursors.Hand };
        _hdrUp = new Label { Text = "\u2191 Speed", Location = new Point(278, 4), AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = _theme.TextDim, BackColor = Color.Transparent, Cursor = Cursors.Hand };
        _hdrProgram.Click += (s, e) => SetSort(false);
        _hdrDown.Click += (s, e) => SetSort(true);
        _hdrUp.Click += (s, e) => SetSort(true);
        _headerPanel.Controls.AddRange(new Control[] { _hdrProgram, _hdrDown, _hdrUp });

        _programPanel = new DoubleBufferedFlow
        {
            FlowDirection = FlowDirection.TopDown,
            AutoScroll = true,
            WrapContents = false,
            BackColor = Color.Transparent,
            Visible = false
        };

        _minimizeBtn = new IconButton
        {
            Mode = IconButtonMode.Restore,
            DisplayText = "Minimize",
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.Silver,
            Cursor = Cursors.Hand,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Size = new Size(140, 30),
            Visible = false,
            TabStop = false
        };
        _minimizeBtn.FlatAppearance.BorderSize = 0;
        _minimizeBtn.Click += (s, e) => ToggleExpand();

        Controls.Add(_dragBar);
        Controls.Add(_pingLabel);
        Controls.Add(_headerPanel);
        Controls.Add(_programPanel);
        Controls.Add(_minimizeBtn);
        Controls.Add(_downLabel);
        Controls.Add(_upLabel);

        Paint += (s, e) =>
        {
            using var p = new Pen(_theme.Border);
            e.Graphics.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        };

        // ---- Widget context menu ----
        _widgetMenu = new ContextMenuStrip();
        _autoStartItem = new ToolStripMenuItem("Start with Windows", null, (s, e) => ToggleAutoStart());
        _dockItem = new ToolStripMenuItem("Dock beside system tray", null, (s, e) => ToggleDock());
        _lockItem = new ToolStripMenuItem("Lock", null, (s, e) => ToggleLock());
        _expandMenuItem = new ToolStripMenuItem("Maximize", null, (s, e) => ToggleExpand());
        _widgetMenu.Items.Add("Settings...", null, (s, e) => OpenSettings());
        _widgetMenu.Items.Add(new ToolStripSeparator());
        _widgetThemeMenu = MakeThemeSubmenu();
        _widgetMenu.Items.Add(_widgetThemeMenu);
        _widgetMenu.Items.Add(new ToolStripSeparator());
        _widgetMenu.Items.Add(_autoStartItem);
        _widgetMenu.Items.Add(_dockItem);
        _widgetMenu.Items.Add(_lockItem);
        _widgetMenu.Items.Insert(7, _expandMenuItem);
        _widgetMenu.Items.Add("Hide widget", null, (s, e) => HideWidget());
        _widgetMenu.Items.Add(new ToolStripSeparator());
        _widgetMenu.Items.Add("Exit", null, (s, e) => ExitApp());
        ContextMenuStrip = _widgetMenu;
        _widgetMenu.Opening += (s, e) => RefreshChecks();

        // Add Maximize/Minimize to tray menu, before Exit (index 7).
        trayMenu.Items.Insert(7, _expandMenuItem);

        // ---- Monitors ----
        _monitor = new NetworkMonitor(_settings);
        _monitor.Tick += OnTick;

        _procMonitor = new ProcessNetworkMonitor(_settings);
        _procMonitor.Tick += OnProcessTick;

        _latencyMonitor = new LatencyMonitor(_settings);
        _latencyMonitor.Tick += OnLatencyTick;

        Shown += (s, e) =>
        {
            ApplyDock();
            _monitor.Start();
            ShowStartupHint();
        };

        Load += (s, e) =>
        {
            if (!_settings.ShowWidget) Hide();
        };

        FormClosed += (s, e) =>
        {
            SystemEvents.UserPreferenceChanged -= OnSystemThemeChanged;
        };

        ApplyCurrentTheme();
    }

    // ---------- Theme handling ----------

    private ToolStripMenuItem MakeThemeSubmenu()
    {
        var menu = new ToolStripMenuItem("Theme");
        menu.DropDownOpening += (s, e) => RefreshThemeMenu(menu);
        return menu;
    }

    private void RefreshThemeMenu(ToolStripMenuItem menu)
    {
        menu.DropDownItems.Clear();
        foreach (ThemeKind kind in Enum.GetValues<ThemeKind>())
        {
            var item = new ToolStripMenuItem(AppTheme.LabelFor(kind))
            {
                Checked = AppTheme.KindFromString(_settings.ThemeName) == kind,
                ForeColor = _theme.MenuText,
                BackColor = _theme.MenuBg
            };
            var k = kind;
            item.Click += (s, e) => SetTheme(k);
            item.SelectedChanged += (s, e) =>
            {
                if (s is ToolStripMenuItem m)
                    m.ForeColor = m.Selected ? _theme.MenuHoverText : _theme.MenuText;
            };
            menu.DropDownItems.Add(item);
        }
    }

    private void SetTheme(ThemeKind kind)
    {
        _settings.ThemeName = kind.ToString();
        _settings.Save();
        ApplyCurrentTheme();
        RefreshChecks();
    }

    private void ApplyCurrentTheme()
    {
        RegisterSystemThemeWatcher();
        _theme = AppTheme.Resolve(_settings);
        BackColor = _theme.Background;
        _dragBar.BackColor = _theme.Background;
        _title.ForeColor = _theme.TitleText;
        _menuBtn.BackColor = _theme.Background;
        _menuBtn.FlatAppearance.MouseOverBackColor = _theme.BackgroundAlt;
        _expandBtn.BackColor = _theme.Background;
        _expandBtn.FlatAppearance.MouseOverBackColor = _theme.BackgroundAlt;
        _downLabel.ForeColor = _theme.DownColor;
        _upLabel.ForeColor = _theme.UpColor;
        _pingLabel.ForeColor = _theme.TextDim;
        _minimizeBtn.BackColor = _theme.BackgroundAlt;
        _minimizeBtn.ForeColor = _theme.TextDim;
        _minimizeBtn.FlatAppearance.MouseOverBackColor = _theme.BackgroundAlt;
        _headerPanel.BackColor = Color.Transparent;
        foreach (Control c in _headerPanel.Controls)
        {
            if (c is Label lbl)
            {
                lbl.ForeColor = _theme.TextDim;
                lbl.BackColor = Color.Transparent;
            }
        }
        UpdateHeaderIndicators();
        _programPanel.BackColor = Color.Transparent;

        ThemeManager.ApplyToMenu(_widgetMenu, _theme);
        ThemeManager.ApplyToMenu(trayMenu, _theme);
        RefreshChecks();
        Invalidate();
    }

    private void OnSystemThemeChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.Color)
            BeginInvoke(() => ApplyCurrentTheme());
    }

    private void RegisterSystemThemeWatcher()
    {
        if (AppTheme.KindFromString(_settings.ThemeName) == ThemeKind.System)
            SystemEvents.UserPreferenceChanged += OnSystemThemeChanged;
        else
            SystemEvents.UserPreferenceChanged -= OnSystemThemeChanged;
    }

    // ---------- Menu helpers ----------

    private void RefreshChecks()
    {
        _autoStartItem.Checked = AutoStart.IsEnabled();
        _dockItem.Checked = _settings.DockToTray;
        _lockItem.Visible = !_settings.DockToTray;
        _lockItem.Text = _settings.LockedPosition ? "Unlock" : "Lock";
        _lockItem.Checked = _settings.LockedPosition;
        trayAutoStart.Checked = AutoStart.IsEnabled();
        _expandMenuItem.Text = _isExpanded ? "Minimize" : "Maximize";
    }

    private void ToggleAutoStart()
    {
        AutoStart.Apply(!AutoStart.IsEnabled());
        RefreshChecks();
    }

    private void ToggleDock()
    {
        _settings.DockToTray = !_settings.DockToTray;
        if (_settings.DockToTray)
        {
            _settings.LockedPosition = false;
            ApplyDock();
        }
        else
        {
            _settings.WidgetX = Location.X;
            _settings.WidgetY = Location.Y;
        }
        _settings.Save();
        RefreshChecks();
    }

    private void ToggleLock()
    {
        _settings.LockedPosition = !_settings.LockedPosition;
        if (_settings.LockedPosition)
        {
            _settings.WidgetX = Location.X;
            _settings.WidgetY = Location.Y;
        }
        _settings.Save();
        RefreshChecks();
    }

    private void ApplyDock()
    {
        if (!_settings.DockToTray) return;
        var wa = Screen.GetWorkingArea(this);
        Location = new Point(wa.Right - Width - 2, wa.Bottom - Height - 2);
    }

    private void ShowWidgetMenu(Control anchor)
    {
        HideTrayTooltip();
        RefreshChecks();
        _widgetMenu.CreateControl();
        _widgetMenu.PerformLayout();
        Size menuSize = _widgetMenu.PreferredSize;
        if (menuSize.Width <= 0 || menuSize.Height <= 0)
            menuSize = _widgetMenu.Size;

        var wa = Screen.GetWorkingArea(this);

        int x = Right - menuSize.Width - 2;
        if (x < wa.Left + 2) x = wa.Left + 2;

        int above = Top - menuSize.Height - 3;
        int below = anchor.PointToScreen(new Point(0, anchor.Height)).Y + 4;

        int y = above >= wa.Top + 2 ? above : below;
        if (y + menuSize.Height > wa.Bottom - 2)
            y = Math.Max(wa.Top + 2, wa.Bottom - menuSize.Height - 2);

        _widgetMenu.Show(new Point(x, y));
    }

    // ---------- Startup / hide hints ----------

    private void ShowStartupHint()
    {
        if (_settings.StartupHintShown) return;
        _settings.StartupHintShown = true;
        _settings.Save();
        notifyIcon.ShowBalloonTip(3000, "Net Monitor is running",
            "Right-click the icon for options, or click the \u22EF on the widget for a quick menu.",
            ToolTipIcon.Info);
    }

    private void ShowUnhideHint()
    {
        notifyIcon.ShowBalloonTip(2500, "Widget hidden",
            "Click the Net Monitor icon in the taskbar (near the clock) to bring it back.",
            ToolTipIcon.Info);
    }

    // ---------- Expand / collapse ----------

    private void ToggleExpand()
    {
        if (_isExpanded)
            Collapse();
        else
            Expand();
    }

    private void Expand()
    {
        _isExpanded = true;
        _preExpandLocation = Location;

        Size = new Size(ExpandedWidth, ExpandedHeight);

        if (_settings.DockToTray)
        {
            var wa = Screen.GetWorkingArea(this);
            Location = new Point(wa.Right - Width - 2, wa.Bottom - Height - 2);
        }

        _expandBtn.Mode = IconButtonMode.Restore;
        _pingLabel.Visible = true;
        _headerPanel.Visible = true;
        _programPanel.Visible = true;
        _minimizeBtn.Visible = true;

        ApplyExpandedFonts();
        UpdateExpandedLayout();
        UpdateHeaderIndicators();
        RenderProgramList();

        _procMonitor.Start();
        _latencyMonitor.Start();

        if (!_procMonitor.SpeedSourceAvailable && !_settings.AdminHintShown)
        {
            _settings.AdminHintShown = true;
            _settings.Save();
            notifyIcon.ShowBalloonTip(4000, "Net Monitor",
                "Per-app speeds need admin rights. Set 'Net Monitor.exe' \u2192 Properties \u2192 Compatibility \u2192 'Run this program as an administrator'.",
                ToolTipIcon.Info);
        }
    }

    private void Collapse()
    {
        _isExpanded = false;

        _pingLabel.Visible = false;
        _headerPanel.Visible = false;
        _programPanel.Visible = false;
        _minimizeBtn.Visible = false;

        _expandBtn.Mode = IconButtonMode.Expand;

        ApplyCollapsedFonts();

        Size = new Size(CollapsedWidth, CollapsedHeight);

        if (_settings.DockToTray)
        {
            ApplyDock();
        }
        else
        {
            Location = _preExpandLocation;
        }

        _procMonitor.Stop();
        _latencyMonitor.Stop();
    }

    private void ApplyExpandedFonts()
    {
        _dragBar.Height = 30;
        _title.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        _menuBtn.Font = new Font("Segoe UI", 14f);
        _menuBtn.Size = new Size(30, 24);
        _expandBtn.Size = new Size(30, 24);
        _dragBar.PerformLayout();
    }

    private void ApplyCollapsedFonts()
    {
        _dragBar.Height = 24;
        _title.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
        _menuBtn.Font = new Font("Segoe UI", 8f);
        _menuBtn.Size = new Size(22, 20);
        _expandBtn.Size = new Size(22, 20);
        _dragBar.PerformLayout();
    }

    private void UpdateExpandedLayout()
    {
        _downLabel.Location = new Point(8, 34);
        _upLabel.Location = new Point(8, 62);
        _pingLabel.Location = new Point(8, 92);

        _headerPanel.Location = new Point(0, 122);
        _headerPanel.Size = new Size(Width, 44);

        int listTop = 166;
        int btnSpace = 42;
        _programPanel.Location = new Point(0, listTop);
        _programPanel.Size = new Size(Width, Height - listTop - btnSpace);

        _minimizeBtn.Location = new Point((Width - 140) / 2, Height - 38);
        _minimizeBtn.Size = new Size(140, 32);
    }

    // ---------- Sort ----------

    private void SetSort(bool bySpeed)
    {
        _sortBySpeed = bySpeed;
        _settings.ProgramSortMode = bySpeed ? "Speed" : "Alphabetical";
        _settings.Save();
        UpdateHeaderIndicators();
        RenderProgramList();
    }

    private void UpdateHeaderIndicators()
    {
        _hdrProgram.Text = _sortBySpeed ? "Program" : "Program \u25B2";
        _hdrDown.Text = _sortBySpeed ? "\u2193 Speed \u25BC" : "\u2193 Speed";
        _hdrUp.Text = _sortBySpeed ? "\u2191 Speed \u25BC" : "\u2191 Speed";
        _hdrProgram.ForeColor = _sortBySpeed ? _theme.TextDim : _theme.Text;
        _hdrDown.ForeColor = _sortBySpeed ? _theme.DownColor : _theme.TextDim;
        _hdrUp.ForeColor = _sortBySpeed ? _theme.UpColor : _theme.TextDim;
    }

    // ---------- Speed updates ----------

    private void OnTick(NetworkSpeedInfo info)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            BeginInvoke(new Action<NetworkSpeedInfo>(OnTick), info);
            return;
        }

        var (down, up) = UnitHelper.Format(_settings.ShowBits, info.ReceivedBytesPerSec, info.SentBytesPerSec);
        _lastDown = down;
        _lastUp = up;
        _downLabel.Text = "\u2193 " + down;
        _upLabel.Text = "\u2191 " + up;

        if (_trayTooltip.Visible)
        {
            _trayTooltip.UpdateSpeeds(down, up);
            notifyIcon.Text = "";
        }
        else
        {
            notifyIcon.Text = $"Net Monitor\n\u2193 {down}   \u2191 {up}";
        }
    }

    private void OnProcessTick(List<ProgramSpeedInfo> speeds)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            BeginInvoke(new Action<List<ProgramSpeedInfo>>(OnProcessTick), speeds);
            return;
        }

        _programSpeeds = speeds;
        if (_isExpanded)
            RenderProgramList();
    }

    private void OnLatencyTick(long? ms)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            BeginInvoke(new Action<long?>(OnLatencyTick), ms);
            return;
        }

        _lastPing = ms;
        if (_isExpanded)
        {
            if (ms.HasValue)
            {
                _pingLabel.Text = $"Ping: {ms.Value} ms";
                _pingLabel.ForeColor = ms.Value < 30 ? Color.FromArgb(0, 200, 80) :
                                       ms.Value < 100 ? Color.FromArgb(220, 180, 0) :
                                       Color.FromArgb(220, 50, 50);
            }
            else
            {
                _pingLabel.Text = "Ping: -- ms";
                _pingLabel.ForeColor = _theme.TextDim;
            }
        }
    }

    // ---------- Program list rendering ----------

    private void RenderProgramList()
    {
        _programPanel.SuspendLayout();
        _programPanel.Controls.Clear();

        var sorted = _sortBySpeed
            ? _programSpeeds.OrderByDescending(p => p.TotalBytesPerSec).ToList()
            : _programSpeeds.OrderBy(p => p.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();

        if (sorted.Count == 0)
        {
            var empty = new Label
            {
                Text = "No active connections",
                ForeColor = _theme.TextDim,
                Font = new Font("Segoe UI", 10f, FontStyle.Italic),
                AutoSize = true,
                Padding = new Padding(8, 6, 0, 0),
                BackColor = Color.Transparent
            };
            _programPanel.Controls.Add(empty);
        }
        else
        {
            int idx = 0;
            foreach (var p in sorted)
            {
                var row = CreateProgramRow(p, idx);
                _programPanel.Controls.Add(row);
                idx++;
            }
        }

        _programPanel.ResumeLayout();
    }

    private Panel CreateProgramRow(ProgramSpeedInfo info, int index)
    {
        var bg = index % 2 == 0 ? _theme.BackgroundAlt : _theme.Background;

        var row = new RowPanel
        {
            Height = ProgramRowHeight,
            Width = _programPanel.ClientSize.Width - 20,
            BackColor = bg,
            BorderColor = _theme.Border
        };

        var nameLabel = new Label
        {
            Text = info.DisplayName,
            Location = new Point(10, 3),
            AutoSize = true,
            MaximumSize = new Size(178, 20),
            Font = new Font("Segoe UI", 10f),
            ForeColor = _theme.Text,
            BackColor = Color.Transparent
        };

        var subLabel = new Label
        {
            Text = string.IsNullOrEmpty(info.ProcessName) ? "\u2014" : info.ProcessName,
            Location = new Point(10, 28),
            AutoSize = true,
            Font = new Font("Segoe UI", 8f),
            ForeColor = _theme.TextDim,
            BackColor = Color.Transparent
        };

        var (downStr, upStr) = UnitHelper.Format(_settings.ShowBits, info.DownloadBytesPerSec, info.UploadBytesPerSec);

        int speedY = (ProgramRowHeight - 14) / 2;

        var downLabel = new Label
        {
            Text = downStr,
            Location = new Point(190, speedY),
            AutoSize = true,
            Font = new Font("Consolas", 10f, FontStyle.Bold),
            ForeColor = _theme.DownColor,
            BackColor = Color.Transparent
        };

        var upLabel = new Label
        {
            Text = upStr,
            Location = new Point(278, speedY),
            AutoSize = true,
            Font = new Font("Consolas", 10f, FontStyle.Bold),
            ForeColor = _theme.UpColor,
            BackColor = Color.Transparent
        };

        row.Controls.Add(nameLabel);
        row.Controls.Add(subLabel);
        row.Controls.Add(downLabel);
        row.Controls.Add(upLabel);

        return row;
    }

    // ---------- Dragging ----------

    private void BeginDrag(MouseEventArgs e)
    {
        if (_settings.DockToTray || _settings.LockedPosition) return;
        if (e.Button == MouseButtons.Left)
        {
            _dragging = true;
            _dragOffset = e.Location;
            _dragBar.Capture = true;
        }
    }

    private void DoDrag(MouseEventArgs e)
    {
        if (!_dragging) return;
        if (e.Button != MouseButtons.Left)
        {
            StopDrag();
            return;
        }
        var wa = Screen.GetWorkingArea(this);
        var x = Math.Clamp(Location.X + e.X - _dragOffset.X, wa.Left, wa.Right - Width);
        var y = Math.Clamp(Location.Y + e.Y - _dragOffset.Y, wa.Top, wa.Bottom - Height);
        Location = new Point(x, y);
    }

    private void EndDrag(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) StopDrag();
    }

    private void StopDrag()
    {
        if (!_dragging) return;
        _dragging = false;
        _dragBar.Capture = false;
        _settings.WidgetX = Location.X;
        _settings.WidgetY = Location.Y;
        _settings.Save();
    }

    // ---------- Actions ----------

    private void HideWidget()
    {
        Hide();
        _settings.ShowWidget = false;
        _settings.Save();
        ShowUnhideHint();
    }

    private void ToggleWidget()
    {
        if (Visible)
        {
            HideWidget();
        }
        else
        {
            Show();
            ApplyDock();
            _settings.ShowWidget = true;
            _settings.Save();
        }
    }

    private void OpenSettings()
    {
        using var f = new SettingsForm(_settings);
        f.Applied = ApplySettings;
        f.StartPosition = FormStartPosition.Manual;
        f.CreateControl();
        f.PerformLayout();

        var wa = Screen.GetWorkingArea(this);
        int x;
        if (Right + f.Width + 8 <= wa.Right)
            x = Right + 8;
        else if (Left - f.Width - 8 >= wa.Left)
            x = Left - f.Width - 8;
        else
            x = wa.Left + 4;
        int y = Math.Clamp(Top, wa.Top + 4, wa.Bottom - Math.Max(f.Height, 100) - 4);
        f.Location = new Point(x, y);

        f.ShowDialog(this);
    }

    private void ApplySettings()
    {
        if (_settings.DockToTray)
        {
            _settings.LockedPosition = false;
            _settings.Save();
        }
        TopMost = _settings.AlwaysOnTop;
        ApplyDock();
        RegisterSystemThemeWatcher();
        ApplyCurrentTheme();
        _monitor.Restart();
        _procMonitor.Restart();
        _latencyMonitor.Restart();
    }

    private void ExitApp()
    {
        _settings.ShowWidget = Visible;
        _settings.Save();
        SystemEvents.UserPreferenceChanged -= OnSystemThemeChanged;
        HideTrayTooltip();
        notifyIcon.Visible = false;
        _monitor.Dispose();
        _procMonitor.Dispose();
        _latencyMonitor.Dispose();
        Application.Exit();
    }

    // ---------- Live tray tooltip ----------

    private void OnTrayHover()
    {
        if (IsDisposed || _trayTooltip.IsDisposed) return;
        _trayHoverPos = Cursor.Position;

        if (!_trayTooltip.Visible)
        {
            _trayTooltip.SetTheme(_theme);
            _trayTooltip.UpdateSpeeds(_lastDown, _lastUp);
            _trayTooltip.Show();
            _hoverWatch.Start();
            notifyIcon.Text = "";
        }
        PositionTrayTooltip();
    }

    private void OnHoverWatchTick()
    {
        if (!_trayTooltip.Visible) return;
        var cur = Cursor.Position;
        if (Math.Abs(cur.X - _trayHoverPos.X) > 24 || Math.Abs(cur.Y - _trayHoverPos.Y) > 24)
            HideTrayTooltip();
    }

    private void PositionTrayTooltip()
    {
        if (_trayTooltip.Width < 60)
        {
            _trayTooltip.PerformLayout();
            if (_trayTooltip.Width < 60)
                _trayTooltip.ClientSize = _trayTooltip.GetPreferredSize(Size.Empty);
        }

        var cur = Cursor.Position;
        var wa = Screen.FromPoint(cur).WorkingArea;
        int w = _trayTooltip.Width, h = _trayTooltip.Height;

        int x = cur.X - w - 12;
        int y = cur.Y - h - 8;
        if (x < wa.Left + 4) x = cur.X + 16;
        if (y < wa.Top + 4) y = cur.Y + 16;

        x = Math.Max(wa.Left + 4, Math.Min(x, wa.Right - w - 4));
        y = Math.Max(wa.Top + 4, Math.Min(y, wa.Bottom - h - 4));
        _trayTooltip.Location = new Point(x, y);
    }

    private void HideTrayTooltip()
    {
        _hoverWatch.Stop();
        if (_trayTooltip.Visible)
            _trayTooltip.Hide();
        notifyIcon.Text = $"Net Monitor\n\u2193 {_lastDown}   \u2191 {_lastUp}";
    }

    // ---------- Utility ----------

    private sealed class DoubleBufferedFlow : FlowLayoutPanel
    {
        public DoubleBufferedFlow() { DoubleBuffered = true; }
    }

    private enum IconButtonMode
    {
        Expand,
        Restore
    }

    private sealed class RowPanel : Panel
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color BorderColor { get; set; } = Color.FromArgb(70, 70, 80);

        public RowPanel()
        {
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(BorderColor);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    private sealed class TrayTooltipForm : Form
    {
        private readonly FlowLayoutPanel _panel;
        private readonly Label _title;
        private readonly Label _down;
        private readonly Label _up;
        private Color _borderColor = Color.FromArgb(70, 70, 80);

        public TrayTooltipForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Color.FromArgb(28, 28, 36);
            DoubleBuffered = true;
            Padding = new Padding(7, 6, 7, 6);

            _panel = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };

            _title = new Label
            {
                Text = "Net Monitor",
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0),
                ForeColor = Color.FromArgb(200, 200, 200),
                BackColor = Color.Transparent
            };

            _down = new Label
            {
                Text = "\u2193 0 B/s",
                Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0),
                ForeColor = Color.FromArgb(0, 204, 255),
                BackColor = Color.Transparent
            };

            _up = new Label
            {
                Text = "\u2191 0 B/s",
                Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0),
                ForeColor = Color.FromArgb(255, 136, 0),
                BackColor = Color.Transparent
            };

            _panel.Controls.Add(_title);
            _panel.Controls.Add(_down);
            _panel.Controls.Add(_up);
            Controls.Add(_panel);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x00000080 | 0x00080000;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation => true;

        public void SetTheme(AppTheme t)
        {
            BackColor = t.MenuBg;
            _borderColor = t.Border;
            _title.ForeColor = t.MenuText;
            _down.ForeColor = t.DownColor;
            _up.ForeColor = t.UpColor;
            Invalidate();
        }

        public void UpdateSpeeds(string down, string up)
        {
            _down.Text = "\u2193 " + down;
            _up.Text = "\u2191 " + up;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(_borderColor);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    private sealed class IconButton : Button
    {
        private IconButtonMode _mode;
        private bool _hover;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IconButtonMode Mode
        {
            get => _mode;
            set { _mode = value; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string? DisplayText { get; set; }

        public IconButton()
        {
            FlatStyle = FlatStyle.Flat;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            var g = pevent.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            Color color = Enabled ? (_hover ? Color.White : ForeColor) : Color.FromArgb(110, 110, 110);
            using var pen = new Pen(color, 2.2f);
            pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
            pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
            using var brush = new SolidBrush(color);

            var f = Font ?? SystemFonts.DefaultFont;
            string? text = DisplayText;
            float textW = string.IsNullOrEmpty(text) ? 0 : g.MeasureString(text, f).Width;
            float arrowW = 14;
            float total = arrowW + (string.IsNullOrEmpty(text) ? 0 : 7 + textW);
            float x0 = (ClientSize.Width - total) / 2;
            int cx = (int)(x0 + arrowW / 2);
            int cy = ClientSize.Height / 2;

            DrawPair(g, pen, brush, color, cx, cy, _mode);

            if (!string.IsNullOrEmpty(text))
            {
                float y = (ClientSize.Height - g.MeasureString(text, f).Height) / 2 - 1;
                g.DrawString(text, f, brush, x0 + arrowW + 7, y);
            }
        }

        private static void DrawPair(Graphics g, Pen pen, SolidBrush brush, Color color, int cx, int cy, IconButtonMode mode)
        {
            const int tip = 6;
            const int sh = 1;
            bool expand = mode == IconButtonMode.Expand;
            DrawArrowTo(g, pen, brush, color,
                new Point(cx + (expand ? -sh : -tip), cy),
                new Point(cx + (expand ? -tip : -sh), cy));
            DrawArrowTo(g, pen, brush, color,
                new Point(cx + (expand ? sh : tip), cy),
                new Point(cx + (expand ? tip : sh), cy));
        }

        private static void DrawArrowTo(Graphics g, Pen pen, SolidBrush brush, Color color,
            Point from, Point to)
        {
            g.DrawLine(pen, from, to);
            float dx = to.X - from.X;
            float dy = to.Y - from.Y;
            float len = MathF.Sqrt(dx * dx + dy * dy);
            if (len < 0.5f) return;
            float ux = dx / len;
            float uy = dy / len;
            const float hl = 4.6f;
            const float hh = 2.6f;
            using var head = new System.Drawing.Drawing2D.GraphicsPath();
            head.AddPolygon(new[]
            {
                to,
                new PointF(to.X - ux * hl - uy * hh, to.Y - uy * hl + ux * hh),
                new PointF(to.X - ux * hl + uy * hh, to.Y - uy * hl - ux * hh)
            });
            g.FillPath(brush, head);
        }
    }
}