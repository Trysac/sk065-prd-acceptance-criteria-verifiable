using Xunit;

namespace Trysac.PrdAcceptanceCriteriaVerifiable.Tests;

/// <summary>End-to-end tests of the command line with an injected file reader.</summary>
public class CliTests
{
    [Theory]
    [InlineData("SK065-R01", "lint", Samples.VaguePositive, Samples.VagueNegative)]
    [InlineData("SK065-R02", "lint", Samples.ActorPositive, Samples.ActorNegative)]
    [InlineData("SK065-R06", "lint", Samples.ContradictionPositive, Samples.ContradictionNegative)]
    [InlineData("SK065-R03", "check", Samples.NoOutcome, Samples.CleanStories)]
    [InlineData("SK065-R04", "check", Samples.NoError, Samples.CleanStories)]
    [InlineData("SK065-R05", "check", Samples.TwoActions, Samples.CleanStories)]
    [InlineData("SK065-R07", "check", Samples.NoCriteria, Samples.CleanStories)]
    public void EndToEndRule(string rule, string command, string positive, string negative)
    {
        var bad = Execute(positive, command + " x.md");
        Assert.Equal(1, bad.Code);
        Assert.Contains(rule, bad.Out, StringComparison.Ordinal);
        var badJson = Execute(positive, command + " x.md --format json");
        Assert.Equal(1, badJson.Code);
        Assert.Contains("\"rule\": \"" + rule + "\"", badJson.Out, StringComparison.Ordinal);
        var good = Execute(negative, command + " x.md --format json");
        Assert.Equal(0, good.Code);
        Assert.DoesNotContain(rule, good.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void ClearPrdExitsZero()
    {
        Assert.Equal(0, Execute(Samples.ClearPrd, "lint prd.md").Code);
        Assert.Equal(0, Execute(Samples.ClearPrd, "lint prd.md --format=json").Code);
    }

    [Fact]
    public void VagueRequirementReportsR01()
    {
        var result = Execute("Debe ser rápido", "lint prd.md");
        Assert.Equal(1, result.Code);
        Assert.Contains("SK065-R01", result.Out, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("bogus x.md")]
    [InlineData("lint")]
    [InlineData("lint x.md --bogus")]
    [InlineData("lint x.md --format xml")]
    [InlineData("lint x.md --format")]
    [InlineData("lint a.md b.md")]
    [InlineData("rules x.md")]
    public void UsageErrorsExitTwo(string line)
    {
        var result = Execute(Samples.ClearPrd, line);
        Assert.Equal(2, result.Code);
        Assert.StartsWith("prdac: ", result.Err, StringComparison.Ordinal);
        Assert.Equal(string.Empty, result.Out);
    }

    [Fact]
    public void EmptyPrdExitsTwo()
    {
        var result = Execute("   ", "lint prd.md");
        Assert.Equal(2, result.Code);
        Assert.Contains("input is empty", result.Err, StringComparison.Ordinal);
        Assert.Equal(2, Execute("hello", "check x.md").Code);
    }

    [Fact]
    public void JsonShape()
    {
        var result = Execute(Samples.ClearPrd, "lint x.md --format json");
        Assert.StartsWith("{\n  \"stories\": [],", result.Out, StringComparison.Ordinal);
        var stories = Execute(Samples.ClearPrd, "stories x.md --format json");
        Assert.Equal(0, stories.Code);
        Assert.Contains("\"id\": \"S1\"", stories.Out, StringComparison.Ordinal);
        Assert.Contains("\"open_questions\": [", stories.Out, StringComparison.Ordinal);
        Assert.Contains("## Story S1", Execute(Samples.ClearPrd, "stories x.md").Out, StringComparison.Ordinal);
    }

    [Fact]
    public void OutputIsByteIdenticalAcrossRuns()
    {
        foreach (var line in new[] { "lint x.md", "lint x.md --format json", "stories x.md", "stories x.md --format json" })
        {
            Assert.Equal(Execute(Samples.ClearPrd, line).Out, Execute(Samples.ClearPrd, line).Out);
        }
    }

    [Fact]
    public void RulesCommand()
    {
        var md = Execute(string.Empty, "rules");
        Assert.Equal(0, md.Code);
        Assert.Contains("- SK065-R07: story without criteria", md.Out, StringComparison.Ordinal);
        Assert.Contains("\"rules\": [", Execute(string.Empty, "rules --format json").Out, StringComparison.Ordinal);
    }

    [Fact]
    public void ReaderFailuresExitTwo()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(2, Cli.Run(["lint", "x.md"], output, error, _ => throw new FileNotFoundException("missing")));
        Assert.Equal(2, Cli.Run(["lint", "x.md"], output, error, _ => throw new UnauthorizedAccessException("denied")));
        Assert.Contains("missing", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void LongMessagesAreClipped()
    {
        var result = Execute(string.Empty, "lint " + new string('x', 400) + " --bogus");
        Assert.Equal(2, result.Code);
        Assert.True(result.Err.Length < 300);
    }

    [Fact]
    public void DefaultReaderReadsFiles()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, Samples.ClearPrd);
            using var output = new StringWriter();
            using var error = new StringWriter();
            Assert.Equal(0, Cli.Run(["lint", path], output, error));
            Assert.Equal(2, Cli.Run(["lint", path + ".missing"], output, error));
            File.WriteAllBytes(path, new byte[(4 * PrdAnalyzer.MaxInputLength) + 1]);
            var tooLarge = Assert.Throws<PrdacException>(() => Cli.ReadFileLimited(path));
            Assert.Equal("input_too_large", tooLarge.Code);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void NullArgumentsAreRejected()
    {
        using var output = new StringWriter();
        Assert.Throws<ArgumentNullException>(() => Cli.Run(null!, output, output, _ => string.Empty));
        Assert.Throws<ArgumentNullException>(() => Cli.Run([], null!, output, _ => string.Empty));
        Assert.Throws<ArgumentNullException>(() => Cli.Run([], output, null!, _ => string.Empty));
        Assert.Throws<ArgumentNullException>(() => Cli.Run([], output, output, null!));
    }

    private static (int Code, string Out, string Err) Execute(string content, string line)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var args = line.Length == 0 ? Array.Empty<string>() : line.Split(' ');
        var code = Cli.Run(args, output, error, _ => content);
        return (code, output.ToString(), error.ToString());
    }
}
