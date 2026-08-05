using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

// ---------------------------------------------------------------------------
//  GAME SETTINGS - edit these to rebrand or retune the window
// ---------------------------------------------------------------------------
static class Config
{
    // The window title. Change it here, or from the in-game Settings screen.
    public const string DefaultTitle = "TEXT QUEST";

    // How much of the screen the window fills when it is not maximized.
    // 0.75 = 75% of the monitor's usable area. Changeable in Settings.
    public static double ScreenFraction = 0.75;

    public const string FontFamily = "Consolas";

    public static readonly Color Background = Color.FromArgb(14, 16, 20);
    public static readonly Color Foreground = Color.FromArgb(205, 215, 205);
    public static readonly Color Accent     = Color.FromArgb(120, 225, 145);
    public static readonly Color Dim        = Color.FromArgb(105, 115, 110);
}
// ---------------------------------------------------------------------------

/// <summary>
/// The window itself: handles screen scaling and swaps between game screens.
/// Screens live in MainMenu.cs and Screens.cs.
/// </summary>
class GameWindow : Form
{
    // Font size that looks right when the window is this tall. Text is scaled
    // from this ratio so the contents grow/shrink with the window.
    const float BaseFontPt = 11f;
    const float BaseHeightPx = 700f;

    Panel host;
    GameScreen current;
    FormWindowState lastState = FormWindowState.Normal;

    // Resize events fire while the form is still being built (setting
    // MinimumSize, Font, etc. all resize it). Ignore them until we're ready.
    bool ready;

    public GameWindow()
    {
        Text = Config.DefaultTitle;
        StartPosition = FormStartPosition.Manual;
        // We scale the font ourselves, so turn off WinForms' own font autoscaling
        // - otherwise the two fight each other and the window creeps in size.
        AutoScaleMode = AutoScaleMode.None;
        MinimumSize = new Size(520, 380);
        Font = new Font(Config.FontFamily, BaseFontPt);
        BackColor = Config.Background;
        ForeColor = Config.Foreground;
        KeyPreview = true;
        DoubleBuffered = true;

        host = new Panel();
        host.Dock = DockStyle.Fill;
        host.BackColor = Config.Background;
        Controls.Add(host);

        // Refit when the monitor setup or resolution changes.
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

        ready = true;
        FitToScreen();
        ScaleFont();
        ShowScreen(new MainMenuScreen(this));
        lastState = WindowState;
    }

    // --- screen management --------------------------------------------------

    public void ShowScreen(GameScreen screen)
    {
        GameScreen old = current;
        current = screen;

        host.Controls.Add(screen);
        screen.BringToFront();
        screen.OnShown();

        if (old != null)
        {
            host.Controls.Remove(old);
            old.Dispose();
        }
    }

    public void ShowMainMenu()
    {
        ShowScreen(new MainMenuScreen(this));
    }

    public void SetTitle(string title)
    {
        Text = string.IsNullOrEmpty(title) ? " " : title;
    }

    /// <summary>Screens get first look at keys, whatever currently has focus.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (current != null && current.HandleKey(keyData))
            return true;
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // --- screen scaling -----------------------------------------------------

    /// <summary>
    /// Sizes the window to a fraction of the current monitor's working area
    /// (the screen minus the taskbar) and centers it there.
    /// </summary>
    public void FitToScreen()
    {
        Rectangle work = Screen.FromRectangle(Bounds).WorkingArea;
        int w = (int)(work.Width * Config.ScreenFraction);
        int h = (int)(work.Height * Config.ScreenFraction);

        w = Math.Max(w, MinimumSize.Width);
        h = Math.Max(h, MinimumSize.Height);

        Bounds = new Rectangle(
            work.X + (work.Width - w) / 2,
            work.Y + (work.Height - h) / 2,
            w, h);
    }

    void OnDisplaySettingsChanged(object sender, EventArgs e)
    {
        if (WindowState == FormWindowState.Normal)
            FitToScreen();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (!ready) return;

        // Coming back from minimized or maximized: re-fit to whichever monitor
        // the window is on now, so it is always proportional to that screen.
        if (WindowState == FormWindowState.Normal && lastState != FormWindowState.Normal)
            FitToScreen();

        if (WindowState != FormWindowState.Minimized)
            ScaleFont();

        lastState = WindowState;
    }

    /// <summary>Scales all text with the window height so contents scale too.</summary>
    void ScaleFont()
    {
        float pt = BaseFontPt * (ClientSize.Height / BaseHeightPx);
        pt = Math.Max(9f, Math.Min(20f, pt));
        if (Math.Abs(pt - Font.SizeInPoints) > 0.25f)
            Font = new Font(Config.FontFamily, pt);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        base.OnFormClosed(e);
    }

    // --- entry point --------------------------------------------------------

    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main()
    {
        // Crisp text and correct sizes on high-DPI displays.
        if (Environment.OSVersion.Version.Major >= 6)
        {
            try { SetProcessDPIAware(); }
            catch (EntryPointNotFoundException) { }
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // Never fail silently - if something goes wrong, say so on screen.
        try
        {
            Application.Run(new GameWindow());
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.ToString(), "TEXT QUEST failed to start",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
