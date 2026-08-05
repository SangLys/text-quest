# TEXT QUEST

A text based D&D-style RPG in a self-scaling WinForms window. Roll a character,
descend five levels of a stair that goes further than it should, and find out
what has been counting.

Double-click `TextQuest.exe` to play. No installer, no runtime download.

## Running it on a new machine

The game targets .NET Framework 4.x, which ships with Windows, so:

- **To play:** double-click `TextQuest.exe`.
- **To build:** `powershell -File build.ps1` — compiles every `.cs` file with the
  C# compiler already in `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\`.
  No .NET SDK and no Visual Studio required.

## Playing

The main menu takes arrow keys, `1`-`4`, or the mouse. Character creation runs
name and gender, then class, then ability scores, then a confirmation.

In the world, type commands at the `>` prompt:

| Command | What it does |
| --- | --- |
| `north` / `south` / `east` / `west` / `up` / `down` | move (`n`/`s`/`e`/`w`/`u`/`d`) |
| `look` | describe where you are |
| `gear` or `i` | inventory overlay - equip and swap kit |
| `equip <item>` / `unequip <slot>` | change gear by name |
| `use <item>` | drink a potion |
| `spells` / `cast <spell>` | your spell list, and casting |
| `sheet` | full character sheet |
| `hunt` | go looking for a fight |
| `take` | pick up everything on the ground |
| `shop` | buy and sell (village only) |
| `sleep` | a bed at the inn, 15g (village only) |
| `rest` | camp where you stand - partial, and risky |
| `save` | write a save file into `saves/` |

In a fight: `attack`, `cast <spell>`, `defend`, `use <item>`, `flee`.

Testing commands: `xp <n>`, `gold <n>`, `damage <n>`, and `kill` to end a fight
instantly.

## The rules

Combat follows D&D 5e closely.

- **Attacks** are d20 + ability modifier + proficiency against armour class. A
  natural 20 always hits and rolls the damage dice twice; a natural 1 always
  misses.
- **Ability scores** are 6d6, re-rolling any 1 until it isn't a 1, keeping the
  highest four. Generous on purpose - it averages 18.75.
- **Hit points** are always rolled on the class hit die, including at 1st level,
  and any roll at or below the die's average is thrown out and rolled again. A
  d12 barbarian always gains 7-12 before their CON modifier.
- **Extra Attack** arrives at levels 5, 11 and 17 for weapon classes. Casters
  instead add a damage die to their spells at those levels.
- **Armour** adds AC, and heavy armour caps how much DEX you can add.
- **Spells** are single target only.

Enemies are rolled fresh every encounter from a template plus a random trait,
then scaled to your level, so no two goblins are alike. Casters lead with magic
and fall back on their claws when the mana runs out; melee and ranged enemies
never cast at all.

## The map

```
                     camp -- clearing -- stairtop
                               |  \          |
                          village  hollow  undercroft
                                               |
                                gallery -- shaft
                                   |
                                boneyard
                                   |
                                deepdoor
                                   |
                            throne (the boss)
```

The village is safe and has the shop and inn. Danger and enemy level both rise
as you descend.

## The code

| File | What lives there |
| --- | --- |
| `Game.cs` | the window shell: screen scaling, screen switching, `Main` |
| `MainMenu.cs` | `GameScreen` base class, the `MenuList` widget, main menu |
| `Creator.cs` | the four character creation steps |
| `Character.cs` | abilities, classes, levels, XP, equipment, saves |
| `Dice.cs` | every random roll in the game |
| `Items.cs` | the item model and the catalogue |
| `Spells.cs` | the spell model and the spell list |
| `Enemy.cs` | monster templates, traits, scaling, loot tables |
| `Combat.cs` | the fight engine |
| `World.cs` | the map |
| `Screens.cs` | the play screen, load screen, settings |
| `Sidebar.cs` | the HP / mana / XP status column |
| `Inventory.cs` | the equipment overlay |
| `Shop.cs` | the trader, and buy/sell rules |
| `Victory.cs` | the ending |

Tuning knobs worth knowing: `Config` at the top of `Game.cs` (window title and
size), the ability score method in `Dice.cs`, the class table in `Character.cs`,
and the loot tables at the bottom of `Enemy.cs`.
