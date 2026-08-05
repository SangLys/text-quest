using System;
using System.Collections.Generic;

/// <summary>How a monster prefers to hurt you.</summary>
enum Style { Melee, Ranged, Caster }

/// <summary>One rolled-up monster. Every field is randomised at spawn time.</summary>
class Enemy
{
    public string Name;
    public string Description;

    public int MaxHp, Hp;
    public int ArmorClass;
    public int AttackBonus;
    public int DamageCount, DamageSides, DamageBonus;
    public int DexBonus;        // initiative
    public int XpReward;
    public int Tier;            // rough power band, drives the loot table
    public int Level;           // the character level it was scaled to
    public bool IsBoss;

    // Spellcasters lead with magic and fall back on their claws when spent.
    public Style Style = Style.Melee;
    public string SpellName = "";
    public int SpellCost = 3;
    public int SpellDamageCount, SpellDamageSides;
    public int Mana, MaxMana;

    public bool CanCast { get { return Style == Style.Caster && Mana >= SpellCost; } }
    public bool IsAlive { get { return Hp > 0; } }

    public string SpellDamage()
    {
        return SpellDamageCount + "d" + SpellDamageSides;
    }

    public string StyleWord()
    {
        switch (Style)
        {
            case Style.Ranged: return "ranged";
            case Style.Caster: return "caster";
        }
        return "melee";
    }

    public string Damage()
    {
        return DamageCount + "d" + DamageSides +
               (DamageBonus != 0 ? Character.Signed(DamageBonus) : "");
    }

    public string StatLine()
    {
        string line = "AC " + ArmorClass + "   ATK " + Character.Signed(AttackBonus) +
                      "   DMG " + Damage() + "   HP " + Hp + "/" + MaxHp;
        if (Style == Style.Caster)
            line += "   " + SpellName + " " + SpellDamage() + "   MANA " + Mana;
        return line;
    }
}

/// <summary>
/// Rolls monsters. A template sets the shape; everything else is dice, so no
/// two goblins are ever quite the same.
/// </summary>
static class Bestiary
{
    class Template
    {
        public string Name;
        public string Description;
        public int Tier;
        public int HitDiceCount, HitDiceSides, HitBonus;
        public int BaseAc, BaseAttack;
        public int DamageCount, DamageSides;
        public int DexBonus;
        public Style Style = Style.Melee;
        public string SpellName = "";
        public int SpellDamageCount, SpellDamageSides;
    }

    static readonly Template[] Templates =
    {
        // --- things that come at you -----------------------------------------
        New("Giant Rat", 1, "Wet fur, wrong number of teeth.",
            1, 6, 0, 11, 3, 1, 4, 2),
        New("Goblin", 1, "Small, quick, and entirely unbothered by fairness.",
            2, 6, 0, 13, 4, 1, 6, 2),
        New("Wolf", 1, "It has already decided how this ends.",
            2, 8, 2, 12, 4, 1, 6, 2),
        New("Skeleton", 2, "It reassembles itself as it stands, patiently.",
            3, 8, 0, 13, 4, 1, 8, 2),
        New("Dire Boar", 3, "A wall of muscle with an opinion.",
            5, 10, 5, 13, 6, 2, 6, 0),
        New("Ogre", 4, "It smells you before it sees you, and grins.",
            6, 10, 12, 11, 7, 2, 8, -1),

        // --- things that shoot -------------------------------------------------
        Ranged("Goblin Archer", 1, "It has already picked its spot behind the rocks.",
            2, 6, 0, 12, 5, 1, 6, 3),
        Ranged("Bandit", 2, "Desperate, armed, and doing arithmetic about you.",
            3, 8, 3, 14, 5, 1, 8, 1),
        Ranged("Kobold Slinger", 2, "Small hands, very good aim.",
            3, 6, 2, 13, 6, 1, 8, 3),

        // --- things that cast ---------------------------------------------------
        Caster("Cultist", 2, "Chanting something that has too many consonants.",
            3, 8, 3, 12, 4, 1, 4, 1, "shadow bolt", 2, 6),
        Caster("Apprentice Mage", 2, "Nervous, underslept, and holding a great deal of fire.",
            3, 6, 0, 12, 5, 1, 4, 2, "scorching dart", 2, 8),
        Caster("Bog Shaman", 3, "It reads the water, then reads you.",
            4, 8, 4, 13, 6, 1, 6, 1, "hex", 3, 6),
        Caster("Wraith", 4, "The cold arrives a moment before it does.",
            5, 8, 5, 15, 7, 1, 6, 3, "chilling touch", 3, 8)
    };

    static Template New(string name, int tier, string description,
                        int hitDiceCount, int hitDiceSides, int hitBonus,
                        int baseAc, int baseAttack,
                        int damageCount, int damageSides, int dexBonus)
    {
        var t = new Template();
        t.Name = name; t.Tier = tier; t.Description = description;
        t.HitDiceCount = hitDiceCount; t.HitDiceSides = hitDiceSides; t.HitBonus = hitBonus;
        t.BaseAc = baseAc; t.BaseAttack = baseAttack;
        t.DamageCount = damageCount; t.DamageSides = damageSides;
        t.DexBonus = dexBonus;
        return t;
    }

    static Template Ranged(string name, int tier, string description,
                           int hitDiceCount, int hitDiceSides, int hitBonus,
                           int baseAc, int baseAttack,
                           int damageCount, int damageSides, int dexBonus)
    {
        Template t = New(name, tier, description, hitDiceCount, hitDiceSides, hitBonus,
                         baseAc, baseAttack, damageCount, damageSides, dexBonus);
        t.Style = Style.Ranged;
        return t;
    }

    static Template Caster(string name, int tier, string description,
                           int hitDiceCount, int hitDiceSides, int hitBonus,
                           int baseAc, int baseAttack,
                           int damageCount, int damageSides, int dexBonus,
                           string spellName, int spellCount, int spellSides)
    {
        Template t = New(name, tier, description, hitDiceCount, hitDiceSides, hitBonus,
                         baseAc, baseAttack, damageCount, damageSides, dexBonus);
        t.Style = Style.Caster;
        t.SpellName = spellName;
        t.SpellDamageCount = spellCount;
        t.SpellDamageSides = spellSides;
        return t;
    }

    // Each trait shifts the rolled numbers, so the same template reads differently.
    class Trait
    {
        public string Word;
        public double HpScale = 1.0;
        public int Ac, Attack, Damage, Dex;
    }

    static readonly Trait[] Traits =
    {
        new Trait { Word = "" },
        new Trait { Word = "" },
        new Trait { Word = "Scarred",     HpScale = 1.25, Ac = 1 },
        new Trait { Word = "Rabid",       Attack = 2, Damage = 1, Ac = -1 },
        new Trait { Word = "Half-starved",HpScale = 0.7, Attack = -1 },
        new Trait { Word = "Armoured",    Ac = 3, Dex = -1 },
        new Trait { Word = "Quick",       Dex = 3, Ac = 1, HpScale = 0.85 },
        new Trait { Word = "Hulking",     HpScale = 1.5, Damage = 2, Dex = -2 },
        new Trait { Word = "Young",       HpScale = 0.6, Attack = -1, Damage = -1 },
        new Trait { Word = "Elite",       HpScale = 1.3, Ac = 2, Attack = 2, Damage = 1 }
    };

    /// <summary>Rolls a monster roughly suited to the given character level.</summary>
    public static Enemy Spawn(int level)
    {
        // Pick from the tiers that make sense for this level, with a chance of
        // something out of its depth in either direction.
        int highestTier = 1;
        foreach (Template t in Templates) if (t.Tier > highestTier) highestTier = t.Tier;

        // Past the top tier there are no bigger templates, so stay pinned to the
        // toughest ones - otherwise high level characters start meeting rats
        // again, because the "no match" fallback opened up the whole list.
        int wanted = 1 + (level - 1) / 3;
        if (Dice.Chance(20)) wanted += Dice.Between(-1, 1);
        if (wanted > highestTier) wanted = highestTier;
        if (wanted < 1) wanted = 1;

        var pool = new List<Template>();
        foreach (Template t in Templates)
            if (Math.Abs(t.Tier - wanted) <= 1) pool.Add(t);
        if (pool.Count == 0) pool.AddRange(Templates);

        Template pick = pool[Dice.Between(0, pool.Count - 1)];
        Trait trait = Dice.Pick(Traits);

        var e = new Enemy();
        e.Name = (trait.Word.Length > 0 ? trait.Word + " " : "") + pick.Name;
        e.Description = pick.Description;
        e.Tier = pick.Tier;

        // Hit points are genuinely rolled, not averaged.
        int hp = Dice.Roll(pick.HitDiceCount, pick.HitDiceSides) + pick.HitBonus;
        hp = (int)Math.Round(hp * trait.HpScale);
        e.MaxHp = Math.Max(1, hp);
        e.Hp = e.MaxHp;

        e.ArmorClass  = Math.Max(5, pick.BaseAc + trait.Ac + Dice.Between(-1, 2));
        e.AttackBonus = pick.BaseAttack + trait.Attack + Dice.Between(-1, 2);
        e.DamageCount = pick.DamageCount;
        e.DamageSides = pick.DamageSides;
        e.DamageBonus = Math.Max(0, Dice.Between(0, 2) + trait.Damage);
        e.DexBonus    = pick.DexBonus + trait.Dex;

        e.Style = pick.Style;
        if (e.Style == Style.Caster)
        {
            e.SpellName = pick.SpellName;
            e.SpellDamageCount = pick.SpellDamageCount;
            e.SpellDamageSides = pick.SpellDamageSides;
            e.SpellCost = 3;
            e.MaxMana = e.SpellCost * Dice.Between(2, 4);   // 2-4 castings before it runs dry
        }

        ScaleToLevel(e, level);

        e.Hp = e.MaxHp;
        e.Mana = e.MaxMana;
        e.Level = level;
        e.XpReward = XpFor(e);
        return e;
    }

    /// <summary>
    /// The thing at the bottom of the stair. Rolled like everything else, but
    /// from a far heavier template, and it never turns up by accident.
    /// </summary>
    public static Enemy SpawnBoss(int level)
    {
        var e = new Enemy();
        e.Name = "The Keeper of the Tally";
        e.Description = "It sets the pen down, looks at you, and finds your line.";
        e.Tier = 5;
        e.IsBoss = true;

        // These base numbers are deliberately modest: ScaleToLevel multiplies
        // them, and a boss built on big constants becomes unbeatable by level 8.
        e.MaxHp = 20 + Dice.Roll(3, 8);
        e.ArmorClass = 15 + Dice.Between(0, 2);
        e.AttackBonus = 7 + Dice.Between(0, 2);
        e.DamageCount = 2;
        e.DamageSides = 8;
        e.DamageBonus = 3;
        e.DexBonus = 2;

        e.Style = Style.Caster;
        e.SpellName = "the counting word";
        e.SpellDamageCount = 3;
        e.SpellDamageSides = 8;
        e.SpellCost = 3;
        e.MaxMana = 90;             // it will not run dry in any real fight

        ScaleToLevel(e, level);

        e.MaxHp = (int)(e.MaxHp * 1.2);   // still meatier than anything else
        e.Hp = e.MaxHp;
        e.Mana = e.MaxMana;
        e.Level = level;
        e.XpReward = XpFor(e) * 3;
        return e;
    }

    /// <summary>
    /// Brings a rolled monster up to the character's level so a level 12 fight
    /// still means something. Everything grows: hit points fastest, then the
    /// numbers that decide whether it can touch you.
    /// </summary>
    static void ScaleToLevel(Enemy e, int level)
    {
        int steps = Math.Max(0, level - 1);
        if (steps == 0) return;

        e.MaxHp = Math.Max(1, (int)Math.Round(e.MaxHp * (1.0 + 0.18 * steps)));
        e.ArmorClass  += steps / 3;
        e.AttackBonus += steps / 3;
        e.DamageBonus += steps / 4;

        // A caster's spell grows an extra die every few levels, and it can
        // afford to throw it more often.
        if (e.Style == Style.Caster)
        {
            e.SpellDamageCount += steps / 4;
            e.MaxMana += e.SpellCost * (steps / 3);
        }

        // Bigger creatures get an extra swing's worth of damage dice late on.
        if (steps >= 8) e.DamageCount += 1;
    }

    /// <summary>XP is earned from what the monster actually rolled, not its name.</summary>
    static int XpFor(Enemy e)
    {
        double averageDamage = e.DamageCount * (e.DamageSides + 1) / 2.0 + e.DamageBonus;

        // A caster is worth what its spell can do, since that is what it leads with.
        if (e.Style == Style.Caster)
        {
            double spell = e.SpellDamageCount * (e.SpellDamageSides + 1) / 2.0;
            if (spell > averageDamage) averageDamage = spell;
        }

        double power = e.MaxHp
                     + e.ArmorClass * 2.0
                     + e.AttackBonus * 3.0
                     + averageDamage * 4.0;
        return Math.Max(10, (int)Math.Round(power / 5.0) * 5);   // round to a tidy 5
    }
}

// ---------------------------------------------------------------------------
//  LOOT
// ---------------------------------------------------------------------------

class Drop
{
    public int Gold;
    public readonly List<Item> Items = new List<Item>();

    public bool Any { get { return Gold > 0 || Items.Count > 0; } }

    public string Describe()
    {
        var parts = new List<string>();
        foreach (Item item in Items) parts.Add(item.Name);
        if (Gold > 0) parts.Add(Gold + " gold");
        return string.Join(", ", parts.ToArray());
    }
}

static class Loot
{
    // Weighted by how often you should see them. Common junk first.
    static readonly string[] Common =
    {
        "potion", "potion", "potion", "draught",
        "dagger", "club", "handaxe", "padded", "cap", "gloves", "boots"
    };

    static readonly string[] Uncommon =
    {
        "potion", "draught", "shortsword", "mace", "leather", "hide",
        "woodshield", "chainshirt", "quarterstaff", "shortbow"
    };

    static readonly string[] Rare =
    {
        "greatpotion", "longsword", "rapier", "warhammer", "scalemail",
        "studded", "ironshield", "helm", "gauntlets", "focus", "charm", "longbow"
    };

    static readonly string[] VeryRare =
    {
        "greatsword", "greataxe", "chainmail", "towershield", "hood",
        "amulet", "swiftboots", "holysymbol", "robes"
    };

    /// <summary>Rolls what a defeated enemy left behind. Often nothing much.</summary>
    public static Drop Roll(Enemy enemy)
    {
        var drop = new Drop();

        // The boss is the end of the game - it pays out properly.
        if (enemy.IsBoss)
        {
            drop.Gold = 500 + Dice.Roll(10, 20) * Math.Max(1, enemy.Level);
            drop.Items.Add(Catalogue.Make("greatpotion"));
            drop.Items.Add(Catalogue.Make(Dice.Pick(VeryRare)));
            drop.Items.Add(Catalogue.Make(Dice.Pick(VeryRare)));
            return drop;
        }

        // Coin is the usual reward.
        if (Dice.Chance(65))
            drop.Gold = Dice.Roll(2, 6) * Math.Max(1, enemy.Tier) + Dice.Between(0, 5);

        // Something you can carry, sometimes.
        int itemChance = 30 + enemy.Tier * 5;
        if (!Dice.Chance(itemChance)) return drop;

        int quality = Dice.Between(1, 100) + enemy.Tier * 8;
        string[] table = quality >= 96 ? VeryRare
                       : quality >= 80 ? Rare
                       : quality >= 50 ? Uncommon
                       : Common;

        Item item = Catalogue.Make(Dice.Pick(table));
        if (item != null) drop.Items.Add(item);

        // A tough fight can pay out twice.
        if (enemy.Tier >= 3 && Dice.Chance(25))
        {
            Item extra = Catalogue.Make(Dice.Pick(Rare));
            if (extra != null) drop.Items.Add(extra);
        }

        return drop;
    }
}
