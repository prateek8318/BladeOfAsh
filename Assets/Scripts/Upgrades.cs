using UnityEngine;

// Cinder shards (dropped by enemies and chests) buy upgrades at the forge (U, or the pause menu).
// Every track has five levels; the third also unlocks a special power.
public static class Upgrades
{
    public const int Shield = 3, Throw = 4, Count = 5, MaxLevel = 5, PerkLevel = 3; // 0-2 are the weapons, in WeaponKind order
    public static int shards;
    public static readonly int[] level = new int[Count];
    static readonly int[] Cost = { 40, 80, 140, 220, 320 };

    public static readonly string[] Names = { "ASHBRAND", "EMBERFANG TWINS", "THUNDERJAW MAUL", "ASHWARD SHIELD", "CALLING RUNE" };
    public static readonly string[] Effects =
    {
        "+12% damage per level", "+12% damage per level", "+12% damage per level",
        "Blocks more damage and widens the parry window", "+15% thrown weapon damage and a faster return",
    };
    public static readonly string[] Perks =
    {
        "Cinder Wave: the last hit of the combo bursts into fire",
        "Bloodwarmth: every enemy struck restores a little health",
        "Stormbite: the overhead swing chains lightning",
        "Repulse: a parry blasts enemies away",
        "Heavy Homecoming: a returning weapon staggers all it hits",
    };

    public static bool Perk(int i) => level[i] >= PerkLevel;
    public static float WeaponMul(WeaponKind k) => 1f + 0.12f * level[(int)k];
    public static float ThrowMul => 1f + 0.15f * level[Throw];
    public static float ReturnSpeed => 1f + 0.1f * level[Throw];
    public static float BlockedDamage => 0.2f - 0.032f * level[Shield]; // share of the damage that gets through a block
    public static float ParryWindow => 0.25f + 0.02f * level[Shield];

    public static int CostOf(int i) => level[i] >= MaxLevel ? -1 : Cost[level[i]];

    public static bool Buy(int i)
    {
        int c = CostOf(i);
        if (c < 0 || shards < c) return false;
        shards -= c;
        level[i]++;
        return true;
    }

    public static void Reset() { shards = 0; System.Array.Clear(level, 0, Count); }

    public static void Store(SaveData d) { d.shards = shards; d.upgrades = (int[])level.Clone(); }

    public static void Load(SaveData d)
    {
        Reset();
        shards = Mathf.Max(0, d.shards);
        if (d.upgrades == null) return; // a save from before upgrades existed
        for (int i = 0; i < Mathf.Min(Count, d.upgrades.Length); i++) level[i] = Mathf.Clamp(d.upgrades[i], 0, MaxLevel);
    }
}
