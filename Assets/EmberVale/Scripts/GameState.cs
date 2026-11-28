using UnityEngine;

public enum HeroChoice { None, Sword, Amulet }

/// <summary>Story flags that survive scene changes (the "save" of a single run).</summary>
public static class GameState
{
    public static HeroChoice Choice = HeroChoice.None;
    public static bool DragonDefeated;
    public static bool DragonTamed;

    public static void Reset()
    {
        Choice = HeroChoice.None;
        DragonDefeated = false;
        DragonTamed = false;
    }
}
