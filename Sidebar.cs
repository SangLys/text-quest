using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

/// <summary>
/// The left hand status column: who you are, HP / mana / XP bars, combat
/// numbers and what you currently have on. Call Show(hero) after anything
/// that could change a stat.
/// </summary>
class Sidebar : FlowLayoutPanel
{
    const int BarWidth = 12;

    static readonly Color HpColor   = Color.FromArgb(225, 95, 95);
    static readonly Color ManaColor = Color.FromArgb(105, 155, 240);
    static readonly Color XpColor   = Color.FromArgb(225, 195, 100);
    static readonly Color FoeColor  = Color.FromArgb(230, 140, 90);

    readonly Label name, subtitle;
    readonly Label hpBar, manaBar, xpBar, xpNeeded;
    readonly Label combat, worn;

    // One label, not three - a FlowLayoutPanel does not reliably keep three
    // separate labels in creation order once they are hidden and re-shown.
    readonly Label foeBlock;

    public Sidebar()
    {
        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(20, 23, 28);
        Padding = new Padding(14, 14, 20, 14);

        name     = Add(Config.Accent, 0, 0);
        subtitle = Add(Config.Dim, 0, 10);

        hpBar    = Add(HpColor, 0, 2);
        manaBar  = Add(ManaColor, 0, 2);
        xpBar    = Add(XpColor, 0, 0);
        xpNeeded = Add(Config.Dim, 0, 10);

        combat   = Add(Config.Foreground, 0, 10);
        worn     = Add(Config.Dim, 0, 0);

        foeBlock = Add(FoeColor, 18, 0);
    }

    Label Add(Color color, int top, int bottom)
    {
        var lbl = new Label();
        lbl.AutoSize = true;
        lbl.ForeColor = color;
        lbl.Margin = new Padding(0, top, 0, bottom);
        Controls.Add(lbl);
        return lbl;
    }

    /// <summary>"[####--------] 12/31" - a text bar that lines up in a mono font.</summary>
    public static string Bar(string caption, int current, int max, int width)
    {
        int filled = 0;
        if (max > 0)
        {
            filled = (int)Math.Round((double)current / max * width);
            if (filled < 0) filled = 0;
            if (filled > width) filled = width;
            // Never show an empty bar while anything at all is left.
            if (filled == 0 && current > 0) filled = 1;
        }

        var sb = new StringBuilder();
        sb.Append(caption.PadRight(5)).Append('[');
        sb.Append('#', filled).Append('-', width - filled).Append(']');
        return sb.ToString();
    }

    public void Show(Character hero) { Show(hero, null); }

    /// <summary>Pass the enemy while a fight is on; null the rest of the time.</summary>
    public void Show(Character hero, Enemy foe)
    {
        name.Text = hero.Name.ToUpperInvariant();
        subtitle.Text = "Lv " + hero.Level + " " + hero.Class.Name + "   " + hero.Gender;

        hpBar.Text = Bar("HP", hero.Hp, hero.MaxHp, BarWidth) +
                     " " + hero.Hp + "/" + hero.MaxHp;

        manaBar.Text = Bar("MANA", hero.Mana, hero.MaxMana, BarWidth) +
                       " " + hero.Mana + "/" + hero.MaxMana;

        if (hero.Level >= Character.MaxLevel)
        {
            xpBar.Text = Bar("EXP", 1, 1, BarWidth) + " " + hero.Xp;
            xpNeeded.Text = "     max level";
        }
        else
        {
            xpBar.Text = Bar("EXP", hero.XpIntoLevel, hero.XpSpanOfLevel, BarWidth) +
                         " " + hero.Xp + "/" + Character.XpForLevel[hero.Level + 1];
            xpNeeded.Text = "     " + hero.XpToNextLevel + " to level " + (hero.Level + 1);
        }

        var sb = new StringBuilder();
        sb.AppendLine("AC    " + hero.ArmorClass);
        sb.AppendLine("ATK   " + Character.Signed(hero.AttackBonus) +
                      " (" + Abilities.Short[(int)hero.AttackAbility] + ")");
        sb.AppendLine("DMG   " + hero.DamageLine);
        sb.Append("GOLD  " + hero.Gold);
        combat.Text = sb.ToString();

        var kit = new StringBuilder();
        foreach (Slot slot in Slots.Wearable)
        {
            Item item = hero.InSlot(slot);
            kit.AppendLine(Slots.Name(slot).PadRight(8) +
                           (item == null ? "-" : item.Name));
        }
        worn.Text = kit.ToString().TrimEnd();

        // The enemy block only exists while something is trying to kill you.
        bool fighting = foe != null && foe.IsAlive;
        foeBlock.Visible = fighting;

        if (fighting)
        {
            var block = new StringBuilder();
            block.AppendLine("-- " + foe.Name.ToUpperInvariant() + " --");
            block.AppendLine(Bar("HP", foe.Hp, foe.MaxHp, BarWidth) +
                             " " + foe.Hp + "/" + foe.MaxHp);
            block.AppendLine("AC " + foe.ArmorClass +
                             "   ATK " + Character.Signed(foe.AttackBonus));
            block.Append("DMG " + foe.Damage());
            foeBlock.Text = block.ToString();
        }
    }
}
