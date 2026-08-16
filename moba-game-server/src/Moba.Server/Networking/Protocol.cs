using System.Text.Json;
using System.Text.Json.Nodes;

namespace Moba.Server.Networking;

public enum ClientMessageKind
{
    Unknown,
    Join,
    Intent,
}

public readonly record struct ClientMessage(ClientMessageKind Kind, JoinMessage? Join, IntentMessage? Intent);

public static class Protocol
{
    public static ClientMessage ParseClient(string line)
    {
        try
        {
            var node = JsonNode.Parse(line);
            if (node is null)
            {
                return new ClientMessage(ClientMessageKind.Unknown, null, null);
            }

            var type = node["type"]?.GetValue<string>();
            return type switch
            {
                "join" => ParseJoin(node),
                "intent" => ParseIntent(node),
                _ => new ClientMessage(ClientMessageKind.Unknown, null, null),
            };
        }
        catch (JsonException)
        {
            return new ClientMessage(ClientMessageKind.Unknown, null, null);
        }
    }

    private static ClientMessage ParseJoin(JsonNode node)
    {
        var name = node["name"]?.GetValue<string>() ?? "player";
        var team = node["team"]?.GetValue<int>() ?? 0;
        var heroId = node["heroId"]?.GetValue<string>();
        return new ClientMessage(ClientMessageKind.Join, new JoinMessage(name, team, heroId), null);
    }

    private static ClientMessage ParseIntent(JsonNode node)
    {
        var seq = node["seq"]?.GetValue<int>() ?? 0;
        IntentMove? move = null;
        if (node["move"] is JsonObject mv)
        {
            move = new IntentMove(mv["x"]?.GetValue<float>() ?? 0f, mv["z"]?.GetValue<float>() ?? 0f);
        }

        IntentCast? cast = null;
        if (node["cast"] is JsonObject cs)
        {
            cast = new IntentCast(
                cs["slot"]?.GetValue<string>() ?? "q",
                cs["targetX"]?.GetValue<float>() ?? 0f,
                cs["targetZ"]?.GetValue<float>() ?? 0f);
        }

        IntentAttack? attack = null;
        if (node["attack"] is JsonObject at)
        {
            attack = new IntentAttack(at["targetId"]?.GetValue<string>() ?? "");
        }

        IntentBuy? buy = null;
        if (node["buy"] is JsonObject by)
        {
            buy = new IntentBuy(by["itemId"]?.GetValue<string>() ?? "");
        }

        IntentRank? rank = null;
        if (node["rank"] is JsonObject rk)
        {
            rank = new IntentRank(rk["slot"]?.GetValue<string>() ?? "");
        }

        IntentSell? sell = null;
        if (node["sell"] is JsonObject sl)
        {
            sell = new IntentSell(sl["itemId"]?.GetValue<string>() ?? "");
        }

        return new ClientMessage(ClientMessageKind.Intent, null, new IntentMessage(seq, move, cast, attack, buy, rank, sell));
    }

    public static string SerializeWelcome(WelcomeMessage msg)
    {
        return new JsonObject
        {
            ["type"] = "welcome",
            ["playerId"] = msg.PlayerId,
            ["heroId"] = msg.HeroId,
            ["tickRate"] = msg.TickRate,
            ["team"] = msg.Team,
        }.ToJsonString();
    }

    public static string SerializeSnapshot(SnapshotMessage msg)
    {
        var entities = new JsonArray();
        foreach (var e in msg.Entities)
        {
            entities.Add(new JsonObject
            {
                ["id"] = e.Id,
                ["type"] = e.Type,
                ["heroId"] = e.HeroId,
                ["faction"] = e.Faction,
                ["team"] = e.Team,
                ["x"] = e.X,
                ["z"] = e.Z,
                ["hp"] = e.Hp,
                ["maxHp"] = e.MaxHp,
                ["mana"] = e.Mana,
                ["maxMana"] = e.MaxMana,
                ["level"] = e.Level,
                ["kills"] = e.Kills,
                ["deaths"] = e.Deaths,
                ["abilityPoints"] = e.AbilityPoints,
                ["abilityRanks"] = e.AbilityRanks,
            });
        }

        var removed = new JsonArray();
        foreach (var id in msg.Removed)
        {
            removed.Add(id);
        }

        var root = new JsonObject
        {
            ["type"] = "snapshot",
            ["tick"] = msg.Tick,
            ["gold"] = msg.Gold,
            ["xp"] = msg.Xp,
            ["level"] = msg.Level,
            ["abilityPoints"] = msg.AbilityPoints,
            ["abilityRanks"] = msg.AbilityRanks,
            ["victory"] = msg.Victory,
            ["victoryReason"] = msg.VictoryReason,
            ["matchTimeLeft"] = msg.MatchTimeLeft,
            ["full"] = msg.IsFull,
            ["removed"] = removed,
            ["entities"] = entities,
        };
        return root.ToJsonString();
    }

    public static string SerializeError(string message)
    {
        return new JsonObject { ["type"] = "error", ["message"] = message }.ToJsonString();
    }
}
