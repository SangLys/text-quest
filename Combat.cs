using System;
using System.Collections.Generic;

/// <summary>One d20 attack roll, kept around so the log can show the maths.</summary>
class AttackRoll
{
    public int Natural;      // the face of the d20
    public int Bonus;
    public int Total { get { return Natural + Bonus; } }
    public int TargetAc;

    public bool Critical { get { return Natural == 20; } }
    public bool Fumble { get { return Natural == 1; } }
    public bool Hit { get { return Critical || (!Fumble && Total >= TargetAc); } }

    public int Damage;
    public string DamageDetail = "";

    public string RollDetail()
    {
        return "d20 rolled " + Natural + " " + Character.Signed(Bonus) +
               " = " + Total + " vs AC " + TargetAc;
    }
}

/// <summary>
/// A fight, one exchange at a time. Every method returns the lines to print.
/// Standard rules: d20 + ability modifier + proficiency against armour class,
/// natural 20 always hits and doubles the damage dice, natural 1 always misses.
/// </summary>
class Combat
{
    public readonly Character Hero;
    public readonly Enemy Foe;

    public bool Over;
    public bool HeroWon;
    public bool HeroFled;
    public bool HeroDown;

    public Drop Spoils;          // set when the hero wins

    bool defending;              // +2 AC until the enemy's next swing
    int wardBonus, wardTurns;    // from a warding spell

    public Combat(Character hero, Enemy foe)
    {
        Hero = hero;
        Foe = foe;
    }

    // --- starting -------------------------------------------------------------

    /// <summary>Rolls initiative. If the enemy wins it, it swings immediately.</summary>
    public List<string> Begin()
    {
        var log = new List<string>();
        log.Add("A " + Foe.Name + " blocks your way!  [" + Foe.StyleWord() +
                ", scaled to level " + Foe.Level + "]");
        log.Add(Foe.Description);
        log.Add(Foe.StatLine());
        log.Add("");

        int heroRoll = Dice.Roll(20) + Hero.Modifier(Ability.Dex);
        int foeRoll = Dice.Roll(20) + Foe.DexBonus;
        log.Add("Initiative: you " + heroRoll + ", " + Foe.Name + " " + foeRoll + ".");

        if (foeRoll > heroRoll)
        {
            log.Add("It moves first.");
            log.AddRange(EnemyTurn());
        }
        else
        {
            log.Add("You act first.");
        }

        log.Add("");
        log.Add("ATTACK, CAST <spell>, DEFEND, USE <item>, or FLEE.  (CAST alone lists spells)");
        return log;
    }

    // --- the hero's options ------------------------------------------------------

    public List<string> HeroAttacks()
    {
        var log = new List<string>();
        Item weapon = Hero.Weapon;
        string with = weapon == null ? "bare hands" : weapon.Name;

        int attacks = Hero.AttacksPerTurn;
        for (int i = 0; i < attacks && Foe.IsAlive; i++)
        {
            AttackRoll roll = Swing(
                Hero.AttackBonus,
                Foe.ArmorClass,
                weapon == null ? 1 : weapon.DamageCount,
                weapon == null ? 1 : weapon.DamageSides,
                Hero.Modifier(Hero.AttackAbility));

            string label = attacks > 1
                ? "Attack " + (i + 1) + " of " + attacks
                : "You attack with your " + with;
            log.Add(label + ": " + roll.RollDetail());

            if (!roll.Hit)
            {
                log.Add(roll.Fumble ? "Natural 1 - you swing wide." : "Miss.");
                continue;
            }

            Foe.Hp -= roll.Damage;
            log.Add((roll.Critical ? "CRITICAL HIT! " : "Hit! ") + roll.DamageDetail +
                    " damage. " + Foe.Name + " at " + Math.Max(0, Foe.Hp) + "/" + Foe.MaxHp + ".");
        }

        return Continue(log);
    }

    /// <summary>Casts one single-target spell. Nothing here hits more than one thing.</summary>
    public List<string> HeroCasts(Spell spell)
    {
        var log = new List<string>();

        if (spell == null)
        {
            log.Add("You don't know that spell. CAST on its own lists what you have.");
            return log;   // costs no turn
        }
        if (Hero.Mana < spell.Cost)
        {
            log.Add("Not enough mana for " + spell.Name +
                    " - " + Hero.Mana + "/" + spell.Cost + " needed.");
            return log;   // costs no turn
        }

        Hero.Mana -= spell.Cost;
        int mod = Hero.Modifier(Hero.Class.ManaAbility);

        // --- a weapon strike with something extra behind it -------------------
        // It enhances your whole attack routine, not a single swing - otherwise
        // it would be strictly worse than ATTACK once Extra Attack arrives.
        if (spell.WeaponStrike)
        {
            Item weapon = Hero.Weapon;
            int wCount = weapon == null ? 1 : weapon.DamageCount;
            int wSides = weapon == null ? 1 : weapon.DamageSides;

            int attacks = Hero.AttacksPerTurn;
            log.Add("You use " + spell.Name + "." +
                    (attacks > 1 ? " Every blow this turn lands harder." : ""));

            for (int i = 0; i < attacks && Foe.IsAlive; i++)
            {
                AttackRoll strike = Swing(Hero.AttackBonus, Foe.ArmorClass,
                                          wCount, wSides, Hero.Modifier(Hero.AttackAbility));

                string label = attacks > 1 ? "Attack " + (i + 1) + " of " + attacks : "Strike";
                log.Add(label + ": " + strike.RollDetail());

                if (!strike.Hit)
                {
                    log.Add(strike.Fumble ? "Natural 1 - it comes to nothing." : "Miss.");
                    continue;
                }

                int extra = Dice.Roll(spell.DamageCount, spell.DamageSides);
                int total = strike.Damage + extra;
                Foe.Hp -= total;
                log.Add((strike.Critical ? "CRITICAL HIT! " : "Hit! ") + strike.DamageDetail +
                        " plus " + spell.DamageCount + "d" + spell.DamageSides +
                        " rolled " + extra + " = " + total + " damage. " +
                        Foe.Name + " at " + Math.Max(0, Foe.Hp) + "/" + Foe.MaxHp + ".");
            }
            return Continue(log);
        }

        // --- healing ------------------------------------------------------------
        if (spell.Heals)
        {
            int rolled = Dice.Roll(spell.HealCount, spell.HealSides) + spell.HealBonus + mod;
            int healed = Math.Min(rolled, Hero.MaxHp - Hero.Hp);
            Hero.Hp += healed;
            log.Add("You cast " + spell.Name + ": " + spell.HealCount + "d" + spell.HealSides +
                    Character.Signed(spell.HealBonus + mod) + " rolled " + rolled +
                    ", healed " + healed + ". You are at " + Hero.Hp + "/" + Hero.MaxHp + ".");
            return Continue(log);
        }

        // --- warding -------------------------------------------------------------
        if (spell.Wards)
        {
            wardBonus = spell.ArmorBonus;
            wardTurns = spell.ArmorTurns;
            log.Add("You cast " + spell.Name + ": +" + wardBonus + " AC for " +
                    wardTurns + " turns (AC " + (Hero.ArmorClass + wardBonus) + ").");
            return Continue(log);
        }

        // --- damage --------------------------------------------------------------
        int bonusDamage = spell.AddsCastingMod ? mod : 0;

        // A caster's spells gain dice with level, the way a fighter gains swings.
        int diceCount = spell.DamageCount + Hero.SpellDiceBonus;

        if (!spell.NeedsAttackRoll)
        {
            int rolled = Dice.Roll(diceCount, spell.DamageSides) + bonusDamage;
            rolled = Math.Max(1, rolled);
            Foe.Hp -= rolled;
            log.Add("You cast " + spell.Name + ": " + diceCount + "d" +
                    spell.DamageSides + Character.Signed(bonusDamage) +
                    " = " + rolled + " damage, and it cannot miss. " +
                    Foe.Name + " at " + Math.Max(0, Foe.Hp) + "/" + Foe.MaxHp + ".");
            return Continue(log);
        }

        AttackRoll roll = Swing(Hero.Proficiency + mod, Foe.ArmorClass,
                                diceCount, spell.DamageSides, bonusDamage);

        log.Add("You cast " + spell.Name + " (" +
                Abilities.Short[(int)Hero.Class.ManaAbility] + "): " + roll.RollDetail());

        if (!roll.Hit)
        {
            log.Add(roll.Fumble ? "Natural 1 - the spell gutters out." : "It goes wide.");
        }
        else
        {
            Foe.Hp -= roll.Damage;
            log.Add((roll.Critical ? "CRITICAL HIT! " : "Hit! ") + roll.DamageDetail +
                    " damage. " + Foe.Name + " at " + Math.Max(0, Foe.Hp) + "/" + Foe.MaxHp + ".");

            if (spell.DrainsToHeal)
            {
                int drained = Math.Min(roll.Damage / 2, Hero.MaxHp - Hero.Hp);
                Hero.Hp += drained;
                log.Add("It flows back into you: healed " + drained +
                        ". You are at " + Hero.Hp + "/" + Hero.MaxHp + ".");
            }
        }

        return Continue(log);
    }

    public List<string> HeroDefends()
    {
        var log = new List<string>();
        defending = true;
        log.Add("You give ground and cover up. +2 AC until its next attack.");
        return Continue(log);
    }

    public List<string> HeroUses(Item item)
    {
        var log = new List<string>();
        if (item == null || !item.Consumable)
        {
            log.Add("You can't use that in a fight.");
            return log;   // costs no turn
        }

        log.Add(Hero.Use(item));
        return Continue(log);
    }

    /// <summary>Testing aid: drops the enemy on the spot, through the normal win path.</summary>
    public List<string> HeroSlays()
    {
        var log = new List<string>();
        Foe.Hp = 0;
        log.Add("(debug) You end it immediately.");
        return Continue(log);
    }

    /// <summary>Running is a DEX check against how cornered you are.</summary>
    public List<string> HeroFlees()
    {
        var log = new List<string>();

        int roll = Dice.Roll(20);
        int total = roll + Hero.Modifier(Ability.Dex);
        int target = 10 + Foe.Tier * 2;

        log.Add("You break away: d20 rolled " + roll + " " +
                Character.Signed(Hero.Modifier(Ability.Dex)) +
                " = " + total + " vs " + target);

        if (total >= target)
        {
            log.Add("You get clear.");
            Over = true;
            HeroFled = true;
            return log;
        }

        log.Add("It cuts you off!");
        return Continue(log);
    }

    // --- the enemy's turn -----------------------------------------------------------

    public List<string> EnemyTurn()
    {
        var log = new List<string>();
        if (!Foe.IsAlive) return log;

        int ac = HeroArmorClass();
        string guard = (defending ? " (defending)" : "") +
                       (wardTurns > 0 ? " (warded)" : "");

        // A spellcaster reaches for magic first and only swings when it is spent.
        // Melee and ranged monsters never cast at all.
        bool casting = Foe.CanCast && Dice.Chance(85);

        int dCount = casting ? Foe.SpellDamageCount : Foe.DamageCount;
        int dSides = casting ? Foe.SpellDamageSides : Foe.DamageSides;
        int dBonus = casting ? 0 : Foe.DamageBonus;

        if (casting) Foe.Mana -= Foe.SpellCost;

        AttackRoll roll = Swing(Foe.AttackBonus, ac, dCount, dSides, dBonus);

        log.Add(Foe.Name + " " + ActionWord(casting) + ": " + roll.RollDetail() + guard);

        defending = false;
        if (wardTurns > 0) wardTurns--;

        if (!roll.Hit)
        {
            log.Add(roll.Fumble
                ? (casting ? "Natural 1 - the spell collapses." : "Natural 1 - it stumbles.")
                : "It misses.");
            return log;
        }

        Hero.Hp -= roll.Damage;
        Hero.ClampVitals();
        log.Add((roll.Critical ? "CRITICAL HIT! " : "Hit! ") + roll.DamageDetail +
                " damage. You are at " + Hero.Hp + "/" + Hero.MaxHp + ".");

        if (Hero.Hp <= 0)
        {
            Over = true;
            HeroDown = true;
            log.Add("");
            log.Add("Everything tilts, and the ground comes up to meet you.");
        }

        return log;
    }

    /// <summary>What the monster is doing this turn, in words.</summary>
    string ActionWord(bool casting)
    {
        if (casting) return "casts " + Foe.SpellName;
        switch (Foe.Style)
        {
            case Style.Ranged: return "looses a shot";
            case Style.Caster: return "lashes out, out of mana";
        }
        return "attacks";
    }

    /// <summary>Hero AC including anything currently protecting them.</summary>
    public int HeroArmorClass()
    {
        return Hero.ArmorClass + (defending ? 2 : 0) + (wardTurns > 0 ? wardBonus : 0);
    }

    // --- shared plumbing -------------------------------------------------------------

    /// <summary>The core roll: d20 + bonus vs AC, then damage dice + modifier.</summary>
    static AttackRoll Swing(int attackBonus, int targetAc,
                            int damageCount, int damageSides, int damageBonus)
    {
        var roll = new AttackRoll();
        roll.Natural = Dice.Roll(20);
        roll.Bonus = attackBonus;
        roll.TargetAc = targetAc;

        if (!roll.Hit) return roll;

        // A critical rolls the damage dice twice, the modifier only once.
        int dice = Dice.Roll(damageCount, damageSides);
        int critDice = roll.Critical ? Dice.Roll(damageCount, damageSides) : 0;

        roll.Damage = Math.Max(1, dice + critDice + damageBonus);
        roll.DamageDetail = damageCount + "d" + damageSides + " rolled " + dice +
                            (roll.Critical ? " +" + critDice + " (crit dice)" : "") +
                            " " + Character.Signed(damageBonus) + " = " + roll.Damage;
        return roll;
    }

    /// <summary>After the hero acts: check for a kill, otherwise the enemy answers.</summary>
    List<string> Continue(List<string> log)
    {
        if (!Foe.IsAlive)
        {
            Over = true;
            HeroWon = true;
            Foe.Hp = 0;

            log.Add("");
            log.Add("The " + Foe.Name + " goes down.");
            Spoils = Loot.Roll(Foe);
            return log;
        }

        log.Add("");
        log.AddRange(EnemyTurn());
        return log;
    }
}
