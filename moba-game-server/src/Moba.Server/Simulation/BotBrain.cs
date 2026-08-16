using Moba.Server.Networking;

namespace Moba.Server.Simulation;

public static class BotBrain
{
    private static readonly string[] Slots = { "q", "w", "e", "r" };

    public static void Drive(MatchSimulation sim, PlayerState bot, float delta)
    {
        var ent = sim.Entities.FirstOrDefault(e => e.Id == bot.PlayerId);
        if (ent is null || bot.IsDead || ent.HasStatus("stun") || ent.HasStatus("silence")) return;

        MaybeManageEconomy(sim, bot);

        var enemy = sim.FindBotEnemy(bot, range: 12f);

        if (enemy is not null)
        {
            var enemyPos = enemy.Type == "hero"
                ? sim.GetPlayer(enemy.Id)?.Position ?? enemy.Position
                : enemy.Position;
            var dist = bot.Position.Distance(enemyPos);

            if (dist <= bot.AttackRange)
            {
                bot.PendingMove = null;
                bot.AttackTimer += delta;
                if (bot.AttackTimer >= bot.AttackInterval)
                {
                    bot.AttackTimer = 0f;
                    sim.BotAttackHero(bot, enemy);
                }
            }
            else
            {
                bot.PendingMove = new IntentMove(enemyPos.X - bot.Position.X, enemyPos.Z - bot.Position.Z);
            }
        }
        else
        {
            var waypoint = LaneWaypoint(sim, bot);
            var dir = waypoint - bot.Position;
            if (dir.X * dir.X + dir.Z * dir.Z > 4f)
            {
                bot.PendingMove = new IntentMove(dir.X, dir.Z);
            }
            else
            {
                bot.PendingMove = null;
            }
        }

        TryCast(sim, bot, enemy);
    }

    private static void TryCast(MatchSimulation sim, PlayerState bot, SimEntity? enemy)
    {
        if (enemy is null) return;
        if (bot.Mana < 30f) return;
        for (var i = 0; i < Slots.Length; i++)
        {
            var s = Slots[(bot.TickOffset + i) % Slots.Length];
            if (sim.TryCastBotAbility(bot, s, enemy))
            {
                bot.TickOffset = (bot.TickOffset + 1) % Slots.Length;
                break;
            }
        }
    }

    private static void MaybeManageEconomy(MatchSimulation sim, PlayerState bot)
    {
        sim.BotSpendAbilityPoint(bot);
        if (bot.Gold >= 300)
        {
            sim.BotBuyUpgrade(bot);
        }
    }

    private static SimVec LaneWaypoint(MatchSimulation sim, PlayerState bot)
    {
        var target = bot.Team == 0 ? new SimVec(24, 24) : new SimVec(-24, -24);
        return target;
    }
}
