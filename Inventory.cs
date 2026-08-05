using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

/// <summary>
/// The equipment screen. It is an overlay rather than a screen of its own so
/// the game underneath keeps its state while you rummage.
/// </summary>
class InventoryPanel : Panel
{
    readonly Character hero;
    readonly List<Item> listed = new List<Item>();

    MenuList menu;
    Label worn;
    Label detail;
    Label log;

    /// <summary>Raised whenever gear changed, so the sidebar can redraw.</summary>
    public event EventHandler Changed;
    public event EventHandler Closed;

    public InventoryPanel(Character hero)
    {
        this.hero = hero;

        Dock = DockStyle.Fill;
        BackColor = Config.Background;
        Padding = new Padding(24);

        var columns = new TableLayoutPanel();
        columns.Dock = DockStyle.Fill;
        columns.BackColor = Config.Background;
        columns.ColumnCount = 2;
        columns.RowCount = 2;
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        columns.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        columns.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var heading = new Label();
        heading.Text = "-- INVENTORY --   Enter equips or removes, Esc closes";
        heading.ForeColor = Config.Accent;
        heading.AutoSize = true;
        heading.Margin = new Padding(0, 0, 0, 18);
        columns.Controls.Add(heading, 0, 0);
        columns.SetColumnSpan(heading, 2);

        // left: what is currently on
        worn = new Label();
        worn.AutoSize = true;
        worn.ForeColor = Config.Foreground;
        worn.Margin = new Padding(0, 0, 40, 0);
        columns.Controls.Add(worn, 0, 1);

        // right: the pack, plus a detail line for the highlighted item
        var right = new FlowLayoutPanel();
        right.FlowDirection = FlowDirection.TopDown;
        right.WrapContents = false;
        right.AutoSize = true;
        right.BackColor = Config.Background;

        menu = new MenuList();
        menu.SelectionChanged += delegate { ShowDetail(); };
        right.Controls.Add(menu);

        detail = new Label();
        detail.AutoSize = true;
        detail.ForeColor = Config.Dim;
        detail.Margin = new Padding(0, 18, 0, 0);
        right.Controls.Add(detail);

        log = new Label();
        log.AutoSize = true;
        log.ForeColor = Config.Accent;
        log.Margin = new Padding(0, 14, 0, 0);
        right.Controls.Add(log);

        columns.Controls.Add(right, 1, 1);
        Controls.Add(columns);

        Build();
    }

    void Build()
    {
        listed.Clear();
        menu.Clear();

        foreach (Item item in hero.Inventory)
        {
            Item captured = item; // capture per iteration for the closure
            listed.Add(item);
            menu.Add(new MenuItem("", delegate { Toggle(captured); }));
        }

        menu.Add(new MenuItem("CLOSE", Close));
        RefreshRows();
    }

    void RefreshRows()
    {
        for (int i = 0; i < listed.Count; i++)
        {
            Item item = listed[i];
            string mark = hero.IsEquipped(item) ? "[E] " :
                          item.Equippable ? "    " : "  . ";
            menu.SetLabel(i, mark + item.Name.PadRight(20) + item.StatLine());
        }

        var sb = new StringBuilder();
        sb.AppendLine("WORN");
        foreach (Slot slot in Slots.Wearable)
        {
            Item item = hero.InSlot(slot);
            sb.AppendLine("  " + Slots.Name(slot).PadRight(8) +
                          (item == null ? "-" : item.Name));
        }
        sb.AppendLine();
        sb.AppendLine("AC    " + hero.ArmorClass);
        sb.AppendLine("ATK   " + Character.Signed(hero.AttackBonus));
        sb.AppendLine("DMG   " + hero.DamageLine);
        sb.AppendLine("HP    " + hero.Hp + "/" + hero.MaxHp);
        sb.AppendLine("MANA  " + hero.Mana + "/" + hero.MaxMana);
        worn.Text = sb.ToString();

        ShowDetail();
    }

    void ShowDetail()
    {
        int i = menu.SelectedIndex;
        if (i < 0 || i >= listed.Count)
        {
            detail.Text = "[E] marks equipped gear.  A . marks things you just carry.";
            return;
        }

        Item item = listed[i];
        var sb = new StringBuilder();
        sb.AppendLine(item.Name + " - " + item.StatLine());
        if (item.Note.Length > 0) sb.AppendLine(item.Note);

        if (item.Equippable)
        {
            sb.AppendLine("Slot: " + Slots.Name(item.Slot));
            Item current = hero.InSlot(item.Slot);
            if (hero.IsEquipped(item))
                sb.AppendLine("Currently worn. Enter takes it off.");
            else if (current != null)
                sb.AppendLine("Would replace " + current.Name + " (" + current.StatLine() + ")");
        }

        detail.Text = sb.ToString();
    }

    void Toggle(Item item)
    {
        if (hero.IsEquipped(item))
            log.Text = hero.Unequip(item.Slot);
        else
            log.Text = hero.Equip(item);

        RefreshRows();
        if (Changed != null) Changed(this, EventArgs.Empty);
    }

    void Close()
    {
        if (Closed != null) Closed(this, EventArgs.Empty);
    }

    /// <summary>Keys forwarded by the play screen while the overlay is open.</summary>
    public bool HandleKey(Keys key)
    {
        switch (key)
        {
            case Keys.Up:     menu.MoveBy(-1); return true;
            case Keys.Down:   menu.MoveBy(1);  return true;
            case Keys.Enter:  menu.Activate(); return true;
            case Keys.Escape: Close(); return true;
        }
        return false;
    }
}
