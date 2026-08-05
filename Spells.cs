using System;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// One spell. Everything here is single target - either the enemy in front of
/// you or yourself. No area effects yet.
/// </summary>
class Spell
{
    public string Id;
    public string Name;
    public string Blurb;

    public int Cost;                // mana
    public int MinLevel = 1;
    public string[] Classes;        // null = any class that has mana

    // Damage
    public int DamageCount, DamageSides;
    public bool NeedsAttackRoll = true;   // false = it simply lands
    public bool AddsCastingMod = true;    // add your casting modifier to damage
    public bool DrainsToHeal;             // heal half of what you deal

    // Healing (always on yourself)
    public int HealCount, HealSides, HealBonus;

    // Warding
    public int ArmorBonus, ArmorTurns;

    // Martial "spells": a normal weapon swing with extra dice behind it
    public bool WeaponStrike;

    public bool Damages { get { return DamageSides > 0; } }
    public bool Heals { get { return HealSides > 0; } }
    public bool Wards { get { return ArmorTurns > 0; } }

    /// <summary>Heals can be cast between fights; everything else needs a target.</summary>
    public bool UsableOutOfCombat { get { return Heals && !Damages; } }

    public string StatLine()
    {
        var parts = new List<string>();

        if (WeaponStrike)
            parts.Add("every attack this turn +" + DamageCount + "d" + DamageSides);
        else if (Damages)
            parts.Add(DamageCount + "d" + DamageSides +
                      (NeedsAttackRoll ? " (spell attack)" : " (never misses)"));

        if (Heals)
            parts.Add("heals " + HealCount + "d" + HealSides +
                      (HealBonus != 0 ? Character.Signed(HealBonus) : ""));
        if (DrainsToHeal) parts.Add("heals half the damage");
        if (Wards) parts.Add("+" + ArmorBonus + " AC for " + ArmorTurns + " turns");

        return string.Join(", ", parts.ToArray());
    }
}

static class Spellbook
{
    static readonly string[] Casters   = { "WIZARD", "SORCERER", "CLERIC", "BARD", "RANGER" };
    static readonly string[] Arcane    = { "WIZARD", "SORCERER" };
    static readonly string[] Divine    = { "CLERIC", "BARD" };
    static readonly string[] Martial   = { "FIGHTER", "BARBARIAN", "ROGUE", "RANGER" };

    public static readonly Spell[] All =
    {
        new Spell { Id = "firebolt", Name = "Fire Bolt", Cost = 1, Classes = Arcane,
            DamageCount = 1, DamageSides = 10,
            Blurb = "A dart of flame. Cheap enough to open with." },

        new Spell { Id = "sacredflame", Name = "Sacred Flame", Cost = 1, Classes = Divine,
            DamageCount = 1, DamageSides = 8,
            Blurb = "Light falls on it from nowhere in particular." },

        new Spell { Id = "magicmissile", Name = "Magic Missile", Cost = 2, Classes = Arcane,
            DamageCount = 3, DamageSides = 4, NeedsAttackRoll = false, AddsCastingMod = false,
            Blurb = "Three darts that simply arrive. It cannot miss." },

        new Spell { Id = "warding", Name = "Warding Sigil", Cost = 2, Classes = Casters,
            ArmorBonus = 3, ArmorTurns = 3,
            Blurb = "A rune that hangs in the air where you are about to be hit." },

        new Spell { Id = "frostray", Name = "Frost Ray", Cost = 3, MinLevel = 2, Classes = Arcane,
            DamageCount = 2, DamageSides = 8,
            Blurb = "A line of cold that leaves the air creaking." },

        new Spell { Id = "curewounds", Name = "Cure Wounds", Cost = 3, Classes = Casters,
            HealCount = 2, HealSides = 8, HealBonus = 2,
            Blurb = "Knits you back together. Yourself only, for now." },

        new Spell { Id = "searingsmite", Name = "Searing Smite", Cost = 4, MinLevel = 3, Classes = Divine,
            DamageCount = 3, DamageSides = 6,
            Blurb = "Your strike lands with something borrowed behind it." },

        new Spell { Id = "vampiric", Name = "Vampiric Touch", Cost = 5, MinLevel = 4, Classes = Arcane,
            DamageCount = 3, DamageSides = 6, DrainsToHeal = true,
            Blurb = "What it takes from them, it gives to you." },

        new Spell { Id = "chromatic", Name = "Chromatic Orb", Cost = 6, MinLevel = 5, Classes = Arcane,
            DamageCount = 4, DamageSides = 8,
            Blurb = "A heavy sphere of raw colour. Expensive, and worth it." },

        new Spell { Id = "focusedstrike", Name = "Focused Strike", Cost = 2, Classes = Martial,
            WeaponStrike = true, DamageCount = 1, DamageSides = 6,
            Blurb = "You breathe out, pick the gap, and put everything through it." },

        new Spell { Id = "perfectstrike", Name = "Perfect Strike", Cost = 4, MinLevel = 5, Classes = Martial,
            WeaponStrike = true, DamageCount = 3, DamageSides = 6,
            Blurb = "The kind of blow people talk about afterwards." }
    };

    /// <summary>Everything this character can cast right now.</summary>
    public static List<Spell> For(ClassDef klass, int level)
    {
        var known = new List<Spell>();
        foreach (Spell s in All)
        {
            if (level < s.MinLevel) continue;
            if (s.Classes != null && Array.IndexOf(s.Classes, klass.Name) < 0) continue;
            known.Add(s);
        }
        return known;
    }

    /// <summary>Finds a known spell by a partial, case-insensitive name.</summary>
    public static Spell Find(ClassDef klass, int level, string name)
    {
        string needle = name.Trim().ToLowerInvariant();
        if (needle.Length == 0) return null;

        foreach (Spell s in For(klass, level))
            if (s.Id == needle || s.Name.ToLowerInvariant().Contains(needle)) return s;
        return null;
    }
}
