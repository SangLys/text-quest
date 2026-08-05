using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

/// <summary>Base class for everything the window can display.</summary>
abstract class GameScreen : Panel
{
    protected readonly GameWindow Shell;

    protected GameScreen(GameWindow shell)
    {
        Shell = shell;
        Dock = DockStyle.Fill;
        BackColor = Config.Background;
        ForeColor = Config.Foreground;
    }

    /// <summary>Called once the screen is on the window. Set focus here.</summary>
    public virtual void OnShown() { }

    /// <summary>Return true to swallow the key. Runs before any control sees it.</summary>
    public virtual bool HandleKey(Keys key) { return false; }

    /// <summary>Vertical stack, centred in the screen, that grows with the window.</summary>
    protected FlowLayoutPanel CenteredStack()
    {
        var outer = new TableLayoutPanel();
        outer.Dock = DockStyle.Fill;
        outer.BackColor = Config.Background;
        outer.ColumnCount = 1;
        outer.RowCount = 3;
        outer.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
        outer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        outer.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
        outer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var stack = new FlowLayoutPanel();
        stack.FlowDirection = FlowDirection.TopDown;
        stack.AutoSize = true;
        stack.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        stack.WrapContents = false;
        stack.BackColor = Config.Background;
        stack.Anchor = AnchorStyles.None; // centres inside the middle row

        outer.Controls.Add(stack, 0, 1);
        Controls.Add(outer);
        return stack;
    }

    protected static Label Line(string text, Color color)
    {
        var lbl = new Label();
        lbl.Text = text;
        lbl.ForeColor = color;
        lbl.AutoSize = true;
        lbl.Margin = new Padding(0, 2, 0, 2);
        return lbl;
    }
}

/// <summary>One selectable line of the menu.</summary>
class MenuItem
{
    public string Label;
    public readonly Action Activate;

    public MenuItem(string label, Action activate)
    {
        Label = label;
        Activate = activate;
    }
}

/// <summary>
/// A keyboard/mouse driven list of menu lines. The selected line is marked
/// with "> " and drawn in the accent colour.
/// </summary>
class MenuList : FlowLayoutPanel
{
    readonly List<MenuItem> items = new List<MenuItem>();
    readonly List<Label> labels = new List<Label>();
    int selected;

    public MenuList()
    {
        FlowDirection = FlowDirection.TopDown;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        WrapContents = false;
        BackColor = Config.Background;
    }

    public void Add(MenuItem item)
    {
        int index = items.Count;
        items.Add(item);

        var lbl = new Label();
        lbl.AutoSize = true;
        lbl.Margin = new Padding(0, 6, 0, 6);
        lbl.Cursor = Cursors.Hand;
        lbl.MouseEnter += delegate { Select(index); };
        lbl.Click += delegate { Select(index); Activate(); };

        labels.Add(lbl);
        Controls.Add(lbl);
        Repaint();
    }

    public void Clear()
    {
        items.Clear();
        labels.Clear();
        Controls.Clear();
        selected = 0;
    }

    /// <summary>Retitle an entry in place (used for toggle-style settings).</summary>
    public void SetLabel(int index, string label)
    {
        if (index < 0 || index >= items.Count) return;
        items[index].Label = label;
        Repaint();
    }

    /// <summary>Raised when the highlighted entry changes, for live detail panes.</summary>
    public event EventHandler SelectionChanged;

    public int SelectedIndex { get { return selected; } }

    public void Select(int index)
    {
        if (items.Count == 0) return;
        selected = (index + items.Count) % items.Count;
        Repaint();
        if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
    }

    public void MoveBy(int delta)
    {
        Select(selected + delta);
    }

    public void Activate()
    {
        if (selected >= 0 && selected < items.Count)
            items[selected].Activate();
    }

    /// <summary>Number keys 1-9 jump straight to an entry.</summary>
    public bool ActivateByNumber(int oneBased)
    {
        if (oneBased < 1 || oneBased > items.Count) return false;
        Select(oneBased - 1);
        Activate();
        return true;
    }

    void Repaint()
    {
        for (int i = 0; i < labels.Count; i++)
        {
            bool on = i == selected;
            labels[i].Text = (on ? "> " : "  ") + (i + 1) + ". " + items[i].Label;
            labels[i].ForeColor = on ? Config.Accent : Config.Foreground;
        }
    }
}

class MainMenuScreen : GameScreen
{
    MenuList menu;

    public MainMenuScreen(GameWindow shell) : base(shell)
    {
        var stack = CenteredStack();

        var banner = Line(
            "+==========================================+\n" +
            "|                                          |\n" +
            "|            T E X T   Q U E S T           |\n" +
            "|                                          |\n" +
            "+==========================================+",
            Config.Accent);
        banner.Margin = new Padding(0, 0, 0, 28);
        stack.Controls.Add(banner);

        menu = new MenuList();
        menu.Add(new MenuItem("START GAME", StartGame));
        menu.Add(new MenuItem("LOAD GAME", LoadGame));
        menu.Add(new MenuItem("SETTINGS", OpenSettings));
        menu.Add(new MenuItem("EXIT", Exit));
        stack.Controls.Add(menu);

        var hint = Line("\nArrow keys or 1-4 to choose, Enter to confirm", Config.Dim);
        hint.Margin = new Padding(0, 24, 0, 0);
        stack.Controls.Add(hint);
    }

    public override bool HandleKey(Keys key)
    {
        switch (key)
        {
            case Keys.Up:
            case Keys.W:
                menu.MoveBy(-1);
                return true;
            case Keys.Down:
            case Keys.S:
                menu.MoveBy(1);
                return true;
            case Keys.Enter:
            case Keys.Space:
                menu.Activate();
                return true;
            case Keys.Escape:
                Exit();
                return true;
        }

        if (key >= Keys.D1 && key <= Keys.D9)
            return menu.ActivateByNumber(key - Keys.D0);
        if (key >= Keys.NumPad1 && key <= Keys.NumPad9)
            return menu.ActivateByNumber(key - Keys.NumPad0);

        return false;
    }

    void StartGame()    { Shell.ShowScreen(new NameScreen(Shell)); }
    void LoadGame()     { Shell.ShowScreen(new LoadGameScreen(Shell)); }
    void OpenSettings() { Shell.ShowScreen(new SettingsScreen(Shell)); }

    void Exit()
    {
        var answer = MessageBox.Show("Leave the game?", "EXIT",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer == DialogResult.Yes)
            Application.Exit();
    }
}
