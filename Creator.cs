using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

// ---------------------------------------------------------------------------
//  STEP 1 - NAME AND GENDER
// ---------------------------------------------------------------------------

class NameScreen : GameScreen
{
    static readonly string[] Genders = { "Female", "Male", "Non-binary", "Unspecified" };

    readonly Character hero;
    MenuList menu;
    TextBox nameBox;
    Label error;
    int genderIndex;

    public NameScreen(GameWindow shell) : this(shell, new Character()) { }

    public NameScreen(GameWindow shell, Character existing) : base(shell)
    {
        hero = existing;

        for (int i = 0; i < Genders.Length; i++)
            if (Genders[i] == hero.Gender) genderIndex = i;

        var stack = CenteredStack();

        var heading = Line("-- WHO ARE YOU? --", Config.Accent);
        heading.Margin = new Padding(0, 0, 0, 20);
        stack.Controls.Add(heading);

        stack.Controls.Add(Line("Character name:", Config.Dim));

        nameBox = new TextBox();
        nameBox.Text = hero.Name;
        nameBox.Width = 360;
        nameBox.BorderStyle = BorderStyle.FixedSingle;
        nameBox.BackColor = Config.Background;
        nameBox.ForeColor = Config.Accent;
        nameBox.MaxLength = 32;
        nameBox.Margin = new Padding(0, 6, 0, 18);
        nameBox.TextChanged += delegate { error.Text = ""; };
        stack.Controls.Add(nameBox);

        menu = new MenuList();
        menu.Add(new MenuItem(GenderLabel(), CycleGender));
        menu.Add(new MenuItem("CONTINUE", Continue));
        menu.Add(new MenuItem("BACK TO MENU", Back));
        stack.Controls.Add(menu);

        error = Line("", Color.FromArgb(230, 120, 120));
        error.Margin = new Padding(0, 14, 0, 0);
        stack.Controls.Add(error);

        var hint = Line("\nType your name, then Enter on GENDER to cycle it.", Config.Dim);
        hint.Margin = new Padding(0, 18, 0, 0);
        stack.Controls.Add(hint);
    }

    public override void OnShown() { nameBox.Focus(); }

    string GenderLabel() { return "GENDER: " + Genders[genderIndex]; }

    void CycleGender()
    {
        genderIndex = (genderIndex + 1) % Genders.Length;
        menu.SetLabel(0, GenderLabel());
    }

    void Continue()
    {
        string name = nameBox.Text.Trim();
        if (name.Length == 0)
        {
            error.Text = "Your character needs a name.";
            nameBox.Focus();
            return;
        }

        hero.Name = name;
        hero.Gender = Genders[genderIndex];
        Shell.ShowScreen(new ClassScreen(Shell, hero));
    }

    void Back() { Shell.ShowMainMenu(); }

    public override bool HandleKey(Keys key)
    {
        if (key == Keys.Escape) { Back(); return true; }

        // While typing the name, only Enter (= continue) is a menu action.
        if (nameBox.Focused)
        {
            if (key == Keys.Enter) { Continue(); return true; }
            if (key == Keys.Down) { menu.Select(0); menu.Focus(); return true; }
            return false;
        }

        switch (key)
        {
            case Keys.Up: menu.MoveBy(-1); return true;
            case Keys.Down: menu.MoveBy(1); return true;
            case Keys.Enter: menu.Activate(); return true;
        }
        return false;
    }
}

// ---------------------------------------------------------------------------
//  STEP 2 - CLASS
// ---------------------------------------------------------------------------

class ClassScreen : GameScreen
{
    readonly Character hero;
    MenuList menu;
    Label detail;

    public ClassScreen(GameWindow shell, Character hero) : base(shell)
    {
        this.hero = hero;

        var stack = CenteredStack();

        var heading = Line("-- CHOOSE A CLASS --", Config.Accent);
        heading.Margin = new Padding(0, 0, 0, 20);
        stack.Controls.Add(heading);

        menu = new MenuList();
        foreach (ClassDef def in Classes.All)
        {
            ClassDef captured = def; // capture per iteration for the closure
            menu.Add(new MenuItem(
                def.Name.PadRight(10) + " d" + def.HitDie,
                delegate { Choose(captured); }));
        }
        menu.SelectionChanged += delegate { ShowDetail(); };
        stack.Controls.Add(menu);

        detail = Line("", Config.Dim);
        detail.Margin = new Padding(0, 18, 0, 0);
        stack.Controls.Add(detail);

        var hint = Line("\nEnter to choose, Esc to go back", Config.Dim);
        hint.Margin = new Padding(0, 18, 0, 0);
        stack.Controls.Add(hint);

        ShowDetail();
    }

    void ShowDetail()
    {
        ClassDef def = Classes.All[menu.SelectedIndex];

        var sb = new StringBuilder();
        sb.AppendLine(def.Blurb);
        sb.AppendLine();
        sb.AppendLine("Hit die: d" + def.HitDie +
                      "    Primary: " + Abilities.Full[(int)def.Primary]);
        sb.AppendLine("Mana: " + def.ManaPerLevel + " per level + " +
                      Abilities.Short[(int)def.ManaAbility] + " modifier");
        sb.AppendLine("Starting equipment:");
        foreach (string id in def.Equipment)
        {
            Item item = Catalogue.Find(id);
            sb.AppendLine("  - " + (item == null
                ? id
                : item.Name.PadRight(20) + item.StatLine()));
        }

        detail.Text = sb.ToString();
    }

    void Choose(ClassDef def)
    {
        hero.Class = def;
        Shell.ShowScreen(new AbilityScreen(Shell, hero));
    }

    public override bool HandleKey(Keys key)
    {
        switch (key)
        {
            case Keys.Up: menu.MoveBy(-1); return true;
            case Keys.Down: menu.MoveBy(1); return true;
            case Keys.Enter: menu.Activate(); return true;
            case Keys.Escape:
                Shell.ShowScreen(new NameScreen(Shell, hero));
                return true;
        }
        if (key >= Keys.D1 && key <= Keys.D9) return menu.ActivateByNumber(key - Keys.D0);
        return false;
    }
}

// ---------------------------------------------------------------------------
//  STEP 3 - ABILITY SCORES  (6d6, re-roll 1s, keep highest 4)
// ---------------------------------------------------------------------------

class AbilityScreen : GameScreen
{
    readonly Character hero;
    MenuList menu;
    Label detail;
    int held = -1; // ability picked up for swapping, or -1

    public AbilityScreen(GameWindow shell, Character hero) : base(shell)
    {
        this.hero = hero;
        if (hero.Rolls[0] == null) hero.RollAllAbilities();

        var stack = CenteredStack();

        var heading = Line("-- ABILITY SCORES --", Config.Accent);
        heading.Margin = new Padding(0, 0, 0, 6);
        stack.Controls.Add(heading);

        var method = Line(Dice.Notation(), Config.Dim);
        method.Margin = new Padding(0, 0, 0, 18);
        stack.Controls.Add(method);

        menu = new MenuList();
        for (int i = 0; i < Abilities.Count; i++)
        {
            int index = i; // capture per iteration for the closure
            menu.Add(new MenuItem("", delegate { PickOrSwap(index); }));
        }
        menu.Add(new MenuItem("RE-ROLL EVERYTHING", RerollAll));
        menu.Add(new MenuItem("ACCEPT", Accept));
        menu.SelectionChanged += delegate { ShowDetail(); };
        stack.Controls.Add(menu);

        detail = Line("", Config.Dim);
        detail.Margin = new Padding(0, 18, 0, 0);
        stack.Controls.Add(detail);

        var hint = Line("\nEnter on two abilities swaps their scores. Esc goes back.", Config.Dim);
        hint.Margin = new Padding(0, 18, 0, 0);
        stack.Controls.Add(hint);

        RefreshRows();
    }

    void RefreshRows()
    {
        for (int i = 0; i < Abilities.Count; i++)
        {
            string mark = i == held ? "  <-- swapping" : "";
            string star = (int)hero.Class.Primary == i ? "  *" : "";
            menu.SetLabel(i,
                Abilities.Short[i] + "  " +
                hero.Scores[i].ToString().PadLeft(2) + "  (" +
                Character.Signed(Character.ModifierOf(hero.Scores[i])) + ")" + star + mark);
        }
        ShowDetail();
    }

    void ShowDetail()
    {
        int i = menu.SelectedIndex;
        if (i < 0 || i >= Abilities.Count)
        {
            detail.Text = "Hit die d" + hero.Class.HitDie + " + CON modifier = starting HP.\n" +
                          "* marks your class's primary ability.";
            return;
        }

        AbilityRoll roll = hero.Rolls[i];
        detail.Text = Abilities.Full[i] + ":  " + roll.Detail() +
                      "  =  " + roll.Total;
    }

    void PickOrSwap(int index)
    {
        if (held == -1) held = index;
        else if (held == index) held = -1;
        else { hero.Swap(held, index); held = -1; }
        RefreshRows();
    }

    void RerollAll()
    {
        hero.RollAllAbilities();
        held = -1;
        RefreshRows();
    }

    void Accept()
    {
        hero.FinishCreation();
        Shell.ShowScreen(new SummaryScreen(Shell, hero));
    }

    public override bool HandleKey(Keys key)
    {
        switch (key)
        {
            case Keys.Up: menu.MoveBy(-1); return true;
            case Keys.Down: menu.MoveBy(1); return true;
            case Keys.Enter: menu.Activate(); return true;
            case Keys.Escape:
                Shell.ShowScreen(new ClassScreen(Shell, hero));
                return true;
        }
        return false;
    }
}

// ---------------------------------------------------------------------------
//  STEP 4 - CONFIRM
// ---------------------------------------------------------------------------

class SummaryScreen : GameScreen
{
    readonly Character hero;
    MenuList menu;

    public SummaryScreen(GameWindow shell, Character hero) : base(shell)
    {
        this.hero = hero;

        var stack = CenteredStack();

        var heading = Line("-- YOUR CHARACTER --", Config.Accent);
        heading.Margin = new Padding(0, 0, 0, 16);
        stack.Controls.Add(heading);

        stack.Controls.Add(Line(hero.Sheet(), Config.Foreground));

        menu = new MenuList();
        menu.Add(new MenuItem("BEGIN ADVENTURE", Begin));
        menu.Add(new MenuItem("RE-ROLL ABILITIES", BackToAbilities));
        menu.Add(new MenuItem("START OVER", StartOver));
        menu.Margin = new Padding(0, 16, 0, 0);
        stack.Controls.Add(menu);
    }

    void Begin() { Shell.ShowScreen(new PlayScreen(Shell, hero, World.Start)); }
    void BackToAbilities() { Shell.ShowScreen(new AbilityScreen(Shell, hero)); }
    void StartOver() { Shell.ShowScreen(new NameScreen(Shell)); }

    public override bool HandleKey(Keys key)
    {
        switch (key)
        {
            case Keys.Up: menu.MoveBy(-1); return true;
            case Keys.Down: menu.MoveBy(1); return true;
            case Keys.Enter: menu.Activate(); return true;
            case Keys.Escape: BackToAbilities(); return true;
        }
        if (key >= Keys.D1 && key <= Keys.D9) return menu.ActivateByNumber(key - Keys.D0);
        return false;
    }
}
