using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Moba.Tools.AssetFactory;

/// <summary>
/// Invokes Blender headless to run the procedural build for a spec.
/// </summary>
public static class BlenderRunner
{
    public static BlenderRunResult Run(AssetFactoryConfig config, string specPath, string outDir)
    {
        var blender = config.Blender ?? throw new InvalidOperationException("Blender not configured");
        var engine = Path.Combine(FindRepoRoot(), "moba-asset-factory", "engine", "build.py");

        var psi = new ProcessStartInfo
        {
            FileName = blender.Executable,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add("--background");
        psi.ArgumentList.Add("--python");
        psi.ArgumentList.Add(engine);
        psi.ArgumentList.Add("--");
        psi.ArgumentList.Add(specPath);
        psi.ArgumentList.Add(outDir);

        using var proc = Process.Start(psi) ?? throw new InvalidOperationException("failed to start Blender");
        var stdout = proc.StandardOutput.ReadToEnd();
        var stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit();

        var reportPath = Path.Combine(outDir, "report.json");
        Dictionary<string, JsonNode?>? report = null;
        if (File.Exists(reportPath))
        {
            var json = JsonNode.Parse(File.ReadAllText(reportPath));
            report = json?.AsObject().ToDictionary(kv => kv.Key, kv => kv.Value);
        }

        return new BlenderRunResult(proc.ExitCode, stdout, stderr, report);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "project.manifest.json")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        return Directory.GetCurrentDirectory();
    }
}

public sealed record BlenderRunResult(int ExitCode, string Stdout, string Stderr, Dictionary<string, JsonNode?>? Report)
{
    public bool ValidationPassed
    {
        get
        {
            if (Report is null || !Report.TryGetValue("validation", out var v) || v is not JsonObject e)
            {
                return false;
            }
            return e["passed"]?.GetValue<bool>() ?? false;
        }
    }

    public int? Triangles
    {
        get
        {
            if (Report is null || !Report.TryGetValue("validation", out var v) || v is not JsonObject e)
            {
                return null;
            }
            return e["triangles"]?.GetValue<int>();
        }
    }
}