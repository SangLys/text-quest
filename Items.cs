using System;
using System.Collections.Generic;
using System.Text;

/// <summary>Where an item can be worn. None = carried gear, not equippable.</summary>
enum Slot { None = 0, MainHand, OffHand, Head, Body, Hands, Feet, Trinket }

static class Slots
{
    // The order the sidebar and inventory screen list them in.
    public static readonly Slot[] Wearable =
    {
        Slot.MainHand, Slot.OffHand, Slot.Head, Slot.Body,
        Slot.Hands, Slot.Feet, Slot.Trinket
    };

    public static string Name(Slot s)
    {
        switch (s)
        {
            case Slot.MainHand: return "MAIN";
            case Slot.OffHand:  return "OFF";
            case Slot.Head:     return "HEAD";
            case Slot.Body:     return "BODY";
            case Slot.Hands:    return "HANDS";
            case Slot.Feet:     return "FEET";
            case Slot.Trinket:  return "TRINKET";
        }
        return "GEAR";
    }
}

/// <summary>
/// One piece of kit. Everything is optional, so the same class covers a
/// greataxe, a pair of boots and a rope - mix and match freely.
/// </summary>
class Item
{
    public string Id;
    public string Name;

    public Slot Slot = Slot.None;
    public bool TwoHanded;      // also occupies the off hand
    public bool Ranged;         // attacks with DEX
    public bool Finesse;        // attacks with STR or DEX, whichever is better

    public int DamageCount;     // 1d8 -> count 1, sides 8
    public int DamageSides;

    public int ArmorClass;      // added to AC while worn
    public int DexCap = -1;     // max DEX bonus to AC while worn (-1 = no cap)

    public int HpBonus;
    public int ManaBonus;
    public int[] AbilityBonus = new int[Abilities.Count];

    // Consumables: drunk or eaten, then gone.
    public bool Consumable;
    public int HealCount;       // 2d4+2 -> count 2, sides 4, bonus 2
    public int HealSides;
    public int HealBonus;
    public int ManaRestore;

    public int Value;           // gold
    public string Note = "";

    public bool IsWeapon { get { return DamageSides > 0; } }
    public bool Equippable { get { return Slot != Slot.None && !Consumable; } }

    public string Damage()
    {
        return DamageCount + "d" + DamageSides;
    }

    /// <summary>Fluent helper so the catalogue below stays readable.</summary>
    public Item Bonus(Ability a, int amount)
    {
        AbilityBonus[(int)a] += amount;
        return this;
    }

    public Item Clone()
    {
        var copy = (Item)MemberwiseClone();
        // MemberwiseClone shares the array, so give the copy its own.
        copy.AbilityBonus = (int[])AbilityBonus.Clone();
        return copy;
    }

    /// <summary>Human readable stat summary, e.g. "1d8, finesse   +1 DEX".</summary>
    public string StatLine()
    {
        var parts = new List<string>();

        if (IsWeapon)
        {
            string dmg = Damage();
            if (TwoHanded) dmg += ", two-handed";
            if (Finesse) dmg += ", finesse";
            if (Ranged) dmg += ", ranged";
            parts.Add(dmg);
        }

        if (ArmorClass != 0)
        {
            string ac = Character.Signed(ArmorClass) + " AC";
            if (DexCap >= 0) ac += " (max DEX +" + DexCap + ")";
            parts.Add(ac);
        }

        for (int i = 0; i < Abilities.Count; i++)
            if (AbilityBonus[i] != 0)
                parts.Add(Character.Signed(AbilityBonus[i]) + " " + Abilities.Short[i]);

        if (HpBonus != 0) parts.Add(Character.Signed(HpBonus) + " HP");
        if (ManaBonus != 0) parts.Add(Character.Signed(ManaBonus) + " mana");

        if (HealSides > 0)
            parts.Add("heals " + HealCount + "d" + HealSides +
                      (HealBonus != 0 ? Character.Signed(HealBonus) : ""));
        if (ManaRestore > 0) parts.Add("restores " + ManaRestore + " mana");

        if (parts.Count == 0) parts.Add("no combat stats");

        return string.Join("   ", parts.ToArray());
    }
}

// ---------------------------------------------------------------------------
//  THE CATALOGUE - add items here and they exist everywhere
// ---------------------------------------------------------------------------

static class Catalogue
{
    static readonly Dictionary<string, Item> byId = new Dictionary<string, Item>();
    public static readonly List<Item> All = new List<Item>();

    static Catalogue()
    {
        // --- one handed weapons ---------------------------------------------
        Add(new Item { Id = "dagger", Name = "Dagger", Slot = Slot.MainHand,
            DamageCount = 1, DamageSides = 4, Finesse = true, Value = 2 });
        Add(new Item { Id = "club", Name = "Club", Slot = Slot.MainHand,
            DamageCount = 1, DamageSides = 4, Value = 1 });
        Add(new Item { Id = "handaxe", Name = "Handaxe", Slot = Slot.MainHand,
            DamageCount = 1, DamageSides = 6, Value = 5 });
        Add(new Item { Id = "shortsword", Name = "Shortsword", Slot = Slot.MainHand,
            DamageCount = 1, DamageSides = 6, Finesse = true, Value = 10 });
        Add(new Item { Id = "mace", Name = "Mace", Slot = Slot.MainHand,
            DamageCount = 1, DamageSides = 6, Value = 5 });
        Add(new Item { Id = "quarterstaff", Name = "Quarterstaff", Slot = Slot.MainHand,
            DamageCount = 1, DamageSides = 6, Value = 2 });
        Add(new Item { Id = "rapier", Name = "Rapier", Slot = Slot.MainHand,
            DamageCount = 1, DamageSides = 8, Finesse = true, Value = 25 });
        Add(new Item { Id = "longsword", Name = "Longsword", Slot = Slot.MainHand,
            DamageCount = 1, DamageSides = 8, Value = 15 });
        Add(new Item { Id = "warhammer", Name = "Warhammer", Slot = Slot.MainHand,
            DamageCount = 1, DamageSides = 8, Value = 15 });

        // --- two handed weapons ----------------------------------------------
        Add(new Item { Id = "greataxe", Name = "Greataxe", Slot = Slot.MainHand,
            DamageCount = 1, DamageSides = 12, TwoHanded = true, Value = 30 });
        Add(new Item { Id = "greatsword", Name = "Greatsword", Slot = Slot.MainHand,
            DamageCount = 2, DamageSides = 6, TwoHanded = true, Value = 50 });
        Add(new Item { Id = "shortbow", Name = "Shortbow", Slot = Slot.MainHand,
            DamageCount = 1, DamageSides = 6, TwoHanded = true, Ranged = true, Value = 25 });
        Add(new Item { Id = "longbow", Name = "Longbow", Slot = Slot.MainHand,
            DamageCount = 1, DamageSides = 8, TwoHanded = true, Ranged = true, Value = 50 });
        Add(new Item { Id = "crossbow", Name = "Light Crossbow", Slot = Slot.MainHand,
            DamageCount = 1, DamageSides = 8, TwoHanded = true, Ranged = true, Value = 25 });

        // --- off hand ----------------------------------------------------------
        Add(new Item { Id = "woodshield", Name = "Wooden Shield", Slot = Slot.OffHand,
            ArmorClass = 1, Value = 8 });
        Add(new Item { Id = "ironshield", Name = "Iron Shield", Slot = Slot.OffHand,
            ArmorClass = 2, Value = 20 });
        Add(new Item { Id = "towershield", Name = "Tower Shield", Slot = Slot.OffHand,
            ArmorClass = 3, Value = 60, Note = "Heavy, but you can hide behind it." }
            .Bonus(Ability.Dex, -1));

        // --- body armour --------------------------------------------------------
        Add(new Item { Id = "padded", Name = "Padded Armour", Slot = Slot.Body,
            ArmorClass = 1, Value = 5 });
        Add(new Item { Id = "leather", Name = "Leather Armour", Slot = Slot.Body,
            ArmorClass = 2, Value = 10 });
        Add(new Item { Id = "studded", Name = "Studded Leather", Slot = Slot.Body,
            ArmorClass = 3, Value = 45 });
        Add(new Item { Id = "hide", Name = "Hide Armour", Slot = Slot.Body,
            ArmorClass = 2, DexCap = 2, Value = 10 });
        Add(new Item { Id = "chainshirt", Name = "Chain Shirt", Slot = Slot.Body,
            ArmorClass = 3, DexCap = 2, Value = 50 });
        Add(new Item { Id = "scalemail", Name = "Scale Mail", Slot = Slot.Body,
            ArmorClass = 4, DexCap = 2, Value = 50 });
        Add(new Item { Id = "chainmail", Name = "Chain Mail", Slot = Slot.Body,
            ArmorClass = 6, DexCap = 0, Value = 75 });
        Add(new Item { Id = "plate", Name = "Plate Armour", Slot = Slot.Body,
            ArmorClass = 8, DexCap = 0, Value = 1500 });
        Add(new Item { Id = "robes", Name = "Woven Robes", Slot = Slot.Body,
            ManaBonus = 4, Value = 20, Note = "Thin cloth, deep pockets." });

        // --- head ----------------------------------------------------------------
        Add(new Item { Id = "cap", Name = "Leather Cap", Slot = Slot.Head,
            ArmorClass = 1, Value = 5 });
        Add(new Item { Id = "helm", Name = "Iron Helm", Slot = Slot.Head,
            ArmorClass = 2, Value = 25 }.Bonus(Ability.Dex, -1));
        Add(new Item { Id = "hood", Name = "Hood of Focus", Slot = Slot.Head,
            ManaBonus = 5, Value = 40 }.Bonus(Ability.Int, 1));

        // --- hands ------------------------------------------------------------------
        Add(new Item { Id = "gloves", Name = "Leather Gloves", Slot = Slot.Hands,
            Value = 3 }.Bonus(Ability.Dex, 1));
        Add(new Item { Id = "gauntlets", Name = "Steel Gauntlets", Slot = Slot.Hands,
            ArmorClass = 1, Value = 30 }.Bonus(Ability.Str, 1));

        // --- feet ---------------------------------------------------------------------
        Add(new Item { Id = "boots", Name = "Travelling Boots", Slot = Slot.Feet,
            ArmorClass = 1, Value = 4 });
        Add(new Item { Id = "swiftboots", Name = "Boots of the Swift", Slot = Slot.Feet,
            Value = 80 }.Bonus(Ability.Dex, 2));

        // --- trinkets --------------------------------------------------------------------
        Add(new Item { Id = "amulet", Name = "Amulet of Health", Slot = Slot.Trinket,
            HpBonus = 6, Value = 120 }.Bonus(Ability.Con, 1));
        Add(new Item { Id = "focus", Name = "Arcane Focus", Slot = Slot.Trinket,
            ManaBonus = 6, Value = 20 });
        Add(new Item { Id = "holysymbol", Name = "Holy Symbol", Slot = Slot.Trinket,
            ManaBonus = 5, Value = 15 }.Bonus(Ability.Wis, 1));
        Add(new Item { Id = "charm", Name = "Lucky Charm", Slot = Slot.Trinket,
            Value = 50 }.Bonus(Ability.Cha, 1));

        // --- potions ---------------------------------------------------------------------
        Add(new Item { Id = "potion", Name = "Healing Potion", Consumable = true,
            HealCount = 2, HealSides = 4, HealBonus = 2, Value = 50 });
        Add(new Item { Id = "greatpotion", Name = "Greater Healing Potion", Consumable = true,
            HealCount = 4, HealSides = 4, HealBonus = 4, Value = 150 });
        Add(new Item { Id = "draught", Name = "Mana Draught", Consumable = true,
            ManaRestore = 10, Value = 60 });

        // --- carried gear (not equippable) -----------------------------------------------
        Add(new Item { Id = "explorerpack", Name = "Explorer's Pack", Value = 10 });
        Add(new Item { Id = "dungeonpack", Name = "Dungeoneer's Pack", Value = 12 });
        Add(new Item { Id = "burglarpack", Name = "Burglar's Pack", Value = 16 });
        Add(new Item { Id = "priestpack", Name = "Priest's Pack", Value = 19 });
        Add(new Item { Id = "scholarpack", Name = "Scholar's Pack", Value = 40 });
        Add(new Item { Id = "diplomatpack", Name = "Diplomat's Pack", Value = 39 });
        Add(new Item { Id = "thievestools", Name = "Thieves' Tools", Value = 25 });
        Add(new Item { Id = "spellbook", Name = "Spellbook", Value = 50 });
        Add(new Item { Id = "javelins", Name = "Four Javelins", Value = 2 });
        Add(new Item { Id = "arrows", Name = "Quiver of 20 Arrows", Value = 1 });
        Add(new Item { Id = "bolts", Name = "Case of 20 Bolts", Value = 1 });
        Add(new Item { Id = "lute", Name = "Lute", Value = 35 });
    }

    static void Add(Item item)
    {
        byId[item.Id] = item;
        All.Add(item);
    }

    public static Item Find(string id)
    {
        Item item;
        return byId.TryGetValue(id, out item) ? item : null;
    }

    /// <summary>A fresh copy, so two daggers are two separate objects.</summary>
    public static Item Make(string id)
    {
        Item item = Find(id);
        return item == null ? null : item.Clone();
    }
}
