namespace Moba.Server.Simulation;

public class SimEntity
{
    public required string Id { get; init; }
    public required string Type { get; init; }
    public required string Faction { get; init; }
    public required int Team { get; init; }
    public SimVec Position { get; set; }
    public float Hp { get; set; }
    public float MaxHp { get; set; }
    public float Attack { get; set; }
    public float Armor { get; set; }
    public float MagicResist { get; set; }
    public bool IsDead { get; set; }
    public string? LastDamagedBy { get; set; }
    public Dictionary<string, float> Statuses { get; set; } = new();

    public bool HasStatus(string type)
    {
        if (!Statuses.TryGetValue(type, out var remaining)) return false;
        return remaining > 0f;
    }

    public float TakeDamage(float amount, string damageType)
    {
        if (IsDead || amount <= 0f) return 0f;
        var dealt = damageType switch
        {
            "magic" => amount * (100f / (100f + MathF.Max(MagicResist, 0f))),
            "true" => amount,
            _ => amount * (100f / (100f + MathF.Max(Armor, 0f))),
        };
        Hp = MathF.Max(Hp - dealt, 0f);
        if (Hp <= 0f) IsDead = true;
        return dealt;
    }
}

public sealed class MinionState : SimEntity
{
    public required string MinionId { get; init; }
    public List<SimVec> LanePath { get; init; } = new();
    public int PathIndex { get; set; }
    public float AttackRange { get; set; }
    public float AttackInterval { get; set; }
    public double AttackTimer { get; set; }
    public string? TargetId { get; set; }
    public float GoldReward { get; set; }
    public float XpReward { get; set; }
}

public sealed class MonsterState : SimEntity
{
    public required string MonsterId { get; init; }
    public required string CampId { get; init; }
    public required string CampName { get; init; }
    public required string Buff { get; init; }
    public SimVec CampAnchor { get; set; }
    public float AlertRadius { get; set; }
    public float AttackRange { get; set; }
    public float AttackInterval { get; set; }
    public double AttackTimer { get; set; }
    public string? TargetId { get; set; }
    public float GoldReward { get; set; }
    public float XpReward { get; set; }
    public double LeashTimer { get; set; }
    public const double MaxLeash = 6f;
}

public sealed class TowerState : SimEntity
{
    public required string TowerId { get; init; }
    public required string SocketName { get; init; }
    public float Range { get; set; }
    public float AttackInterval { get; set; }
    public double AttackTimer { get; set; }
    public string? TargetId { get; set; }
}

public sealed class BaseState : SimEntity
{
}
