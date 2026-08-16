using System.Text.Json;
using Moba.Server.Content;

namespace Moba.Tools;

public sealed record ResolvedPrompt(string TemplateId, string AssetType, string AssetId, string Prompt);

public sealed class PromptGenerator
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public string PromptsRoot { get; }
    public ContentRegistry Content { get; }

    public PromptGenerator(ContentRegistry content, string promptsRoot)
    {
        Content = content;
        PromptsRoot = promptsRoot;
    }

    public IReadOnlyList<ResolvedPrompt> GenerateAll()
    {
        var prompts = new List<ResolvedPrompt>();
        foreach (var hero in Content.Heroes.Values) prompts.Add(ResolveHero(hero));
        foreach (var minion in Content.Minions.Values) prompts.Add(ResolveMinion(minion));
        foreach (var tower in Content.Towers.Values) prompts.Add(ResolveTower(tower));
        foreach (var item in Content.Items.Values) prompts.Add(ResolveItem(item));
        foreach (var monster in Content.Monsters.Values) prompts.Add(ResolveMonster(monster));
        return prompts;
    }

    public ResolvedPrompt ResolveMonster(MonsterDefinition monster)
    {
        var template = ReadTemplate("monster.md");
        var vars = new Dictionary<string, string>
        {
            ["display_name"] = Humanize(monster.Id),
            ["camp_type"] = monster.CampType,
            ["body_type"] = monster.CampType switch
            {
                "gromp" => "bulky horned beast",
                "wolves" => "lean pack predator",
                _ => "hostile jungle creature",
            },
            ["silhouette"] = monster.CampType switch
            {
                "gromp" => "massive low-slung silhouette with horns",
                "wolves" => "low hunting silhouette with fangs",
                _ => "threatening jungle silhouette",
            },
            ["weapon"] = monster.CampType switch
            {
                "gromp" => "razor horns and claws",
                "wolves" => "fangs and claws",
                _ => "natural weapons",
            },
            ["armor"] = monster.CampType switch
            {
                "gromp" => "thick stony hide",
                "wolves" => "dark matted fur",
                _ => "jungle hide",
            },
            ["primary_colors"] = "moss green, dark brown",
            ["secondary_colors"] = "bone white, amber",
            ["materials"] = "thick hide, horn, bone",
            ["faction"] = "neutral",
        };
        return new ResolvedPrompt("monster.md", "monster", monster.Id, Resolve(template, vars));
    }

    public ResolvedPrompt ResolveHero(HeroDefinition hero)
    {
        var template = ReadTemplate("hero.md");
        var role = HeroRoleLabel(hero.Role);
        var vars = new Dictionary<string, string>
        {
            ["display_name"] = Humanize(hero.Id),
            ["role"] = role,
            ["lane"] = hero.Lane ?? "mid",
            ["faction"] = hero.Lane is "jungle" or "roam" ? "neutral/blue" : "blue",
            ["body_type"] = role switch
            {
                "tank" => "broad heavily armored humanoid",
                "assassin" => "lean agile humanoid",
                "marksman" => "slender humanoid with bow",
                "mage" => "slender humanoid mage with staff",
                "fighter" => "muscular armored humanoid",
                _ => "humanoid",
            },
            ["silhouette"] = role switch
            {
                "tank" => "massive shield-like silhouette, wide shoulders",
                "assassin" => "slim dagger silhouette, hooded",
                "marksman" => "tall bow silhouette, quiver",
                "mage" => "tall staff silhouette, hooded robe",
                "fighter" => "broad sword silhouette, plated",
                _ => "distinct hero silhouette",
            },
            ["weapon"] = role switch
            {
                "tank" => "heavy mace and tower shield",
                "assassin" => "twin daggers",
                "marksman" => "ornate bow",
                "mage" => "flame-tipped staff",
                "fighter" => "greatsword",
                _ => "hero weapon",
            },
            ["armor"] = role switch
            {
                "tank" => "full plate with layered pauldrons",
                "assassin" => "light leather with scarf",
                "marksman" => "light leather with cloak",
                "mage" => "runed cloth robe",
                "fighter" => "medium plate with greaves",
                _ => "hero armor",
            },
            ["primary_colors"] = role switch
            {
                "tank" => "steel grey, bronze",
                "assassin" => "dark violet, black",
                "marksman" => "silver, teal",
                "mage" => "ember orange, deep crimson",
                "fighter" => "crimson, iron",
                _ => "blue, gold",
            },
            ["secondary_colors"] = role switch
            {
                "tank" => "gold trim",
                "assassin" => "crimson trim",
                "marksman" => "gold trim",
                "mage" => "charcoal, gold trim",
                "fighter" => "gold trim",
                _ => "white trim",
            },
            ["ability_theme"] = AbilityTheme(hero.Id),
        };
        return new ResolvedPrompt("hero.md", "hero", hero.Id, Resolve(template, vars));
    }

    public ResolvedPrompt ResolveMinion(MinionDefinition minion)
    {
        var template = ReadTemplate("minion.md");
        var vars = new Dictionary<string, string>
        {
            ["minion_type"] = minion.MinionType,
            ["faction"] = "neutral/blue",
            ["armor"] = minion.MinionType switch
            {
                "melee" => "light plate with small shield",
                "ranged" => "light leather with crossbow",
                "siege" => "heavy plated golem with ram",
                _ => "light armor",
            },
            ["weapon"] = minion.MinionType switch
            {
                "melee" => "short sword and buckler",
                "ranged" => "crossbow",
                "siege" => "battering ram",
                _ => "melee weapon",
            },
            ["primary_colors"] = "steel grey, deep blue",
            ["secondary_colors"] = "brass trim",
            ["combat_theme"] = minion.MinionType switch
            {
                "siege" => "siege engineering, heavy defense",
                "ranged" => "skirmish ranged support",
                _ => "frontline melee brawler",
            },
        };
        return new ResolvedPrompt("minion.md", "minion", minion.Id, Resolve(template, vars));
    }

    public ResolvedPrompt ResolveTower(TowerDefinition tower)
    {
        var template = ReadTemplate("tower.md");
        var vars = new Dictionary<string, string>
        {
            ["tower_type"] = tower.TowerType,
            ["faction"] = "blue",
            ["architecture"] = tower.TowerType switch
            {
                "outer" => "low stone watchtower",
                "inner" => "tall stone keep",
                "base" => "fortress citadel",
                _ => "stone tower",
            },
            ["core_or_weapon"] = tower.TowerType switch
            {
                "base" => "crystal nexus core",
                _ => "mounted ballista",
            },
            ["primary_colors"] = "light stone, deep blue",
            ["secondary_colors"] = "gold trim",
            ["materials"] = "carved stone, bronze",
        };
        return new ResolvedPrompt("tower.md", "tower", tower.Id, Resolve(template, vars));
    }

    public ResolvedPrompt ResolveItem(ItemDefinition item)
    {
        var template = ReadTemplate("item.md");
        var vars = new Dictionary<string, string>
        {
            ["display_name"] = Humanize(item.Id),
            ["category"] = item.Category,
            ["rarity"] = item.Rarity ?? "common",
            ["shape_language"] = item.Category switch
            {
                "attack" => "sharp angular weapon icon",
                "defense" => "rounded protective shield icon",
                "magic" => "glowing arcane relic",
                "movement" => "sleek boot/trinket",
                _ => "simple object",
            },
            ["materials"] = item.Category switch
            {
                "attack" => "steel, leather",
                "defense" => "iron, bronze",
                "magic" => "crystal, silver",
                "movement" => "cloth, leather",
                _ => "generic material",
            },
            ["primary_color"] = item.Category switch
            {
                "attack" => "steel grey",
                "defense" => "bronze",
                "magic" => "violet",
                "movement" => "teal",
                _ => "blue",
            },
            ["accent_color"] = "gold",
            ["theme"] = item.Category,
        };
        return new ResolvedPrompt("item.md", "item", item.Id, Resolve(template, vars));
    }

    private static string HeroRoleLabel(string role) => role switch
    {
        "tank" => "tank",
        "fighter" => "fighter",
        "assassin" => "assassin",
        "mage" => "mage",
        "marksman" => "marksman",
        "support" => "support",
        _ => "hero",
    };

    private static string AbilityTheme(string heroId) => heroId switch
    {
        "hero_fire_mage" => "fire magic, smoldering glow",
        "hero_iron_guardian" => "earth and steel, avalanche power",
        "hero_blade_dancer" => "steel blades, whirlwind fury",
        "hero_shadow_blade" => "shadow, poison and silence",
        "hero_arcane_archer" => "arcane energy arrows, artillery",
        _ => "hero abilities",
    };

    private string ReadTemplate(string file)
    {
        var path = Path.Combine(PromptsRoot, file);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Prompt template not found: {path}");
        }
        return File.ReadAllText(path);
    }

    internal static string Resolve(string template, Dictionary<string, string> vars)
    {
        var result = template;
        foreach (var kv in vars)
        {
            result = result.Replace("{{" + kv.Key + "}}", kv.Value);
        }
        result = result.Replace("{{", "").Replace("}}", "");
        return result;
    }

    private static string Humanize(string id)
    {
        var parts = id.Replace("hero_", "").Replace("item_", "").Split('_');
        return string.Join(' ', parts.Select(p => char.ToUpperInvariant(p[0]) + p[1..]));
    }
}
