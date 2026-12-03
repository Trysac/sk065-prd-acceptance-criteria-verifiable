using System.ComponentModel;
using System.Diagnostics;
using Xunit;

namespace Trysac.PrdAcceptanceCriteriaVerifiable.Tests;

/// <summary>End-to-end tests on real fixture files (inert samples, never executed) and the lite shell script.</summary>
public sealed class FixtureTests : IDisposable
{
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "prdac-" + Guid.NewGuid().ToString("N"));

    public FixtureTests()
    {
        Directory.CreateDirectory(_temp);
        foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "fixtures")))
        {
            File.Copy(file, Path.Combine(_temp, Path.GetFileName(file)));
        }
    }

    public void Dispose()
    {
        Directory.Delete(_temp, recursive: true);
    }

    [Theory]
    [InlineData("SK065-R01", "lint", "r01-positive.md", "r01-negative.md")]
    [InlineData("SK065-R02", "lint", "r02-positive.md", "r02-negative.md")]
    [InlineData("SK065-R06", "lint", "r06-positive.md", "r06-negative.md")]
    [InlineData("SK065-R03", "check", "r03-positive.md", "stories-clean.md")]
    [InlineData("SK065-R04", "check", "r04-positive.md", "stories-clean.md")]
    [InlineData("SK065-R05", "check", "r05-positive.md", "stories-clean.md")]
    [InlineData("SK065-R07", "check", "r07-positive.md", "stories-clean.md")]
    public void RuleFiresOnPositiveFixtureOnly(string rule, string command, string positive, string negative)
    {
        var bad = Run(command, positive, "json");
        Assert.Equal(1, bad.Code);
        Assert.Contains("\"rule\": \"" + rule + "\"", bad.Out, StringComparison.Ordinal);
        var good = Run(command, negative, "json");
        Assert.Equal(0, good.Code);
        Assert.DoesNotContain(rule, good.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void ClearFixtureExitsZeroAndOutputIsStable()
    {
        var first = Run("lint", "clear-prd.md", "md");
        Assert.Equal(0, first.Code);
        Assert.Equal(first.Out, Run("lint", "clear-prd.md", "md").Out);
        Assert.Equal(0, Run("stories", "clear-prd.md", "json").Code);
    }

    [Fact]
    public void EmptyAndMissingFixturesExitTwo()
    {
        Assert.Equal(2, Run("lint", "empty.md", "md").Code);
        Assert.Equal(2, Run("lint", "absent.md", "md").Code);
    }

    [Fact]
    public void LiteScriptReportsVagueTermsWithLineAndRule()
    {
        var bad = Script("r01-positive.md");
        if (bad is null)
        {
            return;
        }

        Assert.Equal(1, bad.Value.Code);
        Assert.Contains("r01-positive.md:3: SK065-R01", bad.Value.Out, StringComparison.Ordinal);
        var good = Script("r01-negative.md");
        Assert.Equal(0, good!.Value.Code);
        Assert.Equal(string.Empty, good.Value.Out);
        Assert.Equal(2, Script("empty.md")!.Value.Code);
    }

    private (int Code, string Out) Run(string command, string name, string format)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = Cli.Run([command, Path.Combine(_temp, name), "--format", format], output, error);
        return (code, output.ToString());
    }

    private (int Code, string Out)? Script(string name)
    {
        var script = Path.Combine(PrdAnalyzerTests.RepoRoot(), "skill", "prd-acceptance-criteria-verifiable", "scripts", "vague.sh");
        var info = new ProcessStartInfo("sh")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = _temp,
        };
        info.ArgumentList.Add(script);
        info.ArgumentList.Add(name);
        try
        {
            using var process = Process.Start(info);
            if (process is null)
            {
                return null;
            }

            var text = process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            process.WaitForExit();
            return (process.ExitCode, text);
        }
        catch (Win32Exception)
        {
            return null;
        }
    }
}
