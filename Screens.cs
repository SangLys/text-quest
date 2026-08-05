using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

/// <summary>Where save files live: a "saves" folder next to the .exe.</summary>
static class Saves
{
    public static string Folder
    {
        get
        {
            return Path.Combine(
                Path.GetDirectoryName(Application.ExecutablePath), "saves");
        }
    }

    public static string[] All()
    {
        if (!Directory.Exists(Folder)) return new string[0];
        return Directory.GetFiles(Folder, "*.sav");
    }
}

// ---------------------------------------------------------------------------
//  PLAYING
// ---------------------------------------------------------------------------

class PlayScreen : GameScreen
{
    readonly Dictionary<string, Room> world = World.Build();
    readonly HashSet<string> visited = new HashSet<string>();
    readonly Character hero;
    string here;

    TextBox output;
    TextBox input;
    Sidebar sidebar;
    InventoryPanel overlay;   // non-null while the inventory is open
    ShopPanel shop;           // non-null while the shop is open
    Combat fight;             // non-null while a fight is on

    // Handing off to another screen disposes this one immediately, but the
    // command that did it is still running. Once this is set, every method
    // that touches a control must do nothing.
    bool retired;

    public PlayScreen(GameWindow shell, Character hero, string startRoom) : base(shell)
    {
        this.hero = hero;
        here = world.ContainsKey(startRoom) ? startRoom : World.Start;

        var layout = new TableLayoutPanel();
        layout.Dock = DockStyle.Fill;
        layout.BackColor = Config.Background;
        layout.ColumnCount = 1;
        layout.RowCount = 2;
        layout.Padding = new Padding(18);
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        output = new TextBox();
        output.Multiline = true;
        output.ReadOnly = true;
        output.ScrollBars = ScrollBars.Vertical;
        output.BorderStyle = BorderStyle.None;
        output.Dock = DockStyle.Fill;
        output.BackColor = Config.Background;
        output.ForeColor = Config.Foreground;
        output.TabStop = false;

        var prompt = new TableLayoutPanel();
        prompt.Dock = DockStyle.Fill;
        prompt.AutoSize = true;
        prompt.ColumnCount = 2;
        prompt.Margin = new Padding(0, 10, 0, 0);
        prompt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        prompt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var caret = new Label();
        caret.Text = ">";
        caret.ForeColor = Config.Accent;
        caret.AutoSize = true;
        caret.Margin = new Padding(0, 3, 6, 0);

        input = new TextBox();
        input.Dock = DockStyle.Fill;
        input.BorderStyle = BorderStyle.None;
        input.BackColor = Config.Background;
        input.ForeColor = Config.Accent;
        input.KeyDown += OnInputKeyDown;

        prompt.Controls.Add(caret, 0, 0);
        prompt.Controls.Add(input, 1, 0);

        layout.Controls.Add(output, 0, 0);
        layout.Controls.Add(prompt, 0, 1);

        // Status column on the left, the game text on the right.
        var split = new TableLayoutPanel();
        split.Dock = DockStyle.Fill;
        split.BackColor = Config.Background;
        split.ColumnCount = 2;
        split.RowCount = 1;
        split.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        sidebar = new Sidebar();
        split.Controls.Add(sidebar, 0, 0);
        split.Controls.Add(layout, 1, 0);
        Controls.Add(split);
        RefreshStatus();

        Write(hero.Name + ", level " + hero.Level + " " + hero.Class.Name);
        Write("Type HELP for commands, GEAR to change equipment, MENU to go back.");
        Write("");
        Arrive();
    }

    public override void OnShown() { input.Focus(); }

    public override bool HandleKey(Keys key)
    {
        // An open overlay owns the keyboard.
        if (overlay != null) return overlay.HandleKey(key);
        if (shop != null) return shop.HandleKey(key);

        // Everything else must reach the text box so the player can type.
        if (key == Keys.Escape)
        {
            HandOffToMenu();
            return true;
        }
        return false;
    }

    // --- inventory overlay ---------------------------------------------------

    void OpenInventory()
    {
        if (overlay != null) return;

        overlay = new InventoryPanel(hero);
        overlay.Changed += delegate { RefreshStatus(); };
        overlay.Closed += delegate { CloseInventory(); };

        Controls.Add(overlay);
        overlay.BringToFront();
    }

    void CloseInventory()
    {
        if (overlay == null) return;

        Controls.Remove(overlay);
        overlay.Dispose();
        overlay = null;

        RefreshStatus();
        input.Focus();
    }

    // --- shop overlay ---------------------------------------------------------

    void OpenShop()
    {
        if (shop != null) return;
        if (!world[here].HasShop)
        {
            Write("There is nobody here to trade with. Try the village.");
            return;
        }

        shop = new ShopPanel(hero);
        shop.Changed += delegate { RefreshStatus(); };
        shop.Closed += delegate { CloseShop(); };

        Controls.Add(shop);
        shop.BringToFront();
    }

    void CloseShop()
    {
        if (shop == null) return;

        Controls.Remove(shop);
        shop.Dispose();
        shop = null;

        RefreshStatus();
        input.Focus();
        Write("You step away from the stall.");
        Write("");
    }

    void OnInputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter) return;
        e.SuppressKeyPress = true;

        string line = input.Text.Trim();
        input.Clear();
        if (line.Length == 0) return;

        Write("> " + line);
        Run(line);
        Write("");
    }

    void Run(string line)
    {
        string cmd = line.ToLowerInvariant();
        Room room = world[here];

        // A fight owns the prompt until it ends.
        if (fight != null && !fight.Over) { CombatCommand(cmd, line); return; }

        // Commands that take a number or a name.
        if (cmd.StartsWith("xp "))       { Number(cmd.Substring(3), Award, "How much XP?"); return; }
        if (cmd.StartsWith("damage "))   { Number(cmd.Substring(7), Damage, "How much damage?"); return; }
        if (cmd.StartsWith("gold "))     { Number(cmd.Substring(5), GiveGold, "How much gold?"); return; }
        if (cmd.StartsWith("equip "))    { EquipByName(line.Substring(6).Trim()); return; }
        if (cmd.StartsWith("unequip "))  { UnequipByName(cmd.Substring(8).Trim()); return; }
        if (cmd.StartsWith("use "))      { UseByName(line.Substring(4).Trim()); return; }
        if (cmd.StartsWith("drink "))    { UseByName(line.Substring(6).Trim()); return; }
        if (cmd.StartsWith("cast "))     { CastOutOfCombat(line.Substring(5).Trim()); return; }

        switch (cmd)
        {
            case "help":
                Write("  look             describe where you are");
                Write("  north/south/east/west/up/down  (or n/s/e/w/u/d)");
                Write("  hunt             go looking for a fight");
                Write("  take             pick up everything on the ground");
                Write("  shop             buy and sell (village only)");
                Write("  sleep            a bed at the inn, " + InnPrice +
                      "g (village only)");
                Write("  rest             camp where you stand - risky, and only partial");
                Write("  gear / i         open the inventory and swap equipment");
                Write("  equip <item>     wear or wield something by name");
                Write("  unequip <slot>   main, off, head, body, hands, feet, trinket");
                Write("  use <item>       drink a potion");
                Write("  sheet            your character sheet");
                Write("  spells           what you can cast");
                Write("  cast <spell>     healing spells work outside a fight");
                Write("  rest             recover all HP and mana");
                Write("  xp <amount>      grant XP (for testing the level system)");
                Write("  damage <amount>  take damage (for testing the HP bar)");
                Write("  gold <amount>    grant gold (for testing the shop)");
                Write("  save             write a save file");
                Write("  menu             back to the main menu");
                Write("  quit             leave the game");
                return;
            case "gear":
            case "inventory":
            case "inv":
            case "i":
                OpenInventory();
                return;
            case "shop":
            case "trade":
            case "buy":
            case "sell":
                OpenShop();
                return;
            case "sleep":
            case "inn":
                SleepAtInn();
                return;
            case "hunt":
            case "fight":
                if (world[here].Safe) { Write("Nothing here wants a fight."); return; }
                StartFight(Bestiary.Spawn(EncounterLevel()));
                return;
            case "take":
            case "loot":
            case "get":
                TakeLoot();
                return;
            case "spells":
            case "cast":
                ListSpells();
                return;
            case "rest":
                Rest();
                return;
            case "look":
            case "l":
                Look();
                return;
            case "sheet":
            case "char":
            case "c":
                Write(hero.Sheet());
                return;
            case "save":
                Save();
                return;
            case "menu":
                HandOffToMenu();
                return;
            case "quit":
            case "exit":
                retired = true;
                Application.Exit();
                return;
        }

        string dir = World.Direction(cmd);
        if (dir != null)
        {
            if (room.Exits.ContainsKey(dir))
            {
                here = room.Exits[dir];
                Arrive();
            }
            else
            {
                Write("You can't go " + dir + " from here.");
            }
            return;
        }

        Write("I don't know how to \"" + line + "\".");
    }

    /// <summary>Describe the room, pay its XP once, then see what lives here.</summary>
    void Arrive()
    {
        Room room = world[here];
        Look();

        if (!visited.Contains(here))
        {
            visited.Add(here);
            Award(room.Xp);
        }

        if (room.Safe) return;

        // The boss is waiting, every time, until it isn't.
        if (room.IsBossRoom && !room.BossBeaten)
        {
            Write("");
            StartFight(Bestiary.SpawnBoss(EncounterLevel()));
            return;
        }

        if (Dice.Chance(room.DangerPercent))
        {
            Write("");
            StartFight(Bestiary.Spawn(EncounterLevel()));
        }
    }

    void Look()
    {
        Room room = world[here];
        Write("-- " + room.Name + " --");
        Write(room.Description);

        var dirs = new List<string>(room.Exits.Keys);
        Write("Exits: " + string.Join(", ", dirs.ToArray()));

        var here_is = new List<string>();
        if (room.HasShop) here_is.Add("SHOP");
        if (room.HasInn) here_is.Add("SLEEP (" + InnPrice + "g)");
        if (room.Safe) here_is.Add("safe - REST fully here");
        if (here_is.Count > 0)
            Write("Here: " + string.Join(", ", here_is.ToArray()));

        if (room.Ground.Count > 0 || room.GroundGold > 0)
        {
            var lying = new List<string>();
            foreach (Item item in room.Ground) lying.Add(item.Name);
            if (room.GroundGold > 0) lying.Add(room.GroundGold + " gold");
            Write("On the ground: " + string.Join(", ", lying.ToArray()) + "   (TAKE)");
        }
    }

    // --- actions that move the bars -----------------------------------------

    void Number(string text, Action<int> action, string complaint)
    {
        int amount;
        if (int.TryParse(text.Trim(), out amount)) action(amount);
        else Write(complaint);
    }

    void Award(int amount)
    {
        foreach (string entry in hero.AwardXp(amount))
            Write(entry);
        RefreshStatus();
    }

    void GiveGold(int amount)
    {
        hero.Gold = Math.Max(0, hero.Gold + amount);
        Write("Gold is now " + hero.Gold + ".");
        RefreshStatus();
    }

    void Damage(int amount)
    {
        hero.Hp -= Math.Max(0, amount);
        hero.ClampVitals();

        Write("You take " + amount + " damage. HP " + hero.Hp + "/" + hero.MaxHp + ".");
        if (hero.Hp == 0) Write("You are down. REST, and think about your choices.");
        RefreshStatus();
    }

    void ListSpells()
    {
        List<Spell> known = hero.KnownSpells();
        if (known.Count == 0)
        {
            Write("You know no spells.");
            return;
        }

        Write("SPELLS  (mana " + hero.Mana + "/" + hero.MaxMana + ")");
        foreach (Spell s in known)
            Write("  " + s.Name.PadRight(16) + s.Cost + " mana   " + s.StatLine() +
                  (hero.Mana < s.Cost ? "   [not enough mana]" : ""));
        Write("Single target only. CAST <name> to use one.");
    }

    /// <summary>Outside a fight there is nothing to aim at, so only heals work.</summary>
    void CastOutOfCombat(string name)
    {
        Spell spell = hero.FindSpell(name);
        if (spell == null) { Write("You don't know a spell called \"" + name + "\"."); return; }

        if (!spell.UsableOutOfCombat)
        {
            Write(spell.Name + " needs something to aim at. Find a fight first.");
            return;
        }
        if (hero.Mana < spell.Cost)
        {
            Write("Not enough mana (" + hero.Mana + "/" + spell.Cost + " needed). REST first.");
            return;
        }

        hero.Mana -= spell.Cost;
        int mod = hero.Modifier(hero.Class.ManaAbility);
        int rolled = Dice.Roll(spell.HealCount, spell.HealSides) + spell.HealBonus + mod;
        int healed = Math.Min(rolled, hero.MaxHp - hero.Hp);
        hero.Hp += healed;

        Write("You cast " + spell.Name + ": healed " + healed + ". HP " +
              hero.Hp + "/" + hero.MaxHp + ", mana " + hero.Mana + "/" + hero.MaxMana + ".");
        RefreshStatus();
    }

    void UseByName(string name)
    {
        Item item = hero.FindCarried(name);
        if (item == null) { Write("You aren't carrying anything like \"" + name + "\"."); return; }

        Write(hero.Use(item));
        RefreshStatus();
    }

    public const int InnPrice = 15;

    /// <summary>
    /// Camping in the open is a poor night's sleep, and something may find you.
    /// A bed at the inn costs money and fixes everything.
    /// </summary>
    void Rest()
    {
        Room room = world[here];

        if (room.Safe)
        {
            hero.Hp = hero.MaxHp;
            hero.Mana = hero.MaxMana;
            Write("You rest somewhere safe. HP " + hero.Hp + "/" + hero.MaxHp +
                  ", mana " + hero.Mana + "/" + hero.MaxMana + ".");
            RefreshStatus();
            return;
        }

        int hp = Math.Max(1, hero.MaxHp / 4);
        int mana = Math.Max(1, hero.MaxMana / 4);
        hero.Hp = Math.Min(hero.MaxHp, hero.Hp + hp);
        hero.Mana = Math.Min(hero.MaxMana, hero.Mana + mana);
        hero.ClampVitals();

        Write("You make camp. It is not a good night. HP " + hero.Hp + "/" + hero.MaxHp +
              ", mana " + hero.Mana + "/" + hero.MaxMana + ".");
        Write("A proper bed at the village inn would fix you up completely.");
        RefreshStatus();

        // Sleeping rough in a dangerous place is exactly how you get found.
        if (Dice.Chance(room.DangerPercent / 2))
        {
            Write("");
            Write("Something finds you in the dark.");
            StartFight(Bestiary.Spawn(EncounterLevel()));
        }
    }

    void SleepAtInn()
    {
        if (!world[here].HasInn)
        {
            Write("There is no inn here. The village has one.");
            return;
        }
        if (hero.Gold < InnPrice)
        {
            Write("A bed costs " + InnPrice + "g and you have " + hero.Gold +
                  "g. You sleep in the stable instead, badly.");
            hero.Hp = Math.Min(hero.MaxHp, hero.Hp + hero.MaxHp / 3);
            hero.ClampVitals();
            RefreshStatus();
            return;
        }

        hero.Gold -= InnPrice;
        hero.Hp = hero.MaxHp;
        hero.Mana = hero.MaxMana;

        Write("You take a room for " + InnPrice + "g and sleep like the dead.");
        Write("HP " + hero.Hp + "/" + hero.MaxHp + ", mana " + hero.Mana + "/" +
              hero.MaxMana + ", gold " + hero.Gold + ".");
        RefreshStatus();
    }

    /// <summary>Encounters get harder the deeper you go.</summary>
    int EncounterLevel()
    {
        return Math.Max(1, hero.Level + world[here].Threat);
    }

    // --- combat ---------------------------------------------------------------

    void StartFight(Enemy foe)
    {
        fight = new Combat(hero, foe);
        WriteAll(fight.Begin());

        // The enemy can win initiative and drop you before you ever act.
        if (fight.Over) EndFight();
        RefreshStatus();
    }

    void CombatCommand(string cmd, string line)
    {
        if (cmd.StartsWith("use ") || cmd.StartsWith("drink "))
        {
            string name = line.Substring(line.IndexOf(' ') + 1).Trim();
            WriteAll(fight.HeroUses(hero.FindCarried(name)));
        }
        else if (cmd.StartsWith("cast "))
        {
            string name = line.Substring(5).Trim();
            WriteAll(fight.HeroCasts(hero.FindSpell(name)));
        }
        else
        {
            switch (cmd)
            {
                case "attack": case "a": case "hit":
                    WriteAll(fight.HeroAttacks());
                    break;
                case "cast": case "spells": case "spell":
                    ListSpells();
                    break;
                case "defend": case "d": case "block":
                    WriteAll(fight.HeroDefends());
                    break;
                case "flee": case "run": case "f":
                    WriteAll(fight.HeroFlees());
                    break;
                case "kill":
                    WriteAll(fight.HeroSlays());
                    break;
                case "look": case "l":
                    Write(fight.Foe.Name + ": " + fight.Foe.StatLine());
                    break;
                case "sheet": case "c!":
                    Write(hero.Sheet());
                    break;
                case "help":
                    Write("  attack        swing your weapon");
                    Write("  cast          list your spells");
                    Write("  cast <spell>  single target, costs mana");
                    Write("  defend        +2 AC until its next attack");
                    Write("  use <item>    drink a potion (still costs your turn)");
                    Write("  flee          DEX check to get away");
                    Write("  kill          end the fight instantly (for testing)");
                    break;
                default:
                    Write("You are in a fight. ATTACK, CAST <spell>, DEFEND, USE <item> or FLEE.");
                    break;
            }
        }

        if (fight.Over) EndFight();
        RefreshStatus();
    }

    void EndFight()
    {
        Room room = world[here];

        if (fight.HeroWon)
        {
            Award(fight.Foe.XpReward);

            if (fight.Foe.IsBoss)
            {
                room.BossBeaten = true;
                Drop prize = fight.Spoils;
                if (prize != null)
                {
                    room.Ground.AddRange(prize.Items);
                    room.GroundGold += prize.Gold;
                }

                Enemy beaten = fight.Foe;
                fight = null;
                RefreshStatus();
                HandOff(new VictoryScreen(Shell, hero, beaten));
                return;
            }

            Drop spoils = fight.Spoils;
            if (spoils != null && spoils.Any)
            {
                room.Ground.AddRange(spoils.Items);
                room.GroundGold += spoils.Gold;
                Write("It dropped: " + spoils.Describe() + ".  (TAKE to pick up)");
            }
            else
            {
                Write("It left nothing worth carrying.");
            }
        }
        else if (fight.HeroFled)
        {
            Write("You are winded, but alive.");
        }
        else if (fight.HeroDown)
        {
            // Waking up somewhere safe beats a permadeath screen for now.
            hero.Hp = Math.Max(1, hero.MaxHp / 4);
            hero.Mana = hero.MaxMana;
            here = "clearing";

            Write("");
            Write("You come to in the clearing, hours later, at " +
                  hero.Hp + "/" + hero.MaxHp + " HP. Your purse is lighter.");
            hero.Gold = (int)(hero.Gold * 0.75);
            Write("");
            Look();
        }

        fight = null;
    }

    void TakeLoot()
    {
        Room room = world[here];

        if (room.Ground.Count == 0 && room.GroundGold == 0)
        {
            Write("There is nothing here to take.");
            return;
        }

        foreach (Item item in room.Ground)
        {
            hero.Inventory.Add(item);
            Write("Picked up " + item.Name + "  (" + item.StatLine() + ")");
        }
        room.Ground.Clear();

        if (room.GroundGold > 0)
        {
            hero.Gold += room.GroundGold;
            Write("Picked up " + room.GroundGold + " gold. (" + hero.Gold + " total)");
            room.GroundGold = 0;
        }

        Write("EQUIP anything you like the look of.");
        RefreshStatus();
    }

    /// <summary>Redraws the sidebar, including the enemy block if a fight is on.</summary>
    void RefreshStatus()
    {
        if (retired || sidebar.IsDisposed) return;
        sidebar.Show(hero, fight == null ? null : fight.Foe);
    }

    void WriteAll(List<string> lines)
    {
        foreach (string entry in lines) Write(entry);
    }

    // --- equipment by name ---------------------------------------------------

    void EquipByName(string name)
    {
        if (name.Length == 0) { Write("Equip what?"); return; }

        Item match = null;
        foreach (Item item in hero.Inventory)
            if (item.Name.ToLowerInvariant().Contains(name.ToLowerInvariant()))
            { match = item; break; }

        if (match == null) { Write("You aren't carrying anything like \"" + name + "\"."); return; }

        Write(hero.Equip(match));
        RefreshStatus();
    }

    void UnequipByName(string slotName)
    {
        foreach (Slot slot in Slots.Wearable)
        {
            if (Slots.Name(slot).ToLowerInvariant() == slotName)
            {
                Write(hero.Unequip(slot));
                RefreshStatus();
                return;
            }
        }
        Write("No such slot. Try: main, off, head, body, hands, feet, trinket.");
    }

    void Save()
    {
        try
        {
            Directory.CreateDirectory(Saves.Folder);
            string name = Sanitise(hero.Name) + "-lv" + hero.Level + "-" +
                          DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".sav";
            File.WriteAllText(Path.Combine(Saves.Folder, name), hero.ToSaveText(here));
            Write("Saved as " + name);
        }
        catch (Exception ex)
        {
            Write("Could not save: " + ex.Message);
        }
    }

    static string Sanitise(string name)
    {
        var clean = new System.Text.StringBuilder();
        foreach (char c in name)
            if (char.IsLetterOrDigit(c)) clean.Append(c);
        return clean.Length == 0 ? "hero" : clean.ToString();
    }

    void Write(string text)
    {
        if (retired || output.IsDisposed) return;

        // A multiline TextBox only breaks on \r\n - a lone \n runs the lines
        // together, which mangles any text written with "\n" in it.
        string normalised = text.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
        output.AppendText(normalised + Environment.NewLine);
    }

    /// <summary>Leaves this screen for another one, and stops touching our controls.</summary>
    void HandOff(GameScreen next)
    {
        if (retired) return;
        retired = true;
        Shell.ShowScreen(next);
    }

    void HandOffToMenu()
    {
        if (retired) return;
        retired = true;
        Shell.ShowMainMenu();
    }
}

// ---------------------------------------------------------------------------
//  LOAD GAME
// ---------------------------------------------------------------------------

class LoadGameScreen : GameScreen
{
    MenuList menu;

    public LoadGameScreen(GameWindow shell) : base(shell)
    {
        var stack = CenteredStack();

        var heading = Line("-- LOAD GAME --", Config.Accent);
        heading.Margin = new Padding(0, 0, 0, 24);
        stack.Controls.Add(heading);

        string[] files = Saves.All();
        menu = new MenuList();

        if (files.Length == 0)
        {
            stack.Controls.Add(Line("No saved games yet.", Config.Dim));
            stack.Controls.Add(Line("Start a game and type SAVE to make one.\n", Config.Dim));
        }
        else
        {
            Array.Sort(files);
            Array.Reverse(files); // newest first
            foreach (string file in files)
            {
                string path = file; // capture per iteration for the closure
                menu.Add(new MenuItem(
                    Path.GetFileNameWithoutExtension(path),
                    delegate { LoadFrom(path); }));
            }
        }

        menu.Add(new MenuItem("BACK", Back));
        menu.Margin = new Padding(0, 12, 0, 0);
        stack.Controls.Add(menu);

        var hint = Line("\nEsc to go back", Config.Dim);
        hint.Margin = new Padding(0, 24, 0, 0);
        stack.Controls.Add(hint);
    }

    void LoadFrom(string path)
    {
        try
        {
            string room;
            Character hero = Character.FromSaveText(File.ReadAllText(path), out room);
            Shell.ShowScreen(new PlayScreen(Shell, hero, room));
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not read that save:\n\n" + ex.Message, "LOAD GAME",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    public override bool HandleKey(Keys key)
    {
        switch (key)
        {
            case Keys.Up:   menu.MoveBy(-1); return true;
            case Keys.Down: menu.MoveBy(1);  return true;
            case Keys.Enter: menu.Activate(); return true;
            case Keys.Escape: Back(); return true;
        }
        return false;
    }

    void Back() { Shell.ShowMainMenu(); }
}

// ---------------------------------------------------------------------------
//  SETTINGS
// ---------------------------------------------------------------------------

class SettingsScreen : GameScreen
{
    static readonly double[] Sizes = { 0.5, 0.65, 0.75, 0.9, 1.0 };

    MenuList menu;
    TextBox titleBox;

    public SettingsScreen(GameWindow shell) : base(shell)
    {
        var stack = CenteredStack();

        var heading = Line("-- SETTINGS --", Config.Accent);
        heading.Margin = new Padding(0, 0, 0, 24);
        stack.Controls.Add(heading);

        stack.Controls.Add(Line("Window title (renames the title bar as you type):", Config.Dim));

        titleBox = new TextBox();
        titleBox.Text = shell.Text;
        titleBox.Width = 340;
        titleBox.BorderStyle = BorderStyle.FixedSingle;
        titleBox.BackColor = Config.Background;
        titleBox.ForeColor = Config.Accent;
        titleBox.Margin = new Padding(0, 6, 0, 20);
        titleBox.TextChanged += delegate { Shell.SetTitle(titleBox.Text); };
        stack.Controls.Add(titleBox);

        menu = new MenuList();
        menu.Add(new MenuItem(SizeLabel(), CycleSize));
        menu.Add(new MenuItem("BACK", Back));
        stack.Controls.Add(menu);

        var hint = Line("\nEnter on the window size cycles it. Esc to go back.", Config.Dim);
        hint.Margin = new Padding(0, 24, 0, 0);
        stack.Controls.Add(hint);
    }

    static string SizeLabel()
    {
        return "WINDOW SIZE: " + (int)Math.Round(Config.ScreenFraction * 100) + "% of screen";
    }

    void CycleSize()
    {
        int i = 0;
        for (int k = 0; k < Sizes.Length; k++)
            if (Math.Abs(Sizes[k] - Config.ScreenFraction) < 0.001) { i = k; break; }

        Config.ScreenFraction = Sizes[(i + 1) % Sizes.Length];
        menu.SetLabel(0, SizeLabel());

        if (Shell.WindowState == FormWindowState.Normal)
            Shell.FitToScreen();
    }

    public override bool HandleKey(Keys key)
    {
        // Let the player type freely in the title box.
        if (titleBox.Focused && key != Keys.Escape) return false;

        switch (key)
        {
            case Keys.Up:   menu.MoveBy(-1); return true;
            case Keys.Down: menu.MoveBy(1);  return true;
            case Keys.Enter: menu.Activate(); return true;
            case Keys.Escape: Back(); return true;
        }
        return false;
    }

    void Back() { Shell.ShowMainMenu(); }
}
