using System;
using System.Collections.Generic;
using System.Text;

enum Ability { Str = 0, Dex = 1, Con = 2, Int = 3, Wis = 4, Cha = 5 }

static class Abilities
{
    public static readonly string[] Short = { "STR", "DEX", "CON", "INT", "WIS", "CHA" };
    public static readonly string[] Full =
    {
        "Strength", "Dexterity", "Constitution",
        "Intelligence", "Wisdom", "Charisma"
    };
    public const int Count = 6;
}

// ---------------------------------------------------------------------------
//  CLASSES - add a new one here and it appears in the creator automatically
// ---------------------------------------------------------------------------

class ClassDef
{
    public string Name;
    public int HitDie;              // d12 barbarian, d10 fighter, d8 rogue, d6 wizard...
    public Ability Primary;
    public int ManaPerLevel;        // mana pool granted per character level
    public Ability ManaAbility;     // its modifier is added to the pool

    // Weapon classes gain extra attacks as they level; casters instead add
    // damage dice to their spells. Without one or the other, a character's
    // damage never grows and high-level monsters become unkillable.
    public bool MartialTraining;
    public string Blurb;
    public string[] Equipment;      // catalogue ids
}

static class Classes
{
    // Declared before All: static field initialisers run in declaration order,
    // and building All needs this list.
    static readonly string[] MartialClasses = { "BARBARIAN", "FIGHTER", "RANGER", "ROGUE" };

    public static readonly ClassDef[] All =
    {
        New("BARBARIAN", 12, Ability.Str, 2, Ability.Con,
            "Rage first. The plan can catch up later.",
            "greataxe", "handaxe", "hide", "explorerpack", "javelins"),

        New("FIGHTER", 10, Ability.Str, 2, Ability.Con,
            "Trained for every weapon and most disasters.",
            "longsword", "ironshield", "chainmail", "crossbow", "bolts", "dungeonpack"),

        New("RANGER", 10, Ability.Dex, 3, Ability.Wis,
            "The wilds are not hostile to you. Only to everyone else.",
            "longbow", "arrows", "shortsword", "scalemail", "boots", "explorerpack"),

        New("CLERIC", 8, Ability.Wis, 5, Ability.Wis,
            "Something answers when you ask. That is the frightening part.",
            "mace", "scalemail", "woodshield", "holysymbol", "priestpack"),

        New("ROGUE", 8, Ability.Dex, 2, Ability.Dex,
            "Every lock is a suggestion.",
            "rapier", "dagger", "leather", "gloves", "shortbow", "arrows",
            "thievestools", "burglarpack"),

        New("BARD", 8, Ability.Cha, 5, Ability.Cha,
            "A working knowledge of everything, and better timing.",
            "rapier", "leather", "lute", "dagger", "charm", "diplomatpack"),

        New("WIZARD", 6, Ability.Int, 6, Ability.Int,
            "You wrote it down, so it is true.",
            "quarterstaff", "robes", "spellbook", "focus", "scholarpack"),

        New("SORCERER", 6, Ability.Cha, 6, Ability.Cha,
            "The power was already in the blood. Nobody asked you.",
            "crossbow", "bolts", "dagger", "robes", "focus", "dungeonpack")
    };

    static ClassDef New(string name, int hitDie, Ability primary,
                        int manaPerLevel, Ability manaAbility,
                        string blurb, params string[] equipment)
    {
        var c = new ClassDef();
        c.MartialTraining = Array.IndexOf(MartialClasses, name) >= 0;
        c.Name = name;
        c.HitDie = hitDie;
        c.Primary = primary;
        c.ManaPerLevel = manaPerLevel;
        c.ManaAbility = manaAbility;
        c.Blurb = blurb;
        c.Equipment = equipment;
        return c;
    }

    public static ClassDef ByName(string name)
    {
        foreach (ClassDef c in All)
            if (string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase))
                return c;
        return All[0];
    }
}

// ---------------------------------------------------------------------------
//  THE CHARACTER
// ---------------------------------------------------------------------------

class Character
{
    // Total XP needed to have reached each level (index = level, 1-20).
    public static readonly int[] XpForLevel =
    {
        0,      0,      300,    900,    2700,   6500,   14000,  23000,
        34000,  48000,  64000,  85000,  100000, 120000, 140000, 165000,
        195000, 225000, 265000, 305000, 355000
    };

    public const int MaxLevel = 20;

    // HP is always rolled on the class hit die - including at 1st level - and a
    // roll at or below the die's average is thrown out and rolled again. So a
    // d12 barbarian always gains 7-12 before their CON modifier.

    public string Name = "";
    public string Gender = "Unspecified";
    public ClassDef Class;

    public readonly int[] Scores = new int[Abilities.Count];
    public readonly AbilityRoll[] Rolls = new AbilityRoll[Abilities.Count];

    public int Level = 1;
    public int Xp;

    /// <summary>HP from hit dice alone. Gear is added on top in <see cref="MaxHp"/>.</summary>
    public int MaxHpBase;
    public int Hp;
    public int Mana;
    public int Gold;

    public readonly List<Item> Inventory = new List<Item>();
    public readonly Dictionary<Slot, Item> Equipped = new Dictionary<Slot, Item>();

    // --- abilities ----------------------------------------------------------

    public int BaseScore(Ability a) { return Scores[(int)a]; }

    /// <summary>Ability score including everything currently worn.</summary>
    public int Score(Ability a)
    {
        int total = Scores[(int)a];
        foreach (Item item in Equipped.Values)
            total += item.AbilityBonus[(int)a];
        return Math.Max(1, total);
    }

    public int Modifier(Ability a) { return ModifierOf(Score(a)); }

    public static int ModifierOf(int score)
    {
        return (int)Math.Floor((score - 10) / 2.0);
    }

    public static string Signed(int value)
    {
        return (value >= 0 ? "+" : "") + value;
    }

    /// <summary>Proficiency bonus by level, the usual 5e progression.</summary>
    public int Proficiency { get { return 2 + (Level - 1) / 4; } }

    /// <summary>Weapon classes swing more than once from 5th level.</summary>
    public int AttacksPerTurn
    {
        get
        {
            if (!Class.MartialTraining) return 1;
            int attacks = 1;
            if (Level >= 5) attacks++;
            if (Level >= 11) attacks++;
            if (Level >= 17) attacks++;
            return attacks;
        }
    }

    /// <summary>Casters add dice to their damaging spells as they level.</summary>
    public int SpellDiceBonus
    {
        get
        {
            if (Class.MartialTraining) return 0;
            if (Level >= 17) return 3;
            if (Level >= 11) return 2;
            if (Level >= 5) return 1;
            return 0;
        }
    }

    // --- derived from gear ---------------------------------------------------

    public Item InSlot(Slot slot)
    {
        Item item;
        return Equipped.TryGetValue(slot, out item) ? item : null;
    }

    public int MaxHp
    {
        get
        {
            int total = MaxHpBase;
            foreach (Item item in Equipped.Values) total += item.HpBonus;
            return Math.Max(1, total);
        }
    }

    public int MaxMana
    {
        get
        {
            int total = Class.ManaPerLevel * Level + Modifier(Class.ManaAbility);
            foreach (Item item in Equipped.Values) total += item.ManaBonus;
            return Math.Max(0, total);
        }
    }

    /// <summary>10 + DEX (capped by heavy armour) + every worn AC bonus.</summary>
    public int ArmorClass
    {
        get
        {
            int armor = 0;
            int cap = -1;

            foreach (Item item in Equipped.Values)
            {
                armor += item.ArmorClass;
                if (item.DexCap >= 0 && (cap < 0 || item.DexCap < cap))
                    cap = item.DexCap;
            }

            int dex = Modifier(Ability.Dex);
            if (cap >= 0 && dex > cap) dex = cap;

            return 10 + dex + armor;
        }
    }

    public Item Weapon { get { return InSlot(Slot.MainHand); } }

    /// <summary>Which ability swings the equipped weapon.</summary>
    public Ability AttackAbility
    {
        get
        {
            Item w = Weapon;
            if (w == null) return Ability.Str;              // unarmed
            if (w.Ranged) return Ability.Dex;
            if (w.Finesse)
                return Modifier(Ability.Dex) > Modifier(Ability.Str)
                    ? Ability.Dex : Ability.Str;
            return Ability.Str;
        }
    }

    public int AttackBonus
    {
        get { return Proficiency + Modifier(AttackAbility); }
    }

    /// <summary>e.g. "1d8 +3" - or "1d1 +0" barehanded.</summary>
    public string DamageLine
    {
        get
        {
            Item w = Weapon;
            string dice = w == null ? "1d1" : w.Damage();
            return dice + " " + Signed(Modifier(AttackAbility));
        }
    }

    // --- equipping ------------------------------------------------------------

    public bool IsEquipped(Item item)
    {
        foreach (Item worn in Equipped.Values)
            if (ReferenceEquals(worn, item)) return true;
        return false;
    }

    /// <summary>Equips an item, displacing whatever it conflicts with. Returns a log line.</summary>
    public string Equip(Item item)
    {
        if (item == null) return "There is nothing to equip.";
        if (!item.Equippable) return item.Name + " isn't something you can wear or wield.";
        if (IsEquipped(item)) return item.Name + " is already equipped.";

        // You can only wear what you are carrying. Anything handed straight to
        // Equip (loot, a starting kit, a test) joins the pack first, otherwise
        // it would not survive a save - equipment is stored by pack position.
        if (!Inventory.Contains(item)) Inventory.Add(item);

        var displaced = new List<string>();

        Item current = InSlot(item.Slot);
        if (current != null) { Equipped.Remove(item.Slot); displaced.Add(current.Name); }

        // A two-handed weapon fills the off hand as well, and vice versa.
        if (item.Slot == Slot.MainHand && item.TwoHanded)
        {
            Item off = InSlot(Slot.OffHand);
            if (off != null) { Equipped.Remove(Slot.OffHand); displaced.Add(off.Name); }
        }
        else if (item.Slot == Slot.OffHand)
        {
            Item main = InSlot(Slot.MainHand);
            if (main != null && main.TwoHanded)
            {
                Equipped.Remove(Slot.MainHand);
                displaced.Add(main.Name + ", needing both hands");
            }
        }

        Equipped[item.Slot] = item;
        ClampVitals();

        string msg = "Equipped " + item.Name + " (" + item.StatLine() + ").";
        if (displaced.Count > 0)
            msg += " Put away " + string.Join(" and ", displaced.ToArray()) + ".";
        return msg;
    }

    public string Unequip(Slot slot)
    {
        Item item = InSlot(slot);
        if (item == null) return "Nothing is in that slot.";

        Equipped.Remove(slot);
        ClampVitals();
        return "Put away " + item.Name + ".";
    }

    /// <summary>Drinks a potion. The item is used up.</summary>
    public string Use(Item item)
    {
        if (item == null || !item.Consumable)
            return "That isn't something you can use.";
        if (!Inventory.Contains(item))
            return "You aren't carrying that.";

        var parts = new List<string>();

        if (item.HealSides > 0)
        {
            int rolled = Dice.Roll(item.HealCount, item.HealSides) + item.HealBonus;
            int healed = Math.Min(rolled, MaxHp - Hp);
            Hp += healed;
            parts.Add("healed " + healed + " (" + item.HealCount + "d" + item.HealSides +
                      Signed(item.HealBonus) + " rolled " + rolled + ")");
        }

        if (item.ManaRestore > 0)
        {
            int restored = Math.Min(item.ManaRestore, MaxMana - Mana);
            Mana += restored;
            parts.Add("restored " + restored + " mana");
        }

        Inventory.Remove(item);
        ClampVitals();

        return "You use the " + item.Name + ": " + string.Join(", ", parts.ToArray()) +
               ". HP " + Hp + "/" + MaxHp + ", mana " + Mana + "/" + MaxMana + ".";
    }

    /// <summary>Every spell this character can cast at their current level.</summary>
    public List<Spell> KnownSpells()
    {
        return Spellbook.For(Class, Level);
    }

    public Spell FindSpell(string name)
    {
        return Spellbook.Find(Class, Level, name);
    }

    /// <summary>Finds a carried item by a partial, case-insensitive name.</summary>
    public Item FindCarried(string name)
    {
        string needle = name.Trim().ToLowerInvariant();
        if (needle.Length == 0) return null;

        foreach (Item item in Inventory)
            if (item.Name.ToLowerInvariant().Contains(needle)) return item;
        return null;
    }

    /// <summary>Gear can shrink your pools, so never leave HP/mana above the max.</summary>
    public void ClampVitals()
    {
        if (Hp > MaxHp) Hp = MaxHp;
        if (Hp < 0) Hp = 0;
        if (Mana > MaxMana) Mana = MaxMana;
        if (Mana < 0) Mana = 0;
    }

    // --- setup ----------------------------------------------------------------

    public void RollAllAbilities()
    {
        for (int i = 0; i < Abilities.Count; i++)
        {
            Rolls[i] = Dice.RollAbility();
            Scores[i] = Rolls[i].Total;
        }
    }

    public void Swap(int a, int b)
    {
        int score = Scores[a]; Scores[a] = Scores[b]; Scores[b] = score;
        AbilityRoll roll = Rolls[a]; Rolls[a] = Rolls[b]; Rolls[b] = roll;
    }

    /// <summary>Hands out the class kit, wears the obvious pieces, sets HP and mana.</summary>
    public void FinishCreation()
    {
        Inventory.Clear();
        Equipped.Clear();

        foreach (string id in Class.Equipment)
        {
            Item item = Catalogue.Make(id);
            if (item == null) continue;

            Inventory.Add(item);

            // Wear the first thing that fits each slot; the rest is spare kit
            // the player can swap in from the inventory screen.
            if (item.Equippable && InSlot(item.Slot) == null)
            {
                bool blocked = item.Slot == Slot.OffHand &&
                               InSlot(Slot.MainHand) != null &&
                               InSlot(Slot.MainHand).TwoHanded;
                if (!blocked) Equipped[item.Slot] = item;
            }
        }

        int baseHp = Dice.RollHitDie(Class.HitDie);
        MaxHpBase = Math.Max(1, baseHp + Modifier(Ability.Con));
        Hp = MaxHp;
        Mana = MaxMana;
    }

    // --- experience -------------------------------------------------------------

    public int XpToNextLevel
    {
        get { return Level >= MaxLevel ? 0 : XpForLevel[Level + 1] - Xp; }
    }

    /// <summary>XP earned so far inside the current level, and the size of that level.</summary>
    public int XpIntoLevel
    {
        get { return Level >= MaxLevel ? 1 : Xp - XpForLevel[Level]; }
    }

    public int XpSpanOfLevel
    {
        get { return Level >= MaxLevel ? 1 : XpForLevel[Level + 1] - XpForLevel[Level]; }
    }

    /// <summary>Grants XP and levels up as many times as it earns. Returns the log.</summary>
    public List<string> AwardXp(int amount)
    {
        var log = new List<string>();
        if (amount <= 0) return log;

        Xp += amount;
        log.Add("You gain " + amount + " XP. (" + Xp + " total)");

        while (Level < MaxLevel && Xp >= XpForLevel[Level + 1])
            log.Add(LevelUp());

        if (Level < MaxLevel)
            log.Add(XpToNextLevel + " XP to level " + (Level + 1) + ".");

        return log;
    }

    /// <summary>Level up: roll the class hit die, add the CON modifier, heal up.</summary>
    string LevelUp()
    {
        Level++;

        int roll = Dice.RollHitDie(Class.HitDie);
        int gain = Math.Max(1, roll + Modifier(Ability.Con));
        MaxHpBase += gain;
        Hp = MaxHp;
        Mana = MaxMana;

        return "*** LEVEL " + Level + "! *** d" + Class.HitDie + " rolled " + roll +
               " " + Signed(Modifier(Ability.Con)) + " CON = +" + gain +
               " HP (now " + MaxHp + "). Fully rested.";
    }

    // --- character sheet ------------------------------------------------------------

    public string Sheet()
    {
        var sb = new StringBuilder();
        string bar = "+--------------------------------------------------+";

        sb.AppendLine(bar);
        sb.AppendLine("  " + Name.ToUpperInvariant());
        sb.AppendLine("  Level " + Level + " " + Class.Name + "   " + Gender);
        sb.AppendLine(bar);
        sb.AppendLine("  HP     " + Hp + " / " + MaxHp + "   (hit die d" + Class.HitDie + ")");
        sb.AppendLine("  MANA   " + Mana + " / " + MaxMana);
        sb.AppendLine("  XP     " + Xp + (Level < MaxLevel
            ? "   (" + XpToNextLevel + " to level " + (Level + 1) + ")"
            : "   (max level)"));
        sb.AppendLine("  GOLD   " + Gold);
        sb.AppendLine("  AC     " + ArmorClass);
        sb.AppendLine("  ATTACK " + Signed(AttackBonus) + " with " +
                      (Weapon == null ? "bare hands" : Weapon.Name) +
                      "   damage " + DamageLine);
        sb.AppendLine("  PROF   " + Signed(Proficiency));
        sb.AppendLine();

        for (int i = 0; i < Abilities.Count; i++)
        {
            var a = (Ability)i;
            int gear = Score(a) - Scores[i];
            string star = (int)Class.Primary == i ? " *" : "";
            sb.AppendLine("  " + Abilities.Short[i] + "  " +
                          Score(a).ToString().PadLeft(2) + "  (" +
                          Signed(Modifier(a)) + ")" +
                          (gear != 0 ? "  [" + Scores[i] + " " + Signed(gear) + " gear]" : "") +
                          star);
        }

        sb.AppendLine();
        sb.AppendLine("  WORN");
        foreach (Slot slot in Slots.Wearable)
        {
            Item item = InSlot(slot);
            sb.AppendLine("    " + Slots.Name(slot).PadRight(8) +
                          (item == null ? "-" : item.Name + "   " + item.StatLine()));
        }

        List<Spell> spells = KnownSpells();
        if (spells.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("  SPELLS  (single target)");
            foreach (Spell s in spells)
                sb.AppendLine("    " + s.Name.PadRight(16) + s.Cost + " mana   " + s.StatLine());
        }

        sb.AppendLine();
        sb.AppendLine("  CARRIED");
        foreach (Item item in Inventory)
            if (!IsEquipped(item))
                sb.AppendLine("    - " + item.Name);
        sb.AppendLine(bar);

        return sb.ToString();
    }

    // --- saving ---------------------------------------------------------------------
    // Plain key=value lines so a save file stays readable and easy to extend.

    public string ToSaveText(string room)
    {
        var sb = new StringBuilder();
        sb.AppendLine("name=" + Name);
        sb.AppendLine("gender=" + Gender);
        sb.AppendLine("class=" + Class.Name);
        sb.AppendLine("level=" + Level);
        sb.AppendLine("xp=" + Xp);
        sb.AppendLine("hp=" + Hp);
        sb.AppendLine("hpbase=" + MaxHpBase);
        sb.AppendLine("mana=" + Mana);
        sb.AppendLine("gold=" + Gold);

        var scores = new string[Abilities.Count];
        for (int i = 0; i < Abilities.Count; i++) scores[i] = Scores[i].ToString();
        sb.AppendLine("scores=" + string.Join(",", scores));

        // Inventory is a list of catalogue ids; equipment refers to them by position.
        var ids = new List<string>();
        foreach (Item item in Inventory) ids.Add(item.Id);
        sb.AppendLine("inventory=" + string.Join("|", ids.ToArray()));

        var worn = new List<string>();
        foreach (Slot slot in Slots.Wearable)
        {
            Item item = InSlot(slot);
            if (item != null) worn.Add((int)slot + ":" + Inventory.IndexOf(item));
        }
        sb.AppendLine("worn=" + string.Join("|", worn.ToArray()));

        sb.AppendLine("room=" + room);
        return sb.ToString();
    }

    /// <summary>Reads a save file's text. Sets <paramref name="room"/> to the saved location.</summary>
    public static Character FromSaveText(string text, out string room)
    {
        room = "clearing";
        var c = new Character();
        c.Class = Classes.All[0];
        string wornLine = "";

        foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            int eq = raw.IndexOf('=');
            if (eq <= 0) continue;

            string key = raw.Substring(0, eq).Trim();
            string value = raw.Substring(eq + 1);

            switch (key)
            {
                case "name":    c.Name = value; break;
                case "gender":  c.Gender = value; break;
                case "class":   c.Class = Classes.ByName(value); break;
                case "level":   c.Level = ParseInt(value, 1); break;
                case "xp":      c.Xp = ParseInt(value, 0); break;
                case "hp":      c.Hp = ParseInt(value, 1); break;
                case "hpbase":  c.MaxHpBase = ParseInt(value, 0); break;
                case "mana":    c.Mana = ParseInt(value, 0); break;
                case "gold":    c.Gold = ParseInt(value, 0); break;
                case "room":    room = value.Trim(); break;
                case "worn":    wornLine = value; break;
                case "scores":
                    string[] parts = value.Split(',');
                    for (int i = 0; i < Abilities.Count && i < parts.Length; i++)
                        c.Scores[i] = ParseInt(parts[i], 10);
                    break;
                case "inventory":
                    c.Inventory.Clear();
                    if (value.Length > 0)
                        foreach (string id in value.Split('|'))
                        {
                            Item item = Catalogue.Make(id.Trim());
                            if (item != null) c.Inventory.Add(item);
                        }
                    break;
            }
        }

        foreach (string entry in wornLine.Split('|'))
        {
            string[] pair = entry.Split(':');
            if (pair.Length != 2) continue;

            int slot = ParseInt(pair[0], -1);
            int index = ParseInt(pair[1], -1);
            if (index < 0 || index >= c.Inventory.Count) continue;

            c.Equipped[(Slot)slot] = c.Inventory[index];
        }

        if (c.MaxHpBase < 1) c.MaxHpBase = c.Class.HitDie;
        if (c.Hp < 1 || c.Hp > c.MaxHp) c.Hp = c.MaxHp;
        c.ClampVitals();
        return c;
    }

    static int ParseInt(string s, int fallback)
    {
        int value;
        return int.TryParse(s.Trim(), out value) ? value : fallback;
    }
}
