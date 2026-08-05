using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

/// <summary>Shown once the Keeper is down. The run is over; the character isn't.</summary>
class VictoryScreen : GameScreen
{
    readonly Character hero;
    MenuList menu;

    public VictoryScreen(GameWindow shell, Character hero, Enemy beaten) : base(shell)
    {
        this.hero = hero;

        var stack = CenteredStack();

        var banner = Line(
            "+==========================================+\n" +
            "|                                          |\n" +
            "|          T H E   T A L L Y   E N D S     |\n" +
            "|                                          |\n" +
            "+==========================================+",
            Config.Accent);
        banner.Margin = new Padding(0, 0, 0, 22);
        stack.Controls.Add(banner);

        var sb = new StringBuilder();
        sb.AppendLine("The ledger closes. Whatever was being counted, it isn't");
        sb.AppendLine("being counted any more.");
        sb.AppendLine();
        sb.AppendLine("You beat " + beaten.Name + " at level " + beaten.Level +
                      "  (" + beaten.MaxHp + " HP, AC " + beaten.ArmorClass + ")");
        sb.AppendLine();
        sb.AppendLine("  " + hero.Name.ToUpperInvariant());
        sb.AppendLine("  Level " + hero.Level + " " + hero.Class.Name);
        sb.AppendLine("  HP     " + hero.Hp + " / " + hero.MaxHp);
        sb.AppendLine("  XP     " + hero.Xp);
        sb.AppendLine("  GOLD   " + hero.Gold);
        sb.AppendLine("  AC     " + hero.ArmorClass +
                      "    ATK " + Character.Signed(hero.AttackBonus) +
                      " x" + hero.AttacksPerTurn);
        stack.Controls.Add(Line(sb.ToString(), Config.Foreground));

        menu = new MenuList();
        menu.Add(new MenuItem("KEEP PLAYING", KeepPlaying));
        menu.Add(new MenuItem("MAIN MENU", Menu));
        menu.Margin = new Padding(0, 20, 0, 0);
        stack.Controls.Add(menu);

        var hint = Line("\nThe spoils are on the floor of the Counting Room. TAKE them.",
                        Config.Dim);
        hint.Margin = new Padding(0, 18, 0, 0);
        stack.Controls.Add(hint);
    }

    void KeepPlaying()
    {
        Shell.ShowScreen(new PlayScreen(Shell, hero, World.BossRoom));
    }

    void Menu() { Shell.ShowMainMenu(); }

    public override bool HandleKey(Keys key)
    {
        switch (key)
        {
            case Keys.Up: menu.MoveBy(-1); return true;
            case Keys.Down: menu.MoveBy(1); return true;
            case Keys.Enter: menu.Activate(); return true;
            case Keys.Escape: Menu(); return true;
        }
        return false;
    }
}
