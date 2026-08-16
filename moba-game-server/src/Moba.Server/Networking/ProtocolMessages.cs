namespace Moba.Server.Networking;

public sealed record JoinMessage(string Name, int Team, string? HeroId = null);

public sealed record IntentMove(float X, float Z);

public sealed record IntentCast(string Slot, float TargetX, float TargetZ);

public sealed record IntentAttack(string TargetId);

public sealed record IntentBuy(string ItemId);

public sealed record IntentSell(string ItemId);

public sealed record IntentRank(string Slot);

public sealed record IntentMessage(
    int Seq,
    IntentMove? Move,
    IntentCast? Cast,
    IntentAttack? Attack,
    IntentBuy? Buy,
    IntentRank? Rank,
    IntentSell? Sell);

public sealed record EntitySnapshot(
    string Id,
    string Type,
    string HeroId,
    string Faction,
    int Team,
    float X,
    float Z,
    float Hp,
    float MaxHp,
    float Mana,
    float MaxMana,
    int Level,
    int Kills,
    int Deaths,
    int AbilityPoints,
    string AbilityRanks);

public sealed record WelcomeMessage(string PlayerId, string HeroId, int TickRate, int Team);

public sealed record SnapshotMessage(
    long Tick,
    int Gold,
    int Xp,
    int Level,
    int AbilityPoints,
    string AbilityRanks,
    int Victory,
    string VictoryReason,
    bool IsFull,
    double MatchTimeLeft,
    IReadOnlyList<EntitySnapshot> Entities,
    IReadOnlyList<string> Removed);

public sealed record ErrorMessage(string Message);
