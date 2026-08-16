using Moba.Server.Content;
using Moba.Server.Networking;

namespace Moba.Server.Simulation;

public sealed class MatchSimulation
{
    public const float MapHalf = 28f;
    public const float HeroRespawnDelay = 8f;
    public const float DefaultMatchDuration = 600f;
    public const int KillGoldReward = 250;
    public const int KillXpReward = 150;

    private readonly ContentRegistry _content;
    private readonly MapDefinition _map;
    private readonly WaveDefinition _wave;
    private readonly float _matchDuration;

    private readonly Dictionary<string, PlayerState> _players = new();
    private readonly Dictionary<string, SimEntity> _entities = new();
    private readonly Dictionary<string, List<SimVec>> _lanePaths = new();

    private int _minionSeq;
    private double _matchTime;
    private double _waveElapsed;
    private int _waveIndex;
    public int VictoryTeam { get; private set; } = -1;
    public string? VictoryReason { get; private set; }
    public long TickCount { get; private set; }

    public MatchSimulation(ContentRegistry content, float matchDuration = DefaultMatchDuration)
    {
        _content = content;
        _map = content.Maps.Values.First();
        _wave = content.Waves.Values.First();
        _matchDuration = matchDuration > 0 ? matchDuration : DefaultMatchDuration;
        ParseLanePaths();
        BuildStructures();
    }

    public double MatchTimeRemaining => Math.Max(0, _matchDuration - _matchTime);
    public bool IsOver => VictoryTeam >= 0;

    public IReadOnlyCollection<PlayerState> Players => _players.Values;
    public IReadOnlyCollection<SimEntity> Entities => _entities.Values;
    public int PlayerCount => _players.Count;

    private void ParseLanePaths()
    {
        if (!_map.Gameplay.TryGetValue("lanePaths", out var laneStrs)) return;
        foreach (var laneStr in laneStrs)
        {
            var parts = laneStr.Split(':');
            if (parts.Length != 2) continue;
            var path = new List<SimVec>();
            foreach (var coord in parts[1].Split('|'))
            {
                var xy = coord.Split(',');
                if (xy.Length == 2 && float.TryParse(xy[0], out var x) && float.TryParse(xy[1], out var z))
                {
                    path.Add(new SimVec(x, z));
                }
            }
            _lanePaths[parts[0]] = path;
        }
    }

    private void BuildStructures()
    {
        if (_map.Gameplay.TryGetValue("towerSockets", out var sockets))
        {
            foreach (var socket in sockets)
            {
                var parts = socket.Split(':');
                if (parts.Length != 2) continue;
                var xy = parts[1].Split(',');
                if (xy.Length != 2 || !float.TryParse(xy[0], out var x) || !float.TryParse(xy[1], out var z)) continue;
                var socketName = parts[0];
                var faction = socketName.EndsWith("_blue") ? "blue" : "red";
                var towerType = socketName.Contains("base") ? "base" : socketName.Contains("inner") ? "inner" : "outer";
                var def = _content.Towers[TowerIdFor(towerType)];
                var tower = new TowerState
                {
                    Id = $"tw_{socketName}",
                    Type = "tower",
                    TowerId = def.Id,
                    SocketName = socketName,
                    Faction = faction,
                    Team = faction == "blue" ? 0 : 1,
                    Position = new SimVec(x, z),
                    MaxHp = GetFloat(def.Stats, "health", 2800f),
                    Hp = GetFloat(def.Stats, "health", 2800f),
                    Attack = GetFloat(def.Stats, "damage", 120f),
                    Armor = GetFloat(def.Stats, "armor", 15f),
                    MagicResist = 0f,
                    Range = GetFloat(def.Stats, "range", 8f),
                    AttackInterval = GetFloat(def.Stats, "attackInterval", 0.9f),
                };
                _entities[tower.Id] = tower;
            }
        }

        if (_map.Gameplay.TryGetValue("spawnPoints", out var spawns))
        {
            foreach (var spawn in spawns)
            {
                var parts = spawn.Split(':');
                if (parts.Length != 2) continue;
                var xy = parts[1].Split(',');
                if (xy.Length != 2 || !float.TryParse(xy[0], out var x) || !float.TryParse(xy[1], out var z)) continue;
                var faction = parts[0].Contains("blue") ? "blue" : "red";
                var baseEnt = new BaseState
                {
                    Id = $"base_{faction}",
                    Type = "base",
                    Faction = faction,
                    Team = faction == "blue" ? 0 : 1,
                    Position = new SimVec(x, z),
                    MaxHp = 5000f,
                    Hp = 5000f,
                    Armor = 25f,
                    MagicResist = 15f,
                };
                _entities[baseEnt.Id] = baseEnt;
            }
        }
    }

    private static string TowerIdFor(string type) => type switch
    {
        "inner" => "tower_inner_v1",
        "base" => "tower_base_v1",
        _ => "tower_outer_v1",
    };

    public const int MaxPlayersPerTeam = 5;

    public PlayerState? AddPlayer(string playerId, string name, int team, string? requestedHeroId = null)
    {
        return CreatePlayer(playerId, name, team, requestedHeroId, isBot: false);
    }

    public PlayerState? AddBot(string playerId, string name, int team, string? requestedHeroId = null)
    {
        return CreatePlayer(playerId, name, team, requestedHeroId, isBot: true);
    }

    private PlayerState? CreatePlayer(string playerId, string name, int team, string? requestedHeroId, bool isBot)
    {
        if (team is < 0 or > 1) return null;
        if (_players.Values.Count(p => p.Team == team) >= MaxPlayersPerTeam) return null;

        var heroId = requestedHeroId is not null && _content.Heroes.ContainsKey(requestedHeroId)
            ? requestedHeroId
            : AssignHeroId(team);
        var heroDef = _content.Heroes[heroId];
        var spawn = team == 0 ? new SimVec(-24, -24) : new SimVec(24, 24);
        var player = new PlayerState
        {
            PlayerId = playerId,
            Name = name,
            HeroId = heroDef.Id,
            Team = team,
            Position = spawn,
            IsBot = isBot,
        };
        player.ApplyStats(heroDef);
        _players[playerId] = player;
        _entities[playerId] = new SimEntity
        {
            Id = playerId,
            Type = "hero",
            Faction = team == 0 ? "blue" : "red",
            Team = team,
            Position = spawn,
            MaxHp = player.MaxHp,
            Hp = player.Hp,
            Attack = player.Attack,
            Armor = player.Armor,
            MagicResist = player.MagicResist,
        };
        return player;
    }

    private string AssignHeroId(int team)
    {
        var usedOnTeam = _players.Values.Where(p => p.Team == team).Select(p => p.HeroId).ToHashSet();
        var heroIds = _content.Heroes.Keys.ToList();
        foreach (var id in heroIds)
        {
            if (!usedOnTeam.Contains(id))
            {
                return id;
            }
        }

        return heroIds[0];
    }

    public PlayerState? GetPlayer(string playerId) => _players.GetValueOrDefault(playerId);

    public void ApplyIntent(string playerId, long seq, IntentMove? move, IntentCast? cast, IntentAttack? attack, IntentBuy? buy)
    {
        var player = _players.GetValueOrDefault(playerId);
        if (player is null) return;
        if (seq < player.LastIntentSeq) return;
        player.LastIntentSeq = seq;
        if (move is not null) player.PendingMove = move;
        if (attack is not null) player.TargetId = attack.TargetId;
        if (buy is not null) BuyItem(player, buy.ItemId);
        if (cast is not null) CastAbility(player, cast);
    }

    private void BuyItem(PlayerState player, string itemId)
    {
        if (player.Inventory.Count >= 6) return;
        var item = _content.Items.GetValueOrDefault(itemId);
        if (item is null || player.Gold < item.Price) return;
        player.Gold -= item.Price;
        player.Inventory.Add(itemId);
        player.ApplyItemStats(item.Stats);
    }

    private void CastAbility(PlayerState player, IntentCast cast)
    {
        var ability = GetAbilityForSlot(player.HeroId, cast.Slot);
        if (ability is null) return;
        if (!SpendMana(player, ability.Cost)) return;
        var target = new SimVec(cast.TargetX, cast.TargetZ);
        var radius = ability.Radius ?? 1.5f;
        foreach (var e in _entities.Values)
        {
            if (e.Type == "base" || e.IsDead || e.Team == player.Team) continue;
            var pos = e.Type == "hero" && _players.TryGetValue(e.Id, out var heroPlayer)
                ? heroPlayer.Position
                : e.Position;
            if (pos.DistanceSq(target) > radius * radius) continue;
            var applied = false;
            foreach (var effect in ability.Effects)
            {
                if (effect.Type == "damage")
                {
                    var amount = (float)(effect.Base ?? 10f) + (float)(effect.Scaling ?? 0f) * player.Attack;
                    var damageType = effect.DamageType ?? "magic";
                    e.TakeDamage(amount, damageType);
                    applied = true;
                }
                else if (effect.Type is "slow" or "stun" or "root" or "silence" or "burn" or "mark" or "knockback" or "shield")
                {
                    ApplyStatus(e, effect.Type, (float)(effect.Duration ?? 0f));
                    applied = true;
                }
            }
            if (applied)
            {
                e.LastDamagedBy = player.PlayerId;
                SyncHeroFromEntity(e);
            }
        }
    }

    private void SyncHeroFromEntity(SimEntity e)
    {
        if (_players.TryGetValue(e.Id, out var p))
        {
            p.Hp = e.Hp;
            p.MaxHp = e.MaxHp;
        }
    }

    private static void ApplyStatus(SimEntity e, string type, float duration)
    {
        if (duration <= 0f) return;
        e.Statuses[type] = duration;
    }

    private AbilityDefinition? GetAbilityForSlot(string heroId, string slot)
    {
        var hero = _content.Heroes.GetValueOrDefault(heroId);
        if (hero is null) return null;
        var idx = slot switch { "q" => 0, "w" => 1, "e" => 2, "r" => 3, _ => -1 };
        if (idx < 0 || idx >= hero.Abilities.Count) return null;
        return _content.Abilities.GetValueOrDefault(hero.Abilities[idx]);
    }

    private static bool SpendMana(PlayerState player, CostDefinition cost)
    {
        if (cost.Amount <= 0f) return true;
        if (player.Mana < cost.Amount) return false;
        player.Mana -= (float)cost.Amount;
        return true;
    }

    public void Tick(float delta)
    {
        if (IsOver) return;
        TickCount++;
        _matchTime += delta;
        DecayStatuses(delta);
        UpdatePlayers(delta);
        UpdateBots(delta);
        UpdateRespawns(delta);
        SpawnWaves(delta);
        UpdateMinions(delta);
        UpdateTowers(delta);
        CheckVictory();
    }

    private void UpdateBots(float delta)
    {
        foreach (var player in _players.Values)
        {
            if (!player.IsBot || player.IsDead) continue;
            BotBrain.Drive(this, player, delta);
        }
    }

    private void DecayStatuses(float delta)
    {
        foreach (var e in _entities.Values)
        {
            if (e.Statuses.Count == 0) continue;
            var expired = new List<string>();
            foreach (var kv in e.Statuses)
            {
                e.Statuses[kv.Key] = kv.Value - delta;
                if (e.Statuses[kv.Key] <= 0f) expired.Add(kv.Key);
            }
            foreach (var key in expired) e.Statuses.Remove(key);
        }
    }

    private void UpdatePlayers(float delta)
    {
        foreach (var player in _players.Values)
        {
            if (player.IsDead) continue;
            var ent = _entities[player.PlayerId];
            if (ent.HasStatus("stun") || ent.HasStatus("silence"))
            {
                continue;
            }
            var move = player.PendingMove;
            if (move is not null)
            {
                var dir = new SimVec(move.X, move.Z);
                if (dir.X != 0f || dir.Z != 0f)
                {
                    dir = dir.Normalized();
                    player.Position += dir * (player.MoveSpeed * delta);
                    player.Position = ClampToMap(player.Position);
                    player.TargetId = null;
                }
            }

            if (player.TargetId is not null && _entities.TryGetValue(player.TargetId, out var target))
            {
                if (target.IsDead)
                {
                    player.TargetId = null;
                }
                else if (player.Position.Distance(target.Position) > player.AttackRange)
                {
                    var dir = player.Position.DirectionTo(target.Position);
                    player.Position += dir * (player.MoveSpeed * delta);
                    player.Position = ClampToMap(player.Position);
                }
                else
                {
                    player.AttackTimer += delta;
                    if (player.AttackTimer >= player.AttackInterval)
                    {
                        player.AttackTimer = 0f;
                        var dealt = target.TakeDamage(player.Attack, "physical");
                        target.LastDamagedBy = player.PlayerId;
                        SyncHeroFromEntity(target);
                        if (target.IsDead) HandleKill(target, player);
                    }
                }
            }

            ent.Position = player.Position;
            ent.Hp = player.Hp;
            ent.MaxHp = player.MaxHp;
        }
    }

    private void HandleKill(SimEntity target, PlayerState killer)
    {
        if (target.Type == "minion")
        {
            killer.Gold += (int)((MinionState)target).GoldReward;
            killer.Xp += (int)((MinionState)target).XpReward;
            MaybeLevelUp(killer);
        }
        else if (target.Type == "hero" && _players.TryGetValue(target.Id, out var victim))
        {
            killer.Gold += KillGoldReward;
            killer.Xp += KillXpReward;
            killer.Kills++;
            victim.Deaths++;
            MaybeLevelUp(killer);
            victim.IsDead = true;
            victim.RespawnTimer = HeroRespawnDelay;
            victim.TargetId = null;
            target.IsDead = true;
        }
    }

    private void UpdateRespawns(float delta)
    {
        foreach (var player in _players.Values)
        {
            if (!player.IsDead) continue;
            player.RespawnTimer -= delta;
            if (player.RespawnTimer <= 0f)
            {
                RespawnPlayer(player);
            }
        }
    }

    private void RespawnPlayer(PlayerState player)
    {
        var spawn = player.Team == 0 ? new SimVec(-24, -24) : new SimVec(24, 24);
        player.IsDead = false;
        player.Position = spawn;
        player.Hp = player.MaxHp;
        player.Mana = player.MaxMana;
        player.TargetId = null;
        player.RespawnTimer = 0f;
        if (_entities.TryGetValue(player.PlayerId, out var ent))
        {
            ent.Position = spawn;
            ent.Hp = player.MaxHp;
            ent.IsDead = false;
            ent.Statuses.Clear();
        }
    }

    private void MaybeLevelUp(PlayerState player)
    {
        while (player.Xp >= XpToNext(player.Level))
        {
            player.Xp -= XpToNext(player.Level);
            player.Level++;
            player.MaxHp += 40f;
            player.Hp = player.MaxHp;
        }
    }

    private static int XpToNext(int level) => 100 + 60 * (level - 1);

    private void SpawnWaves(float delta)
    {
        _waveElapsed += delta;
        if (_waveIndex == 0 && _waveElapsed < _wave.FirstSpawnTime) return;
        if (_waveIndex > 0 && _waveElapsed < _wave.Interval) return;
        _waveElapsed = 0f;

        foreach (var lane in _wave.Lanes)
        {
            foreach (var minionId in lane.Composition)
            {
                SpawnMinion(minionId, lane.Lane, "blue");
                SpawnMinion(minionId, lane.Lane, "red");
            }
        }
        _waveIndex++;
    }

    private void SpawnMinion(string minionId, string laneName, string faction)
    {
        if (!_content.Minions.TryGetValue(minionId, out var def)) return;
        var path = _lanePaths.GetValueOrDefault(laneName);
        if (path is null || path.Count == 0) return;
        var reversed = faction == "red" ? path.AsEnumerable().Reverse().ToList() : path;
        var start = reversed.First();
        var minion = new MinionState
        {
            Id = $"mn_{faction}_{laneName}_{++_minionSeq}",
            Type = "minion",
            MinionId = def.Id,
            Faction = faction,
            Team = faction == "blue" ? 0 : 1,
            Position = start,
            LanePath = reversed,
            PathIndex = 0,
            MaxHp = GetFloat(def.Stats, "health", 100f),
            Hp = GetFloat(def.Stats, "health", 100f),
            Attack = GetFloat(def.Stats, "attack", 10f),
            Armor = GetFloat(def.Stats, "armor", 0f),
            MagicResist = 0f,
            AttackRange = GetFloat(def.Stats, "attackRange", 1.5f),
            AttackInterval = GetFloat(def.Stats, "attackInterval", 1f),
            GoldReward = GetFloat(def.Stats, "goldReward", 18f),
            XpReward = GetFloat(def.Stats, "xpReward", 25f),
        };
        _entities[minion.Id] = minion;
    }

    private void UpdateMinions(float delta)
    {
        foreach (var minion in _entities.Values.OfType<MinionState>())
        {
            if (minion.IsDead) continue;
            if (minion.TargetId is not null && _entities.TryGetValue(minion.TargetId, out var t))
            {
                if (t.IsDead || t.Type == "base")
                {
                    minion.TargetId = null;
                }
                else if (minion.Position.Distance(t.Position) <= minion.AttackRange)
                {
                    minion.AttackTimer += delta;
                    if (minion.AttackTimer >= minion.AttackInterval)
                    {
                        minion.AttackTimer = 0f;
                        t.TakeDamage(minion.Attack, "physical");
                        t.LastDamagedBy = null;
                        if (t.IsDead && t.Type == "minion")
                        {
                            _entities.Remove(t.Id);
                        }
                    }
                    continue;
                }
            }

            if (minion.TargetId is null)
            {
                minion.TargetId = FindNearestEnemy(minion, allowBase: false)?.Id;
            }
            if (minion.TargetId is null || !_entities.ContainsKey(minion.TargetId))
            {
                MoveAlongPath(minion, delta);
            }
        }
    }

    private void MoveAlongPath(MinionState minion, float delta)
    {
        if (minion.PathIndex >= minion.LanePath.Count) return;
        var waypoint = minion.LanePath[minion.PathIndex];
        if (minion.Position.Distance(waypoint) < 1f)
        {
            minion.PathIndex++;
            if (minion.PathIndex >= minion.LanePath.Count) return;
            waypoint = minion.LanePath[minion.PathIndex];
        }
        minion.Position += minion.Position.DirectionTo(waypoint) * (GetFloat(GetMinionStats(minion.MinionId), "moveSpeed", 3f) * delta);
    }

    private Dictionary<string, double> GetMinionStats(string minionId)
    {
        var stats = _content.Minions.GetValueOrDefault(minionId)?.Stats;
        return stats is null ? new Dictionary<string, double>() : new Dictionary<string, double>(stats);
    }

    private void UpdateTowers(float delta)
    {
        foreach (var tower in _entities.Values.OfType<TowerState>())
        {
            if (tower.IsDead) continue;
            var target = tower.TargetId is not null && _entities.TryGetValue(tower.TargetId, out var ct) && !ct.IsDead ? ct : null;
            if (target is null || tower.Position.Distance(target.Position) > tower.Range)
            {
                tower.TargetId = FindNearestEnemy(tower, allowBase: false)?.Id;
                if (tower.TargetId is not null) _entities.TryGetValue(tower.TargetId, out target);
            }
            if (target is null || tower.Position.Distance(target.Position) > tower.Range) continue;
            tower.AttackTimer += delta;
            if (tower.AttackTimer >= tower.AttackInterval)
            {
                tower.AttackTimer = 0f;
                target.TakeDamage(tower.Attack, "physical");
                if (target.IsDead && target.Type == "minion")
                {
                    _entities.Remove(target.Id);
                }
            }
        }
    }

    private SimEntity? FindNearestEnemy(SimEntity self, bool allowBase)
    {
        SimEntity? best = null;
        var bestDist = float.MaxValue;
        foreach (var e in _entities.Values)
        {
            if (e.Id == self.Id || e.IsDead || e.Team == self.Team || e.Type == "hero") continue;
            if (!allowBase && e.Type == "base") continue;
            var d = self.Position.DistanceSq(e.Position);
            if (d < bestDist)
            {
                bestDist = d;
                best = e;
            }
        }
        return best;
    }

    private void CheckVictory()
    {
        foreach (var baseEnt in _entities.Values.Where(e => e.Type == "base"))
        {
            if (baseEnt.IsDead)
            {
                VictoryTeam = 1 - baseEnt.Team;
                VictoryReason = "base_destroyed";
                return;
            }
        }

        if (MatchTimeRemaining <= 0)
        {
            var blue = StructureHealth(0);
            var red = StructureHealth(1);
            if (blue > red)
            {
                VictoryTeam = 0;
                VictoryReason = "time_expired";
            }
            else if (red > blue)
            {
                VictoryTeam = 1;
                VictoryReason = "time_expired";
            }
            else
            {
                VictoryTeam = 0;
                VictoryReason = "time_expired";
            }
        }
    }

    private float StructureHealth(int team)
    {
        return _entities.Values
            .Where(e => e.Type is "tower" or "base" && e.Team == team)
            .Sum(e => e.Hp);
    }

    public bool IsPlayerAlive(string playerId)
    {
        var p = _players.GetValueOrDefault(playerId);
        return p is not null && !p.IsDead;
    }

    public bool TryCastBotAbility(PlayerState caster, string slot, SimEntity? target)
    {
        if (caster is null || caster.IsDead) return false;
        var ability = GetAbilityForSlot(caster.HeroId, slot);
        if (ability is null || !SpendMana(caster, ability.Cost)) return false;
        var targetPos = target is null ? caster.Position : target.Position;
        var radius = ability.Radius ?? 1.5f;
        foreach (var e in _entities.Values)
        {
            if (e.Type == "base" || e.IsDead || e.Team == caster.Team) continue;
            var pos = e.Type == "hero" && _players.TryGetValue(e.Id, out var hp) ? hp.Position : e.Position;
            if (pos.DistanceSq(targetPos) > radius * radius) continue;
            foreach (var effect in ability.Effects)
            {
                if (effect.Type == "damage")
                {
                    var amount = (float)(effect.Base ?? 10f) + (float)(effect.Scaling ?? 0f) * caster.Attack;
                    e.TakeDamage(amount, effect.DamageType ?? "magic");
                    e.LastDamagedBy = caster.PlayerId;
                    if (e.Type == "hero" && _players.TryGetValue(e.Id, out var victim))
                    {
                        victim.Hp = e.Hp;
                        victim.MaxHp = e.MaxHp;
                        if (e.IsDead && !victim.IsDead)
                        {
                            HandleKill(e, caster);
                        }
                    }
                    else
                    {
                        SyncHeroFromEntity(e);
                    }
                }
                else if (effect.Type is "slow" or "stun" or "root" or "silence" or "burn" or "mark" or "knockback" or "shield")
                {
                    ApplyStatus(e, effect.Type, (float)(effect.Duration ?? 0f));
                }
            }
        }
        return true;
    }

    public SimEntity? FindBotEnemy(PlayerState bot, float range)
    {
        SimEntity? best = null;
        var bestDist = float.MaxValue;
        foreach (var e in _entities.Values)
        {
            if (e.Id == bot.PlayerId || e.IsDead || e.Team == bot.Team || e.Type == "base") continue;
            var pos = e.Type == "hero" && _players.TryGetValue(e.Id, out var hp) ? hp.Position : e.Position;
            var d = bot.Position.DistanceSq(pos);
            if (d < bestDist)
            {
                bestDist = d;
                best = e;
            }
        }
        if (best is not null && MathF.Sqrt(bestDist) <= range) return best;
        return null;
    }

    public void BotAttackHero(PlayerState bot, SimEntity target)
    {
        var dealt = target.TakeDamage(bot.Attack, "physical");
        target.LastDamagedBy = bot.PlayerId;
        if (target.Type == "hero" && _players.TryGetValue(target.Id, out var victim))
        {
            victim.Hp = target.Hp;
            victim.MaxHp = target.MaxHp;
            if (target.IsDead && !victim.IsDead)
            {
                HandleKill(target, bot);
                SyncHeroFromEntity(target);
            }
        }
        _ = dealt;
    }

    private static SimVec ClampToMap(SimVec v)
    {
        return new SimVec(MathF.Max(-MapHalf, MathF.Min(MapHalf, v.X)), MathF.Max(-MapHalf, MathF.Min(MapHalf, v.Z)));
    }

    private static float GetFloat(IReadOnlyDictionary<string, double> stats, string key, float fallback)
    {
        return stats.TryGetValue(key, out var v) ? (float)v : fallback;
    }
}
