namespace Moba.Server.Content;

public sealed record ValidationIssue(string Id, string Kind, string Message);

public static class ContentValidator
{
    public static IReadOnlyList<ValidationIssue> Validate(ContentRegistry registry)
    {
        var issues = new List<ValidationIssue>();

        foreach (var hero in registry.Heroes.Values)
        {
            if (hero.Abilities.Count != 4)
            {
                issues.Add(new ValidationIssue(hero.Id, "hero.abilities", $"Hero '{hero.Id}' must have exactly 4 abilities, got {hero.Abilities.Count}."));
            }

            foreach (var abilityId in hero.Abilities)
            {
                if (!registry.Abilities.ContainsKey(abilityId))
                {
                    issues.Add(new ValidationIssue(hero.Id, "hero.abilities", $"Hero '{hero.Id}' references unknown ability '{abilityId}'."));
                }
            }
        }

        foreach (var item in registry.Items.Values)
        {
            if (item.BuildsFrom is null)
            {
                continue;
            }

            foreach (var componentId in item.BuildsFrom)
            {
                if (!registry.Items.ContainsKey(componentId))
                {
                    issues.Add(new ValidationIssue(item.Id, "item.buildsFrom", $"Item '{item.Id}' references unknown item '{componentId}'."));
                }
            }
        }

        foreach (var minion in registry.Minions.Values)
        {
            if (!registry.Styles.ContainsKey(minion.StyleRef))
            {
                issues.Add(new ValidationIssue(minion.Id, "minion.styleRef", $"Minion '{minion.Id}' references unknown style '{minion.StyleRef}'."));
            }
        }

        foreach (var tower in registry.Towers.Values)
        {
            if (!registry.Styles.ContainsKey(tower.StyleRef))
            {
                issues.Add(new ValidationIssue(tower.Id, "tower.styleRef", $"Tower '{tower.Id}' references unknown style '{tower.StyleRef}'."));
            }
        }

        foreach (var map in registry.Maps.Values)
        {
            if (!registry.Styles.ContainsKey(map.StyleRef))
            {
                issues.Add(new ValidationIssue(map.Id, "map.styleRef", $"Map '{map.Id}' references unknown style '{map.StyleRef}'."));
            }

            var required = new[] { "spawnPoints", "towerSockets", "lanePaths", "walkableAreas", "visionZones" };
            foreach (var key in required)
            {
                if (!map.Gameplay.ContainsKey(key))
                {
                    issues.Add(new ValidationIssue(map.Id, "map.gameplay", $"Map '{map.Id}' is missing gameplay key '{key}'."));
                }
            }
        }

        return issues;
    }
}
