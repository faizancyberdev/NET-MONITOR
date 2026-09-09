namespace NetMonitor;

public class SettingsForm : Form
{
    private readonly Settings _settings;
    private ComboBox cmbTheme = null!;
    private NumericUpDown numInterval = null!;
    private CheckBox chkBits = null!;
    private CheckBox chkOnTop = null!;
    private CheckBox chkAutoStart = null!;
    private CheckBox chkDock = null!;
    private AppTheme _previewTheme = AppTheme.Dark;

    public Action? Applied;

    public SettingsForm(Settings settings)
    {
        _settings = settings;
        _previewTheme = AppTheme.Resolve(_settings);

        Text = "Net Monitor \u2014 Settings";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(420, 0);
        Font = new Font("Segoe UI", 9f);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 12, 14, 12),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            RowCount = 4
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        root.Controls.Add(MakeThemeBox(), 0, 0);
        root.Controls.Add(MakeDisplayBox(), 0, 1);
        root.Controls.Add(MakeBehaviorBox(), 0, 2);
        root.Controls.Add(MakeButtonRow(), 0, 3);

        Controls.Add(root);
        CancelButton = FindCancel();

        LoadIntoControls(_settings);
        ApplyPreviewTheme();
    }

    // ---------- Builders ----------

    private GroupBox MakeThemeBox()
    {
        var box = MakeBox("Theme");
        var flow = MakeInnerFlow();

        cmbTheme = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Margin = new Padding(0, 6, 0, 2) };
        foreach (ThemeKind kind in Enum.GetValues<ThemeKind>())
        {
            cmbTheme.Items.Add(AppTheme.LabelFor(kind));
        }
        cmbTheme.SelectedIndexChanged += (s, e) => { _previewTheme = AppTheme.Resolve(SelectedKind()); ApplyPreviewTheme(); };
        flow.Controls.Add(cmbTheme);
        flow.Controls.Add(new Label
        {
            Text = "Pick \"Follow System\" to match your Windows light/dark setting automatically.",
            AutoSize = true,
            MaximumSize = new Size(320, 0),
            Margin = new Padding(0, 0, 0, 2)
        });
        box.Controls.Add(flow);
        return box;
    }

    private GroupBox MakeDisplayBox()
    {
        var box = MakeBox("Display");
        var flow = MakeInnerFlow();

        var intervalRow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 2, 0, 4)
        };
        intervalRow.Controls.Add(new Label { Text = "Update interval:", AutoSize = true, Margin = new Padding(0, 4, 6, 0) });
        numInterval = new NumericUpDown { Minimum = 200, Maximum = 5000, Increment = 100 };
        intervalRow.Controls.Add(numInterval);
        flow.Controls.Add(intervalRow);

        chkBits = new CheckBox { Text = "Show speed in bits (bps)", AutoSize = true, Margin = new Padding(0, 0, 0, 2) };
        flow.Controls.Add(chkBits);
        box.Controls.Add(flow);
        return box;
    }

    private GroupBox MakeBehaviorBox()
    {
        var box = MakeBox("Behavior");
        var flow = MakeInnerFlow();

        chkAutoStart = new CheckBox { Text = "Start Net Monitor with Windows", AutoSize = true };
        chkOnTop = new CheckBox { Text = "Keep widget always on top", AutoSize = true };
        chkDock = new CheckBox { Text = "Dock widget beside the system tray", AutoSize = true };

        flow.Controls.Add(chkAutoStart);
        flow.Controls.Add(chkOnTop);
        flow.Controls.Add(chkDock);
        box.Controls.Add(flow);
        return box;
    }

    private Control MakeButtonRow()
    {
        var row = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 12, 0, 0)
        };

        var btnCancel = new Button { Text = "Cancel", Width = 90, DialogResult = DialogResult.Cancel, Tag = "Ghost", FlatStyle = FlatStyle.Flat };
        btnCancel.Name = "btnCancel";
        var btnReset = new Button { Text = "Reset", Width = 90, Tag = "Ghost", FlatStyle = FlatStyle.Flat };
        btnReset.Click += (s, e) => ResetToDefaults();
        var btnApply = new Button { Text = "Apply", Width = 90, Tag = "Primary", FlatStyle = FlatStyle.Flat };
        btnApply.Click += (s, e) => SaveSettings();

        row.Controls.Add(btnCancel);
        row.Controls.Add(btnReset);
        row.Controls.Add(btnApply);
        return row;
    }

    private Button FindCancel() => (Button)Controls.Find("btnCancel", true).Single();

    private GroupBox MakeBox(string title)
    {
        return new GroupBox
        {
            Text = title,
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, 8),
            ForeColor = Color.FromArgb(60, 60, 60)
        };
    }

    private FlowLayoutPanel MakeInnerFlow()
    {
        return new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(12, 8, 12, 10)
        };
    }

    // ---------- Values ----------

    private ThemeKind SelectedKind() => AppTheme.KindFromString(cmbTheme.SelectedItem?.ToString() ?? "Dark");

    private void LoadIntoControls(Settings s)
    {
        for (int i = 0; i < cmbTheme.Items.Count; i++)
        {
            if (cmbTheme.Items[i]!.ToString()! == AppTheme.LabelFor(AppTheme.KindFromString(s.ThemeName)))
            {
                cmbTheme.SelectedIndex = i;
                break;
            }
        }

        chkAutoStart.Checked = AutoStart.IsEnabled();
        chkOnTop.Checked = s.AlwaysOnTop;
        chkDock.Checked = s.DockToTray;
        numInterval.Value = Math.Clamp(s.UpdateIntervalMs, 200, 5000);
        chkBits.Checked = s.ShowBits;
    }

    private void ApplyPreviewTheme()
    {
        _previewTheme = AppTheme.Resolve(SelectedKind());
        ThemeManager.ApplyToForm(this, _previewTheme);
        Invalidate(true);
    }

    private void ResetToDefaults()
    {
        var res = MessageBox.Show("Reset all settings to their defaults?\n(this also stops auto-start with Windows)",
            "Reset settings", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (res != DialogResult.Yes) return;

        AutoStart.Apply(false);
        _settings.ResetToDefaults();
        _settings.Save();
        LoadIntoControls(_settings);
        ApplyPreviewTheme();
        Applied?.Invoke();
    }

    private void SaveSettings()
    {
        _settings.ThemeName = SelectedKind().ToString();
        _settings.UpdateIntervalMs = (int)numInterval.Value;
        _settings.ShowBits = chkBits.Checked;
        _settings.AlwaysOnTop = chkOnTop.Checked;
        _settings.DockToTray = chkDock.Checked;
        _settings.Save();
        AutoStart.Apply(chkAutoStart.Checked);
        Applied?.Invoke();
    }
}