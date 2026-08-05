using System;
using System.Collections.Generic;
using System.Text;

/// <summary>All randomness in the game goes through here.</summary>
static class Dice
{
    static readonly Random rng = new Random();

    // Ability score method: 6d6, re-roll 1s, keep the highest 4.
    public const int AbilityDiceCount = 6;
    public const int AbilityDiceSides = 6;
    public const int AbilityKeepHighest = 4;

    // true  = a die that rolls a 1 is re-rolled until it isn't a 1 (never keeps a 1)
    // false = each 1 is re-rolled exactly once, and the new value stands
    public static readonly bool RerollOnesRecursively = true;

    public static int Roll(int sides)
    {
        return rng.Next(1, sides + 1);
    }

    public static int Roll(int count, int sides)
    {
        int total = 0;
        for (int i = 0; i < count; i++) total += Roll(sides);
        return total;
    }

    /// <summary>
    /// Rolls a hit die the generous way: anything at or below the die's average
    /// is thrown out and rolled again, so a d10 always lands on 6-10.
    /// </summary>
    public static int RollHitDie(int sides)
    {
        double average = (sides + 1) / 2.0;
        int roll;
        do { roll = Roll(sides); } while (roll < average);
        return roll;
    }

    /// <summary>The lowest result <see cref="RollHitDie"/> can return.</summary>
    public static int LowestHitDieRoll(int sides)
    {
        return (int)Math.Ceiling((sides + 1) / 2.0);
    }

    /// <summary>Inclusive range, for rolling up random monster stats.</summary>
    public static int Between(int min, int max)
    {
        return max <= min ? min : rng.Next(min, max + 1);
    }

    /// <summary>True with the given percent chance.</summary>
    public static bool Chance(int percent)
    {
        return rng.Next(100) < percent;
    }

    public static T Pick<T>(T[] options)
    {
        return options[rng.Next(options.Length)];
    }

    /// <summary>Rolls one ability score: 6d6, re-roll 1s, keep highest 4.</summary>
    public static AbilityRoll RollAbility()
    {
        var result = new AbilityRoll();
        var values = new List<int>();

        for (int i = 0; i < AbilityDiceCount; i++)
        {
            int v = Roll(AbilityDiceSides);
            if (v == 1)
            {
                result.Rerolls++;
                if (RerollOnesRecursively)
                {
                    while (v == 1) v = Roll(AbilityDiceSides);
                }
                else
                {
                    v = Roll(AbilityDiceSides);
                }
            }
            values.Add(v);
        }

        values.Sort();
        values.Reverse(); // highest first

        result.Kept = values.GetRange(0, AbilityKeepHighest).ToArray();
        result.Dropped = values.GetRange(AbilityKeepHighest,
            values.Count - AbilityKeepHighest).ToArray();

        foreach (int v in result.Kept) result.Total += v;
        return result;
    }

    public static string Notation()
    {
        return AbilityDiceCount + "d" + AbilityDiceSides +
               " re-roll 1s, keep highest " + AbilityKeepHighest;
    }
}

/// <summary>The full story of one ability score roll, so it can be shown.</summary>
class AbilityRoll
{
    public int Total;
    public int[] Kept = new int[0];
    public int[] Dropped = new int[0];
    public int Rerolls;

    public string Detail()
    {
        var sb = new StringBuilder();
        sb.Append("kept ").Append(Join(Kept));
        if (Dropped.Length > 0) sb.Append("  dropped ").Append(Join(Dropped));
        if (Rerolls > 0) sb.Append("  (").Append(Rerolls).Append(" one(s) re-rolled)");
        return sb.ToString();
    }

    static string Join(int[] values)
    {
        var parts = new string[values.Length];
        for (int i = 0; i < values.Length; i++) parts[i] = values[i].ToString();
        return string.Join(" ", parts);
    }
}
