using Moba.Server.Content;
using Moba.Server.Networking;

namespace Moba.Server.Simulation;

public sealed class MatchSimulation
{
    public const float MapHalfDefault = 28f;
    public const float HeroRespawnDelay = 8f;
    public const float DefaultMatchDuration = 600f;
    public const int KillGoldReward = 250;
    public const int KillXpReward = 150;
    public const float PassiveGoldPerSecond = 2f;
    public const float SharedXpRadius = 12f;
    public const int TowerKillGoldReward = 150;
    public const int TowerKillXpReward = 100;
    public const int BaseKillGoldReward = 300;
    public const int BaseKillXpReward = 150;

    private readonly ContentRegistry _content;
    private readonly MapDefinition _map;
    private readonly WaveDefinition _wave;
    private readonly float _matchDuration;

    private readonly Dictionary<string, PlayerState> _players = new();
    private readonly Dictionary<string, SimEntity> _entities = new();
    private readonly Dictionary<string, List<SimVec>> _lanePaths = new();
    private readonly List<CampSpawn> _camps = new();
    private readonly Dictionary<int, SimVec> _teamSpawns = new();

    public float MapHalf { get; }

    public BoundRect? WorldBounds => _map.Bounds?.World;
    public BoundRect? PlayableBounds => _map.Bounds?.Playable;
    public CameraBoundsDefinition? CameraBounds => _map.Bounds?.Camera;

    private sealed class CampSpawn
    {
        public CampSpawn(string campId, string name, SimVec position, JungleCampDefinition def)
        {
            CampId = campId;
            Name = name;
            Position = position;
            Def = def;
            RespawnTimer = (float)def.RespawnInterval;
        }

        public string CampId { get; }
        public string Name { get; }
        public SimVec Position { get; }
        public JungleCampDefinition Def { get; }
        public float RespawnTimer { get; set; }
    }

    private int _minionSeq;
    private int _campSeq;
    private double _matchTime;
    private double _waveElapsed;
    private double _goldElapsed;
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
        MapHalf = _map.MapSize is { } size && size.Width is { } w && size.Depth is { } d
            ? MathF.Min((float)w, (float)d) / 2f
            : MapHalfDefault;
        ParseLanePaths();
        BuildStructures();
        BuildJungleCamps();
    }

    public MatchSimulation(ContentRegistry content, string mapId, float matchDuration = DefaultMatchDuration)
    {
        _content = content;
        _map = content.Maps.GetValueOrDefault(mapId) ?? content.Maps.Values.First();
        _wave = content.Waves.Values.First();
        _matchDuration = matchDuration > 0 ? matchDuration : DefaultMatchDuration;
        MapHalf = _map.MapSize is { } size && size.Width is { } w && size.Depth is { } d
            ? MathF.Min((float)w, (float)d) / 2f
            : MapHalfDefault;
        ParseLanePaths();
        BuildStructures();
        BuildJungleCamps();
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
                var team = faction == "blue" ? 0 : 1;
                // Per-map hero spawn (used for CreatePlayer/RespawnPlayer).
                if (!_teamSpawns.ContainsKey(team))
                {
                    _teamSpawns[team] = new SimVec(x, z);
                }
                var baseEnt = new BaseState
                {
                    Id = $"base_{faction}",
                    Type = "base",
                    Faction = faction,
                    Team = team,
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

    private SimVec TeamSpawn(int team)
    {
        // 1) Per-team override (map.heroSpawnPoints)
        if (_map.HeroSpawnPoints is not null && _map.HeroSpawnPoints.TryGetValue(team.ToString(), out var overrideStr))
        {
            var xy = overrideStr.Split(',');
            if (xy.Length == 2 && float.TryParse(xy[0], out var ox) && float.TryParse(xy[1], out var oz))
            {
                return new SimVec(ox, oz);
            }
        }
        // 2) Per-map spawn point parsed from gameplay.spawnPoints
        if (_teamSpawns.TryGetValue(team, out var pos))
        {
            return pos;
        }
        // 3) Classic corners fallback derived from map half-size
        var corner = MapHalf * 0.85f;
        return team == 0 ? new SimVec(-corner, -corner) : new SimVec(corner, corner);
    }

    private static string TowerIdFor(string type) => type switch
    {
        "inner" => "tower_inner_v1",
        "base" => "tower_base_v1",
        _ => "tower_outer_v1",
    };

    private void BuildJungleCamps()
    {
        if (!_map.Gameplay.TryGetValue("jungleSpawns", out var spawns)) return;
        foreach (var spawn in spawns)
        {
            var parts = spawn.Split(':');
            if (parts.Length < 3) continue;
            var campId = parts[0];
            var campName = parts[1];
            var xy = parts[2].Split(',');
            if (xy.Length != 2 || !float.TryParse(xy[0], out var x) || !float.TryParse(xy[1], out var z)) continue;
            var def = _content.JungleCamps.GetValueOrDefault(campId);
            if (def is null) continue;
            var anchor = new SimVec(x, z);
            _camps.Add(new CampSpawn(campId, campName, anchor, def));
            SpawnCampMonsters(campName, def, anchor);
        }
    }

    private void SpawnCampMonsters(string campName, JungleCampDefinition def, SimVec anchor)
    {
        foreach (var monsterId in def.Composition)
        {
            if (!_content.Monsters.TryGetValue(monsterId, out var mdef)) continue;
            var offset = _campSeq % 3;
            var pos = new SimVec(
                anchor.X + (offset == 0 ? 1f : -1f),
                anchor.Z + (offset == 2 ? 1f : -1f));
            var monster = new MonsterState
            {
                Id = $"jc_{campName}_{++_campSeq}",
                Type = "monster",
                Faction = "neutral",
                Team = 2,
                MonsterId = mdef.Id,
                CampId = def.Id,
                CampName = campName,
                Buff = def.Buff ?? "",
                Position = pos,
                CampAnchor = pos,
                AlertRadius = 6f,
                MaxHp = GetFloat(mdef.Stats, "health", 400f),
                Hp = GetFloat(mdef.Stats, "health", 400f),
                Attack = GetFloat(mdef.Stats, "attack", 30f),
                Armor = GetFloat(mdef.Stats, "armor", 10f),
                MagicResist = GetFloat(mdef.Stats, "magicResist", 5f),
                AttackRange = GetFloat(mdef.Stats, "attackRange", 1.5f),
                AttackInterval = GetFloat(mdef.Stats, "attackInterval", 1.2f),
                GoldReward = GetFloat(mdef.Stats, "goldReward", 60f),
                XpReward = GetFloat(mdef.Stats, "xpReward", 45f),
            };
            _entities[monster.Id] = monster;
        }
    }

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
        var spawn = TeamSpawn(team);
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

    public void ApplyIntent(string playerId, long seq, IntentMove? move, IntentCast? cast, IntentAttack? attack, IntentBuy? buy, IntentRank? rank = null, IntentSell? sell = null)
    {
        var player = _players.GetValueOrDefault(playerId);
        if (player is null) return;
        if (seq < player.LastIntentSeq) return;
        player.LastIntentSeq = seq;
        if (move is not null) player.PendingMove = move;
        if (attack is not null) player.TargetId = attack.TargetId;
        if (buy is not null) BuyItem(player, buy.ItemId);
        if (sell is not null) SellItem(player, sell.ItemId);
        if (rank is not null) player.SpendAbilityPoint(rank.Slot);
        if (cast is not null) CastAbility(player, cast);
    }

    private void BuyItem(PlayerState player, string itemId)
    {
        if (player.Inventory.Count >= 6) return;
        var item = _content.Items.GetValueOrDefault(itemId);
        if (item is null) return;
        var componentCost = 0;
        var owned = new HashSet<string>();
        if (item.BuildsFrom is not null)
        {
            foreach (var componentId in item.BuildsFrom)
            {
                if (!player.Inventory.Remove(componentId))
                {
                    foreach (var id in owned) player.Inventory.Add(id);
                    return;
                }
                owned.Add(componentId);
                if (_content.Items.TryGetValue(componentId, out var comp)) componentCost += comp.Price;
            }
        }
        var netCost = Math.Max(item.Price - componentCost, 0);
        if (player.Gold < netCost)
        {
            foreach (var id in owned) player.Inventory.Add(id);
            return;
        }
        player.Gold -= netCost;
        player.Inventory.Add(itemId);
        player.ApplyItemStats(item.Stats);
    }

    public bool SellItem(PlayerState player, string itemId)
    {
        if (player is null || !player.Inventory.Contains(itemId)) return false;
        var item = _content.Items.GetValueOrDefault(itemId);
        if (item is null) return false;
        var sellPrice = item.SellPrice ?? (int)(item.Price * 0.7f);
        player.Inventory.Remove(itemId);
        player.RemoveItemStats(item.Stats);
        player.Gold += sellPrice;
        return true;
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
                    var rankMult = RankMult(player.GetRank(cast.Slot));
                    var amount = ((float)(effect.Base ?? 10f) + (float)(effect.Scaling ?? 0f) * player.Attack) * rankMult;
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
                if (e.IsDead && e.Type == "hero" && _players.TryGetValue(e.Id, out var victim))
                {
                    HandleKill(e, player);
                }
                else if (e.IsDead && e.Type is "minion" or "monster" or "tower" or "base")
                {
                    HandleKill(e, player);
                }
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
        ApplyManaRegen(delta);
        ApplyPassiveGold(delta);
        UpdatePlayers(delta);
        UpdateBots(delta);
        UpdateRespawns(delta);
        SpawnWaves(delta);
        UpdateMinions(delta);
        UpdateMonsters(delta);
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
            ShareHeroKillRewards(target.Position, killer.Team, killer.PlayerId);
            victim.IsDead = true;
            victim.RespawnTimer = HeroRespawnDelay;
            victim.TargetId = null;
            target.IsDead = true;
        }
        else if (target.Type == "tower")
        {
            killer.Gold += TowerKillGoldReward;
            killer.Xp += TowerKillXpReward;
            killer.Kills++;
            MaybeLevelUp(killer);
        }
        else if (target.Type is "monster" or "jungle")
        {
            var monster = (MonsterState)target;
            killer.Gold += (int)monster.GoldReward;
            killer.Xp += (int)monster.XpReward;
            MaybeLevelUp(killer);
            if (monster.Buff.Length > 0)
            {
                killer.Statuses[monster.Buff] = 30f;
            }
        }
        else if (target.Type == "base")
        {
            killer.Gold += BaseKillGoldReward;
            killer.Xp += BaseKillXpReward;
            MaybeLevelUp(killer);
        }
    }

    private void ShareHeroKillRewards(SimVec killPos, int killerTeam, string killerId)
    {
        foreach (var ally in _players.Values)
        {
            if (ally.Team != killerTeam || ally.PlayerId == killerId || ally.IsDead) continue;
            if (ally.Position.DistanceSq(killPos) > SharedXpRadius * SharedXpRadius) continue;
            ally.Gold += KillGoldReward / 3;
            ally.Xp += KillXpReward / 2;
            MaybeLevelUp(ally);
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
        var spawn = TeamSpawn(player.Team);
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
            player.LevelUp();
        }
    }

    private static int XpToNext(int level) => 100 + 60 * (level - 1);

    private void ApplyManaRegen(float delta)
    {
        foreach (var player in _players.Values)
        {
            if (player.IsDead) continue;
            player.Mana = MathF.Min(player.MaxMana, player.Mana + player.ManaRegen * delta);
        }
    }

    private void ApplyPassiveGold(float delta)
    {
        _goldElapsed += delta;
        if (_goldElapsed < 1f) return;
        _goldElapsed = 0f;
        foreach (var player in _players.Values)
        {
            if (player.IsDead) continue;
            player.Gold += (int)PassiveGoldPerSecond;
        }
    }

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

    private void UpdateMonsters(float delta)
    {
        foreach (var monster in _entities.Values.OfType<MonsterState>())
        {
            if (monster.IsDead) continue;

            // Leash: too far from camp -> reset and heal.
            if (monster.LeashTimer > 0f) monster.LeashTimer -= delta;
            if (monster.TargetId is not null && monster.Position.DistanceSq(monster.CampAnchor) > (monster.AlertRadius * 2f) * (monster.AlertRadius * 2f))
            {
                monster.TargetId = null;
                monster.Position = monster.CampAnchor;
                monster.Hp = monster.MaxHp;
                monster.LeashTimer = 0f;
            }

            if (monster.TargetId is not null && _entities.TryGetValue(monster.TargetId, out var t))
            {
                if (t.IsDead)
                {
                    monster.TargetId = null;
                }
                else if (monster.Position.Distance(t.Position) <= monster.AttackRange)
                {
                    monster.AttackTimer += delta;
                    if (monster.AttackTimer >= monster.AttackInterval)
                    {
                        monster.AttackTimer = 0f;
                        t.TakeDamage(monster.Attack, "physical");
                        t.LastDamagedBy = monster.Id;
                        if (t.Type == "hero" && _players.TryGetValue(t.Id, out var hp))
                        {
                            hp.Hp = t.Hp;
                        }
                    }
                    continue;
                }
                else
                {
                    var dir = monster.Position.DirectionTo(t.Position);
                    monster.Position += dir * (2.6f * delta);
                }
            }

            if (monster.TargetId is null)
            {
                monster.TargetId = FindNearbyEnemy(monster, monster.AlertRadius)?.Id;
                if (monster.TargetId is not null)
                {
                    monster.LeashTimer = MonsterState.MaxLeash;
                }
            }
        }

        // Respawn dead camps after interval.
        RespawnJungleCamps(delta);
    }

    private void RespawnJungleCamps(float delta)
    {
        foreach (var camp in _camps)
        {
            var alive = _entities.Values.OfType<MonsterState>().Any(m => m.CampId == camp.CampId && !m.IsDead);
            if (alive) continue;
            camp.RespawnTimer -= delta;
            if (camp.RespawnTimer <= 0f)
            {
                camp.RespawnTimer = (float)camp.Def.RespawnInterval;
                SpawnCampMonsters(camp.Name, camp.Def, camp.Position);
            }
        }
    }

    private SimEntity? FindNearbyEnemy(SimEntity self, float radius)
    {
        SimEntity? best = null;
        var bestDist = float.MaxValue;
        foreach (var e in _entities.Values)
        {
            if (e.Id == self.Id || e.IsDead) continue;
            if (e.Type == "base" || e.Type == "tower") continue;
            if (e.Team == self.Team) continue;
            var pos = e.Type == "hero" && _players.TryGetValue(e.Id, out var hp) ? hp.Position : e.Position;
            var d = self.Position.DistanceSq(pos);
            if (d > radius * radius || d >= bestDist) continue;
            bestDist = d;
            best = e;
        }
        return best;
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
            if (e.Type == "monster") continue;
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
                    var rankMult = RankMult(caster.GetRank(slot));
                    var amount = ((float)(effect.Base ?? 10f) + (float)(effect.Scaling ?? 0f) * caster.Attack) * rankMult;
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
            if (e.Type == "monster") continue;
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

    public void BotBuyUpgrade(PlayerState bot)
    {
        if (bot.Inventory.Count >= 6 || bot.Gold < 300) return;
        // Preferred item tier: buy a recipe item only if we already own its components;
        // otherwise buy the most expensive affordable component.
        var recipes = _content.Items.Values
            .Where(i => i.BuildsFrom is not null && i.BuildsFrom.Count > 0)
            .OrderByDescending(i => i.BuildsFrom!.Count(x => bot.Inventory.Contains(x)))
            .ThenByDescending(i => i.Price);
        foreach (var item in recipes)
        {
            if (TryBuyRecipe(bot, item)) return;
        }
        foreach (var item in _content.Items.Values.OrderByDescending(i => i.Price))
        {
            if (item.BuildsFrom is not null && item.BuildsFrom.Count > 0) continue;
            if (item.Price <= bot.Gold)
            {
                BuyItem(bot, item.Id);
                return;
            }
        }
    }

    private bool TryBuyRecipe(PlayerState bot, ItemDefinition item)
    {
        if (bot.Inventory.Count >= 6) return false;
        var componentCost = 0;
        foreach (var componentId in item.BuildsFrom)
        {
            if (!bot.Inventory.Contains(componentId)) return false;
            if (_content.Items.TryGetValue(componentId, out var comp)) componentCost += comp.Price;
        }
        var netCost = Math.Max(item.Price - componentCost, 0);
        if (bot.Gold < netCost) return false;
        BuyItem(bot, item.Id);
        return true;
    }

    public void BotSpendAbilityPoint(PlayerState bot)
    {
        if (bot.AbilityPoints <= 0) return;
        bot.SpendAbilityPoint("q");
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

    private SimVec ClampToMap(SimVec v)
    {
        return new SimVec(MathF.Max(-MapHalf, MathF.Min(MapHalf, v.X)), MathF.Max(-MapHalf, MathF.Min(MapHalf, v.Z)));
    }

    private static float RankMult(int rank) => 1f + MathF.Max(rank - 1, 0) * 0.15f;

    private static float GetFloat(IReadOnlyDictionary<string, double> stats, string key, float fallback)
    {
        return stats.TryGetValue(key, out var v) ? (float)v : fallback;
    }
}
