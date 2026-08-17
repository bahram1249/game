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

            // Per-map positioning: spawnPoints must cover both teams, and each
            // spawn entry must be "name:x,z" with numeric coords.
            if (map.Gameplay.TryGetValue("spawnPoints", out var spawnPoints))
            {
                var blue = false;
                var red = false;
                foreach (var spawn in spawnPoints)
                {
                    var parts = spawn.Split(':');
                    if (parts.Length != 2 || !HasNumericPair(parts[1]))
                    {
                        issues.Add(new ValidationIssue(map.Id, "map.spawnPoints", $"Map '{map.Id}' has malformed spawnPoint '{spawn}' (expected name:x,z)."));
                        continue;
                    }
                    if (parts[0].Contains("blue")) blue = true;
                    if (parts[0].Contains("red")) red = true;
                }
                if (!blue) issues.Add(new ValidationIssue(map.Id, "map.spawnPoints", $"Map '{map.Id}' has no blue spawn point."));
                if (!red) issues.Add(new ValidationIssue(map.Id, "map.spawnPoints", $"Map '{map.Id}' has no red spawn point."));
            }

            // heroSpawnPoints must be per-team 0/1 with numeric x,z.
            if (map.HeroSpawnPoints is not null)
            {
                foreach (var (team, coords) in map.HeroSpawnPoints)
                {
                    if (team is not ("0" or "1"))
                    {
                        issues.Add(new ValidationIssue(map.Id, "map.heroSpawnPoints", $"Map '{map.Id}' heroSpawnPoints key '{team}' is not a team (0/1)."));
                    }
                    if (!HasNumericPair(coords))
                    {
                        issues.Add(new ValidationIssue(map.Id, "map.heroSpawnPoints", $"Map '{map.Id}' heroSpawnPoints['{team}'] '{coords}' is not x,z."));
                    }
                }
            }

            // towerSockets: "name:x,z" numeric.
            if (map.Gameplay.TryGetValue("towerSockets", out var sockets))
            {
                foreach (var socket in sockets)
                {
                    var parts = socket.Split(':');
                    if (parts.Length != 2 || !HasNumericPair(parts[1]))
                    {
                        issues.Add(new ValidationIssue(map.Id, "map.towerSockets", $"Map '{map.Id}' has malformed towerSocket '{socket}'."));
                    }
                }
            }

            // jungleSpawns reference real camps.
            if (map.Gameplay.TryGetValue("jungleSpawns", out var jungleSpawns))
            {
                foreach (var js in jungleSpawns)
                {
                    var parts = js.Split(':');
                    if (parts.Length < 3 || !registry.JungleCamps.ContainsKey(parts[0]))
                    {
                        issues.Add(new ValidationIssue(map.Id, "map.jungleSpawns", $"Map '{map.Id}' references unknown jungle camp '{parts[0]}' in '{js}'."));
                    }
                }
            }

            if (map.Gameplay.TryGetValue("waveRefs", out var waveRefs))
            {
                foreach (var waveRef in waveRefs)
                {
                    if (!registry.Waves.ContainsKey(waveRef))
                    {
                        issues.Add(new ValidationIssue(map.Id, "map.waveRefs", $"Map '{map.Id}' references unknown wave '{waveRef}'."));
                    }
                }
            }
        }

        foreach (var wave in registry.Waves.Values)
        {
            foreach (var lane in wave.Lanes)
            {
                foreach (var minionId in lane.Composition)
                {
                    if (!registry.Minions.ContainsKey(minionId))
                    {
                        issues.Add(new ValidationIssue(wave.Id, "wave.composition", $"Wave '{wave.Id}' ({lane.Lane}) references unknown minion '{minionId}'."));
                    }
                }
            }
        }

        return issues;
    }

    private static bool HasNumericPair(string coords)
    {
        var xy = coords.Split(',');
        return xy.Length == 2 && float.TryParse(xy[0], out _) && float.TryParse(xy[1], out _);
    }
}
