using Microsoft.Win32;

namespace NetMonitor;

public enum ThemeKind { System, Dark, Light, Purple }

public sealed class AppTheme
{
    public required string Name { get; init; }
    public required bool IsDark { get; init; }
    public required Color Background { get; init; }
    public required Color BackgroundAlt { get; init; }
    public required Color Border { get; init; }
    public required Color TitleText { get; init; }
    public required Color Text { get; init; }
    public required Color TextDim { get; init; }
    public required Color Accent { get; init; }
    public required Color DownColor { get; init; }
    public required Color UpColor { get; init; }
    public required Color MenuBg { get; init; }
    public required Color MenuText { get; init; }
    public required Color MenuHoverBg { get; init; }
    public required Color MenuHoverText { get; init; }
    public required Color MenuSeparator { get; init; }

    public static AppTheme Dark { get; } = new AppTheme
    {
        Name = "Dark",
        IsDark = true,
        Background = Color.FromArgb(28, 28, 36),
        BackgroundAlt = Color.FromArgb(38, 38, 47),
        Border = Color.FromArgb(70, 70, 80),
        TitleText = Color.FromArgb(200, 200, 200),
        Text = Color.FromArgb(232, 232, 232),
        TextDim = Color.FromArgb(160, 160, 160),
        Accent = Color.FromArgb(46, 124, 246),
        DownColor = Color.FromArgb(0, 204, 255),
        UpColor = Color.FromArgb(255, 136, 0),
        MenuBg = Color.FromArgb(32, 32, 42),
        MenuText = Color.FromArgb(216, 216, 216),
        MenuHoverBg = Color.FromArgb(51, 51, 74),
        MenuHoverText = Color.White,
        MenuSeparator = Color.FromArgb(58, 58, 68)
    };

    public static AppTheme Light { get; } = new AppTheme
    {
        Name = "Light",
        IsDark = false,
        Background = Color.FromArgb(244, 245, 247),
        BackgroundAlt = Color.White,
        Border = Color.FromArgb(208, 211, 217),
        TitleText = Color.FromArgb(58, 63, 74),
        Text = Color.FromArgb(31, 36, 48),
        TextDim = Color.FromArgb(107, 114, 128),
        Accent = Color.FromArgb(46, 124, 246),
        DownColor = Color.FromArgb(0, 120, 212),
        UpColor = Color.FromArgb(232, 95, 0),
        MenuBg = Color.White,
        MenuText = Color.FromArgb(31, 36, 48),
        MenuHoverBg = Color.FromArgb(232, 240, 254),
        MenuHoverText = Color.FromArgb(24, 32, 48),
        MenuSeparator = Color.FromArgb(229, 231, 235)
    };

    public static AppTheme Purple { get; } = new AppTheme
    {
        Name = "Purple",
        IsDark = true,
        Background = Color.FromArgb(23, 18, 35),
        BackgroundAlt = Color.FromArgb(34, 26, 53),
        Border = Color.FromArgb(58, 46, 92),
        TitleText = Color.FromArgb(207, 195, 232),
        Text = Color.FromArgb(234, 227, 247),
        TextDim = Color.FromArgb(169, 156, 201),
        Accent = Color.FromArgb(155, 107, 255),
        DownColor = Color.FromArgb(71, 202, 255),
        UpColor = Color.FromArgb(255, 205, 66),
        MenuBg = Color.FromArgb(29, 21, 48),
        MenuText = Color.FromArgb(216, 204, 240),
        MenuHoverBg = Color.FromArgb(59, 44, 94),
        MenuHoverText = Color.White,
        MenuSeparator = Color.FromArgb(51, 38, 85)
    };

    public static string LabelFor(ThemeKind kind) => kind switch
    {
        ThemeKind.System => "Follow System",
        ThemeKind.Light => "Light",
        ThemeKind.Purple => "Dark Purple",
        _ => "Dark"
    };

    public static ThemeKind KindFromString(string? name) => name switch
    {
        "System" or "Follow System" => ThemeKind.System,
        "Light" => ThemeKind.Light,
        "Purple" or "Dark Purple" => ThemeKind.Purple,
        _ => ThemeKind.Dark
    };

    public static ThemeKind ResolveSystemKind()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var v = key?.GetValue("AppsUseLightTheme");
            if (v is int light && light == 1) return ThemeKind.Light;
        }
        catch
        {
            // Fall through to dark.
        }
        return ThemeKind.Dark;
    }

    public static AppTheme Resolve(ThemeKind kind)
    {
        if (kind == ThemeKind.System) kind = ResolveSystemKind();
        return kind switch
        {
            ThemeKind.Light => Light,
            ThemeKind.Purple => Purple,
            _ => Dark
        };
    }

    public static AppTheme Resolve(Settings s) => Resolve(KindFromString(s.ThemeName));
}

public static class ThemeManager
{
    public static void ApplyToMenu(ToolStrip menu, AppTheme t)
    {
        menu.Renderer = new ThemeRenderer(t);
        menu.ForeColor = t.MenuText;
        ApplyDropDownItems(menu.Items, t);
    }

    private static void ApplyDropDownItems(ToolStripItemCollection items, AppTheme t)
    {
        foreach (ToolStripItem item in items)
        {
            item.ForeColor = t.MenuText;
            if (item is ToolStripMenuItem mi)
            {
                mi.BackColor = t.MenuBg;
                mi.SelectedChanged += (s, e) =>
                {
                    if (s is ToolStripMenuItem m)
                    {
                        m.ForeColor = m.Selected ? t.MenuHoverText : t.MenuText;
                    }
                };
                ApplyDropDownItems(mi.DropDownItems, t);
            }
            else if (item is ToolStripSeparator sep)
            {
                sep.BackColor = t.MenuBg;
            }
        }
    }

    public static void ApplyToForm(Form form, AppTheme t)
    {
        form.BackColor = t.Background;
        form.ForeColor = t.Text;
        foreach (Control c in form.Controls)
        {
            ApplyToControl(c, t);
        }
    }

    private static void ApplyToControl(Control c, AppTheme t)
    {
        switch (c)
        {
            case GroupBox gb:
                gb.ForeColor = t.TextDim;
                gb.BackColor = c.Parent?.BackColor ?? t.Background;
                break;
            case TextBox tb:
                tb.BackColor = t.BackgroundAlt;
                tb.ForeColor = t.Text;
                tb.BorderStyle = BorderStyle.FixedSingle;
                break;
            case NumericUpDown nud:
                nud.BackColor = t.BackgroundAlt;
                nud.ForeColor = t.Text;
                break;
            case ComboBox cb:
                cb.BackColor = t.BackgroundAlt;
                cb.ForeColor = t.Text;
                break;
            case CheckBox chk:
                chk.ForeColor = t.Text;
                chk.BackColor = Color.Transparent;
                break;
            case Label lbl:
                lbl.ForeColor = t.TextDim;
                lbl.BackColor = Color.Transparent;
                break;
            case Button btn when btn.Tag as string == "Primary":
                btn.BackColor = t.Accent;
                btn.ForeColor = Color.White;
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = ControlPaint.Light(t.Accent);
                break;
            case Button btn when btn.Tag as string == "Ghost":
                btn.BackColor = Color.Transparent;
                btn.ForeColor = t.Text;
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderColor = t.Border;
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = t.BackgroundAlt;
                break;
            case Button btn:
                btn.BackColor = t.BackgroundAlt;
                btn.ForeColor = t.Text;
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = t.BackgroundAlt;
                break;
            case TableLayoutPanel:
            case FlowLayoutPanel:
            case Panel:
                c.BackColor = Color.Transparent;
                break;
        }

        foreach (Control child in c.Controls)
        {
            ApplyToControl(child, t);
        }
    }

    private sealed class ThemeRenderer : ToolStripProfessionalRenderer
    {
        public ThemeRenderer(AppTheme t) : base(new ThemeColorTable(t)) { }
    }

    private sealed class ThemeColorTable : ProfessionalColorTable
    {
        private readonly AppTheme _t;
        public ThemeColorTable(AppTheme t) { _t = t; }

        public override Color ToolStripDropDownBackground => _t.MenuBg;
        public override Color MenuItemSelected => _t.MenuHoverBg;
        public override Color MenuItemSelectedGradientBegin => _t.MenuHoverBg;
        public override Color MenuItemSelectedGradientEnd => _t.MenuHoverBg;
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemPressedGradientBegin => _t.MenuHoverBg;
        public override Color MenuItemPressedGradientEnd => _t.MenuHoverBg;
        public override Color SeparatorDark => _t.MenuSeparator;
        public override Color SeparatorLight => _t.MenuBg;
        public override Color ImageMarginGradientBegin => _t.MenuBg;
        public override Color ImageMarginGradientMiddle => _t.MenuBg;
        public override Color ImageMarginGradientEnd => _t.MenuBg;
        public override Color CheckBackground => _t.MenuHoverBg;
        public override Color CheckSelectedBackground => _t.MenuHoverBg;
        public override Color CheckPressedBackground => _t.MenuHoverBg;
    }
}