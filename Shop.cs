using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

/// <summary>What the village trader keeps behind the counter.</summary>
static class Store
{
    public static readonly string[] Stock =
    {
        "potion", "potion", "greatpotion", "draught",
        "shortsword", "longsword", "rapier", "greataxe", "longbow", "arrows",
        "leather", "studded", "chainshirt", "scalemail", "chainmail",
        "woodshield", "ironshield", "cap", "helm", "gloves", "boots",
        "focus", "holysymbol", "charm", "amulet", "robes", "swiftboots"
    };

    /// <summary>Traders never pay what a thing is worth.</summary>
    public static int SellPrice(Item item)
    {
        return Math.Max(1, item.Value / 2);
    }

    /// <summary>
    /// Always dearer than the trader will pay for the same item - otherwise
    /// penny goods like arrows could be bought and sold in a loop.
    /// </summary>
    public static int BuyPrice(Item item)
    {
        return Math.Max(2, item.Value);
    }

    /// <summary>
    /// Buys a copy of a stock item. Returns what happened; the purse and the
    /// pack are only touched if the character can actually afford it.
    /// </summary>
    public static string Buy(Character hero, Item item)
    {
        if (item == null) return "There is nothing to buy.";

        int price = BuyPrice(item);
        if (hero.Gold < price)
            return "You cannot afford the " + item.Name + " (" + price + "g).";

        hero.Gold -= price;
        hero.Inventory.Add(item.Clone());
        return "Bought " + item.Name + " for " + price + "g. " + hero.Gold + "g left.";
    }

    /// <summary>Sells a carried item, taking it off first if it is being worn.</summary>
    public static string Sell(Character hero, Item item)
    {
        if (item == null) return "There is nothing to sell.";
        if (!hero.Inventory.Contains(item)) return "You aren't carrying that.";

        int price = SellPrice(item);
        bool wasWorn = hero.IsEquipped(item);

        if (wasWorn) hero.Unequip(item.Slot);
        hero.Inventory.Remove(item);
        hero.Gold += price;
        hero.ClampVitals();

        return "Sold " + item.Name + " for " + price + "g. " + hero.Gold + "g total." +
               (wasWorn ? " (taken off first)" : "");
    }
}

/// <summary>
/// The shop, as an overlay so the game underneath keeps its state. Tab swaps
/// between buying and selling.
/// </summary>
class ShopPanel : Panel
{
    readonly Character hero;
    readonly List<Item> forSale = new List<Item>();
    readonly List<Item> listed = new List<Item>();

    MenuList menu;
    Label header, detail, log;
    bool buying = true;

    public event EventHandler Changed;
    public event EventHandler Closed;

    public ShopPanel(Character hero)
    {
        this.hero = hero;

        foreach (string id in Store.Stock)
        {
            Item item = Catalogue.Make(id);
            if (item != null) forSale.Add(item);
        }

        Dock = DockStyle.Fill;
        BackColor = Config.Background;
        Padding = new Padding(24);

        var stack = new FlowLayoutPanel();
        stack.FlowDirection = FlowDirection.TopDown;
        stack.WrapContents = false;
        stack.AutoSize = true;
        stack.Dock = DockStyle.Fill;
        stack.BackColor = Config.Background;

        header = new Label();
        header.AutoSize = true;
        header.ForeColor = Config.Accent;
        header.Margin = new Padding(0, 0, 0, 16);
        stack.Controls.Add(header);

        menu = new MenuList();
        menu.SelectionChanged += delegate { ShowDetail(); };
        stack.Controls.Add(menu);

        detail = new Label();
        detail.AutoSize = true;
        detail.ForeColor = Config.Dim;
        detail.Margin = new Padding(0, 16, 0, 0);
        stack.Controls.Add(detail);

        log = new Label();
        log.AutoSize = true;
        log.ForeColor = Config.Accent;
        log.Margin = new Padding(0, 12, 0, 0);
        stack.Controls.Add(log);

        Controls.Add(stack);
        Build();
    }

    void Build()
    {
        listed.Clear();
        menu.Clear();

        if (buying)
        {
            foreach (Item item in forSale)
            {
                Item captured = item;
                listed.Add(item);
                menu.Add(new MenuItem("", delegate { Buy(captured); }));
            }
        }
        else
        {
            foreach (Item item in hero.Inventory)
            {
                Item captured = item;
                listed.Add(item);
                menu.Add(new MenuItem("", delegate { Sell(captured); }));
            }
        }

        menu.Add(new MenuItem(buying ? "SWITCH TO SELLING" : "SWITCH TO BUYING", Swap));
        menu.Add(new MenuItem("LEAVE", LeaveShop));
        RefreshRows();
    }

    void RefreshRows()
    {
        header.Text = "-- THE TRADER --   " + (buying ? "BUYING" : "SELLING") +
                      "   your gold: " + hero.Gold +
                      "   (Tab swaps, Enter deals, Esc leaves)";

        for (int i = 0; i < listed.Count; i++)
        {
            Item item = listed[i];
            int price = buying ? Store.BuyPrice(item) : Store.SellPrice(item);
            string tag = buying
                ? (hero.Gold < price ? "  [too dear]" : "")
                : (hero.IsEquipped(item) ? "  [worn]" : "");

            // 24 wide: "Greater Healing Potion" is 22 characters on its own.
            menu.SetLabel(i, (price + "g").PadRight(7) + item.Name.PadRight(24) +
                             item.StatLine() + tag);
        }

        ShowDetail();
    }

    void ShowDetail()
    {
        int i = menu.SelectedIndex;
        if (i < 0 || i >= listed.Count)
        {
            detail.Text = buying
                ? "The trader pays half of what a thing is worth. Naturally."
                : "Selling something you are wearing takes it off first.";
            return;
        }

        Item item = listed[i];
        var sb = new StringBuilder();
        sb.AppendLine(item.Name + " - " + item.StatLine());
        if (item.Note.Length > 0) sb.AppendLine(item.Note);
        if (item.Equippable) sb.AppendLine("Slot: " + Slots.Name(item.Slot));

        if (buying)
        {
            Item worn = item.Equippable ? hero.InSlot(item.Slot) : null;
            if (worn != null)
                sb.AppendLine("You are wearing " + worn.Name + " (" + worn.StatLine() + ")");
        }

        detail.Text = sb.ToString();
    }

    void Buy(Item item)
    {
        log.Text = Store.Buy(hero, item);
        RefreshRows();
        if (Changed != null) Changed(this, EventArgs.Empty);
    }

    void Sell(Item item)
    {
        log.Text = Store.Sell(hero, item);
        Build();   // the pack changed, so the sell list has to be rebuilt
        if (Changed != null) Changed(this, EventArgs.Empty);
    }

    void Swap()
    {
        buying = !buying;
        log.Text = "";
        Build();
    }

    void LeaveShop()
    {
        if (Closed != null) Closed(this, EventArgs.Empty);
    }

    public bool HandleKey(Keys key)
    {
        switch (key)
        {
            case Keys.Up:     menu.MoveBy(-1); return true;
            case Keys.Down:   menu.MoveBy(1);  return true;
            case Keys.Enter:  menu.Activate(); return true;
            case Keys.Tab:    Swap(); return true;
            case Keys.Escape: LeaveShop(); return true;
        }
        return false;
    }
}
