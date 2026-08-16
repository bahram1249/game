using Moba.Server.Content;
using Moba.Server.Networking;

namespace Moba.Server.Simulation;

public sealed class PlayerState
{
    public required string PlayerId { get; init; }
    public required string Name { get; init; }
    public required string HeroId { get; init; }
    public required int Team { get; init; }
    public SimVec Position { get; set; }
    public float Hp { get; set; }
    public float Mana { get; set; }
    public float MaxHp { get; set; }
    public float MaxMana { get; set; }
    public float Attack { get; set; }
    public float Armor { get; set; }
    public float MagicResist { get; set; }
    public float MoveSpeed { get; set; }
    public float AttackRange { get; set; }
    public float AttackInterval { get; set; }
    public int Gold { get; set; }
    public int Xp { get; set; }
    public int Level { get; set; } = 1;
    public int Kills { get; set; }
    public int Deaths { get; set; }
    public double RespawnTimer { get; set; }
    public bool IsBot { get; set; }
    public int TickOffset { get; set; }
    public string? TargetId { get; set; }
    public double AttackTimer { get; set; }
    public bool IsDead { get; set; }
    public List<string> Inventory { get; } = new();
    public Dictionary<string, float> Statuses { get; } = new();
    public Dictionary<string, float> StatusRemaining { get; } = new();
    public long LastIntentSeq { get; set; }
    public IntentMove? PendingMove { get; set; }

    public void ApplyStats(HeroDefinition def)
    {
        MaxHp = GetStat(def.Stats, "health", 100f);
        Hp = MaxHp;
        MaxMana = GetStat(def.Stats, "mana", 0f);
        Mana = MaxMana;
        Attack = GetStat(def.Stats, "attack", 10f);
        Armor = GetStat(def.Stats, "armor", 0f);
        MagicResist = GetStat(def.Stats, "magicResist", 0f);
        MoveSpeed = GetStat(def.Stats, "moveSpeed", 5f);
        AttackRange = GetStat(def.Stats, "attackRange", 2.5f);
        AttackInterval = GetStat(def.Stats, "attackInterval", 0.9f);
    }

    public void ApplyItemStats(IReadOnlyDictionary<string, double> itemStats)
    {
        if (itemStats.TryGetValue("health", out var h)) MaxHp += (float)h;
        if (itemStats.TryGetValue("mana", out var m)) MaxMana += (float)m;
        if (itemStats.TryGetValue("attack", out var a)) Attack += (float)a;
        if (itemStats.TryGetValue("armor", out var ar)) Armor += (float)ar;
        if (itemStats.TryGetValue("magicResist", out var mr)) MagicResist += (float)mr;
        if (itemStats.TryGetValue("moveSpeed", out var ms)) MoveSpeed += (float)ms;
        if (itemStats.TryGetValue("attackSpeed", out var as_)) AttackInterval /= (1f + (float)as_);
    }

    private static float GetStat(IReadOnlyDictionary<string, double> stats, string key, float fallback)
    {
        return stats.TryGetValue(key, out var v) ? (float)v : fallback;
    }
}
