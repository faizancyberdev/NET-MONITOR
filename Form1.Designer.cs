namespace NetMonitor;

partial class Form1
{
    private System.ComponentModel.IContainer components = null;
    private NotifyIcon notifyIcon;
    private ContextMenuStrip trayMenu;
    private ToolStripMenuItem trayAutoStart;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        notifyIcon = new NotifyIcon(components);
        trayMenu = new ContextMenuStrip(components);
        trayAutoStart = new ToolStripMenuItem();

        trayAutoStart.Text = "Start with Windows";
        trayAutoStart.Click += (s, e) => ToggleAutoStart();

        trayMenu.Items.Add("Show / Hide Widget", null, (s, e) => ToggleWidget());
        trayMenu.Items.Add("Settings...", null, (s, e) => OpenSettings());
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add(MakeThemeSubmenu());
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add(trayAutoStart);
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("Exit", null, (s, e) => ExitApp());
        trayMenu.Opening += (s, e) => { RefreshChecks(); HideTrayTooltip(); };

        notifyIcon.Text = "Net Monitor";
        notifyIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        notifyIcon.ContextMenuStrip = trayMenu;
        notifyIcon.DoubleClick += (s, e) => ToggleWidget();
        notifyIcon.Visible = true;
    }
}