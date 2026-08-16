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
    public float ManaRegen { get; set; }
    public int Gold { get; set; }
    public int Xp { get; set; }
    public int Level { get; set; } = 1;
    public int AbilityPoints { get; set; }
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

    private float _baseHp;
    private float _baseMana;
    private float _baseAttack;
    private float _baseArmor;
    private float _baseMagicResist;
    private float _baseMoveSpeed;
    private float _baseAttackRange;
    private float _baseAttackInterval;

    private record struct ItemMods(float Hp, float Mana, float Attack, float Armor, float MagicResist, float MoveSpeed, float AttackSpeed, float ManaRegen);
    private ItemMods _itemMods;

    public IReadOnlyDictionary<string, int> AbilityRanks { get; private set; } = new Dictionary<string, int>
    {
        ["q"] = 1, ["w"] = 1, ["e"] = 1, ["r"] = 1,
    };

    public void ApplyStats(HeroDefinition def)
    {
        _baseHp = GetStat(def.Stats, "health", 100f);
        _baseMana = GetStat(def.Stats, "mana", 0f);
        _baseAttack = GetStat(def.Stats, "attack", 10f);
        _baseArmor = GetStat(def.Stats, "armor", 0f);
        _baseMagicResist = GetStat(def.Stats, "magicResist", 0f);
        _baseMoveSpeed = GetStat(def.Stats, "moveSpeed", 5f);
        _baseAttackRange = GetStat(def.Stats, "attackRange", 2.5f);
        _baseAttackInterval = GetStat(def.Stats, "attackInterval", 0.9f);
        RecountStats(resetHp: true, resetMana: true);
    }

    public void LevelUp()
    {
        Level++;
        AbilityPoints++;
        RecountStats(resetHp: false, resetMana: false);
        Hp = MaxHp;
        Mana = MaxMana;
    }

    public bool SpendAbilityPoint(string slot)
    {
        var max = slot is "q" or "w" or "e" ? 5 : 3;
        if (AbilityPoints <= 0 || GetRank(slot) >= max) return false;
        AbilityPoints--;
        var ranks = new Dictionary<string, int>(AbilityRanks) { [slot] = GetRank(slot) + 1 };
        AbilityRanks = ranks;
        return true;
    }

    public int GetRank(string slot) => AbilityRanks.GetValueOrDefault(slot, 1);

    public void ApplyItemStats(IReadOnlyDictionary<string, double> itemStats)
    {
        var prevMaxHp = MaxHp;
        _itemMods.Hp += GetMod(itemStats, "health");
        _itemMods.Mana += GetMod(itemStats, "mana");
        _itemMods.Attack += GetMod(itemStats, "attack");
        _itemMods.Armor += GetMod(itemStats, "armor");
        _itemMods.MagicResist += GetMod(itemStats, "magicResist");
        _itemMods.MoveSpeed += GetMod(itemStats, "moveSpeed");
        _itemMods.AttackSpeed += GetMod(itemStats, "attackSpeed");
        _itemMods.ManaRegen += GetMod(itemStats, "manaRegen");
        RecountStats(resetHp: false, resetMana: false);
        Hp += MaxHp - prevMaxHp;
    }

    public void RemoveItemStats(IReadOnlyDictionary<string, double> itemStats)
    {
        var prevMaxHp = MaxHp;
        _itemMods.Hp -= GetMod(itemStats, "health");
        _itemMods.Mana -= GetMod(itemStats, "mana");
        _itemMods.Attack -= GetMod(itemStats, "attack");
        _itemMods.Armor -= GetMod(itemStats, "armor");
        _itemMods.MagicResist -= GetMod(itemStats, "magicResist");
        _itemMods.MoveSpeed -= GetMod(itemStats, "moveSpeed");
        _itemMods.AttackSpeed -= GetMod(itemStats, "attackSpeed");
        _itemMods.ManaRegen -= GetMod(itemStats, "manaRegen");
        RecountStats(resetHp: false, resetMana: false);
        Hp = MathF.Min(Hp, MaxHp);
    }

    private void RecountStats(bool resetHp, bool resetMana)
    {
        var lvlGain = Level - 1;
        MaxHp = _baseHp + lvlGain * _baseHp * 0.06f + _itemMods.Hp;
        MaxMana = _baseMana + lvlGain * _baseMana * 0.05f + _itemMods.Mana;
        Attack = _baseAttack + lvlGain * _baseAttack * 0.05f + _itemMods.Attack;
        Armor = _baseArmor + lvlGain * _baseArmor * 0.06f + _itemMods.Armor;
        MagicResist = _baseMagicResist + lvlGain * _baseMagicResist * 0.04f + _itemMods.MagicResist;
        MoveSpeed = _baseMoveSpeed + _itemMods.MoveSpeed;
        AttackRange = _baseAttackRange;
        AttackInterval = _baseAttackInterval / (1f + _itemMods.AttackSpeed);
        ManaRegen = (_baseMana > 0f ? _baseMana * 0.04f : 0f) + _itemMods.ManaRegen;
        if (resetHp) Hp = MaxHp;
        if (resetMana) Mana = MaxMana;
    }

    private static float GetMod(IReadOnlyDictionary<string, double> stats, string key) => stats.TryGetValue(key, out var v) ? (float)v : 0f;

    private static float GetStat(IReadOnlyDictionary<string, double> stats, string key, float fallback)
    {
        return stats.TryGetValue(key, out var v) ? (float)v : fallback;
    }
}
