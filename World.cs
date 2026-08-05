using System;
using System.Collections.Generic;

class Room
{
    public string Id;
    public string Name;
    public string Description;

    public int Xp;              // awarded the first time you arrive
    public int DangerPercent;   // chance of an encounter when you walk in
    public int Threat;          // added to your level when rolling an encounter

    public bool Safe;           // no fighting here, and you can rest properly
    public bool HasShop;
    public bool HasInn;
    public bool IsBossRoom;
    public bool BossBeaten;

    public readonly Dictionary<string, string> Exits = new Dictionary<string, string>();

    // Whatever has been dropped here and not picked up yet.
    public readonly List<Item> Ground = new List<Item>();
    public int GroundGold;
}

/// <summary>
/// The map. One hub with two safe places above ground, and a stair that goes
/// down five levels to whatever has been counting.
/// </summary>
static class World
{
    public const string Start = "clearing";
    public const string BossRoom = "throne";

    public static Dictionary<string, Room> Build()
    {
        var map = new Dictionary<string, Room>();

        // --- above ground -----------------------------------------------------
        Add(map, Room("clearing", "A Quiet Clearing", 50, 30, 0,
            "Grass, damp with morning. Paths lead off in every direction, and a\n" +
            "mossy stair drops east into the dark.",
            "north", "village", "west", "camp", "south", "hollow", "east", "stairtop"));

        Room village = Room("village", "Village Edge", 150, 0, 0,
            "A dozen crooked roofs. Nobody meets your eye, but a lantern has been\n" +
            "left burning for you on the well. There is a trader here, and an inn.",
            "south", "clearing");
        village.Safe = true;
        village.HasShop = true;
        village.HasInn = true;
        Add(map, village);

        Room camp = Room("camp", "Hunter's Camp", 100, 0, 0,
            "Cold ashes, a stretched hide, and a good view of the tree line.\n" +
            "Nothing comes at you here.",
            "east", "clearing");
        camp.Safe = true;
        Add(map, camp);

        Add(map, Room("hollow", "The Sunken Hollow", 200, 45, 1,
            "The ground gives underfoot. Something has been dragging things down\n" +
            "here and not bringing them back.",
            "north", "clearing"));

        // --- the descent --------------------------------------------------------
        Add(map, Room("stairtop", "The Mossy Stair", 250, 40, 1,
            "The steps go down further than they should. Something below is\n" +
            "patient, and counting.",
            "west", "clearing", "down", "undercroft"));

        Add(map, Room("undercroft", "The Undercroft", 400, 50, 1,
            "Dressed stone, and older stone under that. Your breath shows.",
            "up", "stairtop", "down", "gallery"));

        Add(map, Room("gallery", "The Flooded Gallery", 600, 55, 2,
            "Ankle deep and rising. Faces have been carved along the waterline,\n" +
            "all of them looking the same way. East, there is a collapsed shaft.",
            "up", "undercroft", "down", "boneyard", "east", "shaft"));

        Add(map, Room("shaft", "The Collapsed Shaft", 900, 70, 3,
            "Whatever fell down here fell a long way, and landed on the last\n" +
            "thing that fell down here. There is a great deal worth taking.",
            "west", "gallery"));

        Add(map, Room("boneyard", "The Boneyard", 800, 60, 2,
            "Stacked, sorted, and labelled. Someone keeps records down here.",
            "up", "gallery", "down", "deepdoor"));

        Add(map, Room("deepdoor", "The Deep Door", 1200, 65, 3,
            "A door of black iron, ajar, as though you were expected at this hour.",
            "up", "boneyard", "down", "throne"));

        // Threat 1, not 4: the boss is already a hard fight at your own level,
        // and the room's threat is added on top when it is rolled.
        Room throne = Room("throne", "The Counting Room", 2000, 0, 1,
            "A high vault, and a chair, and a ledger the size of a table. The\n" +
            "tally on the open page is one short.",
            "up", "deepdoor");
        throne.IsBossRoom = true;
        Add(map, throne);

        return map;
    }

    static Room Room(string id, string name, int xp, int danger, int threat,
                     string description, params string[] exits)
    {
        var r = new Room();
        r.Id = id;
        r.Name = name;
        r.Xp = xp;
        r.DangerPercent = danger;
        r.Threat = threat;
        r.Description = description;

        for (int i = 0; i + 1 < exits.Length; i += 2)
            r.Exits[exits[i]] = exits[i + 1];

        return r;
    }

    static void Add(Dictionary<string, Room> map, Room room)
    {
        map[room.Id] = room;
    }

    /// <summary>Long form of a direction word, or null if it isn't one.</summary>
    public static string Direction(string word)
    {
        switch (word)
        {
            case "n": case "north": return "north";
            case "s": case "south": return "south";
            case "e": case "east":  return "east";
            case "w": case "west":  return "west";
            case "u": case "up":    return "up";
            case "d": case "down":  return "down";
        }
        return null;
    }
}
