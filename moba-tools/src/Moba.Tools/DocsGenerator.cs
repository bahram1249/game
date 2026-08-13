using System.Text;
using Moba.Server.Content;

namespace Moba.Tools;

public sealed class DocsGenerator
{
    public ContentRegistry Content { get; }

    public DocsGenerator(ContentRegistry content)
    {
        Content = content;
    }

    public string GenerateHeroesMarkdown()
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Heroes");
        sb.AppendLine();
        sb.AppendLine("Auto-generated from the DSL. Do not edit manually; run `moba-tools docs`.");
        sb.AppendLine();
        sb.AppendLine("| id | role | lane | health | mana | attack | armor | magicResist | moveSpeed |");
        sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var hero in Content.Heroes.Values.OrderBy(h => h.Id))
        {
            var s = hero.Stats;
            sb.AppendLine($"| {hero.Id} | {hero.Role} | {hero.Lane ?? "-"} | {F(s, "health")} | {F(s, "mana")} | {F(s, "attack")} | {F(s, "armor")} | {F(s, "magicResist")} | {F(s, "moveSpeed")} |");
        }
        return sb.ToString();
    }

    public string GenerateAbilitiesMarkdown()
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Abilities");
        sb.AppendLine();
        sb.AppendLine("Auto-generated from the DSL. Do not edit manually; run `moba-tools docs`.");
        sb.AppendLine();
        sb.AppendLine("| id | slot | targeting | cooldown | cost | effects |");
        sb.AppendLine("| --- | --- | --- | --- | --- | --- |");
        foreach (var ability in Content.Abilities.Values.OrderBy(a => a.Id))
        {
            var effects = string.Join("; ", ability.Effects.Select(e =>
            {
                var type = e.Type;
                if (e.Base.HasValue) type += $" {e.Base}";
                if (e.Scaling.HasValue) type += $" +{e.Scaling}×";
                if (e.Duration.HasValue) type += $" ({e.Duration}s)";
                return type;
            }));
            sb.AppendLine($"| {ability.Id} | {ability.AbilitySlot} | {ability.Targeting} | {ability.Cooldown} | {ability.Cost.Resource} {ability.Cost.Amount} | {effects} |");
        }
        return sb.ToString();
    }

    public string GenerateItemsMarkdown()
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Items");
        sb.AppendLine();
        sb.AppendLine("Auto-generated from the DSL. Do not edit manually; run `moba-tools docs`.");
        sb.AppendLine();
        sb.AppendLine("| id | category | rarity | price | sell | stats |");
        sb.AppendLine("| --- | --- | --- | --- | --- | --- |");
        foreach (var item in Content.Items.Values.OrderBy(i => i.Id))
        {
            var stats = string.Join(", ", item.Stats.Select(kv => $"{kv.Key} {kv.Value}"));
            sb.AppendLine($"| {item.Id} | {item.Category} | {item.Rarity ?? "-"} | {item.Price} | {item.SellPrice ?? item.Price} | {stats} |");
        }
        return sb.ToString();
    }

    public IReadOnlyDictionary<string, string> GenerateAll()
    {
        return new Dictionary<string, string>
        {
            ["heroes"] = GenerateHeroesMarkdown(),
            ["abilities"] = GenerateAbilitiesMarkdown(),
            ["items"] = GenerateItemsMarkdown(),
        };
    }

    private static string F(IReadOnlyDictionary<string, double> stats, string key)
    {
        return stats.TryGetValue(key, out var v) ? v.ToString("0.##") : "-";
    }
}
