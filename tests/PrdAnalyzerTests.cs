using Xunit;

namespace Trysac.PrdAcceptanceCriteriaVerifiable.Tests;

/// <summary>Unit tests of the analyzer, renderer and catalog.</summary>
public class PrdAnalyzerTests
{
    [Theory]
    [InlineData("SK065-R01", Samples.VaguePositive, Samples.VagueNegative)]
    [InlineData("SK065-R02", Samples.ActorPositive, Samples.ActorNegative)]
    [InlineData("SK065-R06", Samples.ContradictionPositive, Samples.ContradictionNegative)]
    public void LintRulesFireOnPositiveOnly(string rule, string positive, string negative)
    {
        Assert.Contains(PrdAnalyzer.Lint(positive).Findings, f => f.Rule == rule);
        Assert.DoesNotContain(PrdAnalyzer.Lint(negative).Findings, f => f.Rule == rule);
    }

    [Theory]
    [InlineData("SK065-R03", Samples.NoOutcome, Samples.CleanStories)]
    [InlineData("SK065-R04", Samples.NoError, Samples.CleanStories)]
    [InlineData("SK065-R05", Samples.TwoActions, Samples.CleanStories)]
    [InlineData("SK065-R07", Samples.NoCriteria, Samples.CleanStories)]
    public void CheckRulesFireOnPositiveOnly(string rule, string positive, string negative)
    {
        Assert.Contains(PrdAnalyzer.Check(positive).Findings, f => f.Rule == rule);
        Assert.Empty(PrdAnalyzer.Check(negative).Findings);
    }

    [Fact]
    public void ClearPrdHasNoFindings()
    {
        Assert.Empty(PrdAnalyzer.Lint(Samples.ClearPrd).Findings);
    }

    [Fact]
    public void SpanishVagueTermWithoutActor()
    {
        var rules = PrdAnalyzer.Lint("Debe ser rápido").Findings.Select(f => f.Rule).ToList();
        Assert.Contains("SK065-R01", rules);
        Assert.Contains("SK065-R02", rules);
    }

    [Fact]
    public void SpanishContradiction()
    {
        var report = PrdAnalyzer.Lint("El usuario debe iniciar sesión.\nEl usuario no debe iniciar sesión.\n");
        Assert.Contains(report.Findings, f => f.Rule == "SK065-R06" && f.Line == 2);
    }

    [Fact]
    public void FindingsCarryLineAndMessage()
    {
        var finding = Assert.Single(PrdAnalyzer.Lint(Samples.VaguePositive).Findings);
        Assert.Equal(1, finding.Line);
        Assert.Equal("vague term 'fast' without a figure", finding.Message);
        var contradiction = PrdAnalyzer.Lint(Samples.ContradictionPositive).Findings.Single(f => f.Rule == "SK065-R06");
        Assert.Equal(2, contradiction.Line);
        Assert.Equal("contradicts the requirement on line 1", contradiction.Message);
    }

    [Theory]
    [InlineData("1. The system must be fast.")]
    [InlineData("2) The system must be fast.")]
    [InlineData("* The system must be fast.")]
    [InlineData("+ The system must be fast.")]
    [InlineData("The system must be fast.")]
    public void ListMarkersAreStripped(string line)
    {
        Assert.Contains(PrdAnalyzer.Lint(line).Findings, f => f.Rule == "SK065-R01");
    }

    [Theory]
    [InlineData("```\n- The system must be fast.\n```\n")]
    [InlineData("# The system must be fast\n> The system must be fast\n| The system must be fast |\n")]
    [InlineData("The system is quick to 5 users.\n")]
    public void NonRequirementsAreIgnored(string text)
    {
        Assert.Empty(PrdAnalyzer.Lint(text).Findings);
    }

    [Theory]
    [InlineData("- Search is fast\n", 1)]
    [InlineData("Fast page loads\n", 1)]
    [InlineData("FR-12 The system must be fast.\n", 1)]
    public void VagueTermsAreFoundWithoutModalOrWithIdentifiers(string text, int line)
    {
        Assert.Contains(PrdAnalyzer.Lint(text).Findings, f => f.Rule == "SK065-R01" && f.Line == line);
    }

    [Fact]
    public void FigureNextToTheTermSuppressesR01()
    {
        Assert.DoesNotContain(PrdAnalyzer.Lint("- Search is fast: under 200 ms.\n").Findings, f => f.Rule == "SK065-R01");
        Assert.Contains(PrdAnalyzer.Lint("- Search is fast. Retry the request when the cache is empty, the page fails or the user quits after 3 tries.\n").Findings, f => f.Rule == "SK065-R01");
    }

    [Fact]
    public void VagueTermListMatchesTheLiteScript()
    {
        var script = File.ReadAllLines(Path.Combine(RepoRoot(), "skill", "prd-acceptance-criteria-verifiable", "scripts", "vague.sh"))
            .Single(l => l.StartsWith("terms=\"", StringComparison.Ordinal));
        var terms = script["terms=\"".Length..].TrimEnd('"').Split(' ');
        Assert.Equal(PrdAnalyzer.VagueTerms().Order(StringComparer.Ordinal), terms.Order(StringComparer.Ordinal));
    }

    internal static string RepoRoot([System.Runtime.CompilerServices.CallerFilePath] string source = "")
    {
        var dir = new DirectoryInfo(Path.GetDirectoryName(source) ?? ".");
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Library.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("repository root not found");
    }

    [Fact]
    public void StoriesKeepTheOriginalWording()
    {
        var report = PrdAnalyzer.Stories("- The system must Export \"Q3-Report\" files, quickly in 2 s.\n");
        Assert.Equal("Export \"Q3-Report\" files, quickly in 2 s", report.Stories[0].Goal);
    }

    [Fact]
    public void ObservableOutcomeNeedsMoreThanADigit()
    {
        var report = PrdAnalyzer.Check("## Story S1: A\n### Scenario: x\n- Given a user\n- When the user acts\n- Then it works in 5 minutes\n");
        Assert.Contains(report.Findings, f => f.Rule == "SK065-R03");
    }

    [Fact]
    public void TwoVerbsInOneWhenAreSeveralActions()
    {
        var two = PrdAnalyzer.Check("## Story S1: A\n### Scenario: x\n- Given a user\n- When the user clicks Save and submits the form\n- Then the user sees a message\n");
        Assert.Contains(two.Findings, f => f.Rule == "SK065-R05");
        var one = PrdAnalyzer.Check("## Story S1: A\n### Scenario: x\n- Given a user\n- When the user enters a name and a password\n- Then the user sees a message\n");
        Assert.DoesNotContain(one.Findings, f => f.Rule == "SK065-R05");
    }

    [Fact]
    public void VagueTermNextToPunctuationAndFigures()
    {
        Assert.Contains(PrdAnalyzer.Lint("- The system must be (fast), simple.").Findings, f => f.Message.Contains("'fast', 'simple'", StringComparison.Ordinal));
        Assert.Empty(PrdAnalyzer.Lint("- The system must be user-friendly in 3 clicks.").Findings);
        Assert.DoesNotContain(PrdAnalyzer.Lint("- The system must be fasting.").Findings, f => f.Rule == "SK065-R01");
    }

    [Fact]
    public void AsAActorIsAccepted()
    {
        Assert.DoesNotContain(PrdAnalyzer.Lint("As a pilot I must land.").Findings, f => f.Rule == "SK065-R02");
    }

    [Fact]
    public void StoriesFromTrigger()
    {
        var report = PrdAnalyzer.Stories("- When the user clicks save, the system must display a confirmation.\n");
        var criterion = Assert.Single(report.Criteria);
        Assert.Equal("[TO DEFINE] precondition", criterion.Given);
        Assert.Equal("the user clicks save", criterion.When);
        Assert.Equal("display a confirmation", criterion.Then);
        Assert.Equal("system", report.Stories[0].Actor);
    }

    [Fact]
    public void StoriesFromState()
    {
        var report = PrdAnalyzer.Stories("- If the user is blocked, the system must display an error.\n");
        var criterion = Assert.Single(report.Criteria);
        Assert.Equal("the user is blocked", criterion.Given);
        Assert.Equal("[TO DEFINE] action", criterion.When);
        Assert.Equal("display an error", criterion.Then);
        Assert.Contains("Line 1: which action triggers S1?", report.OpenQuestions);
    }

    [Fact]
    public void StoriesWithoutOutcomeAskQuestions()
    {
        var report = PrdAnalyzer.Stories("- The user must be able to export a report.\n");
        var criterion = Assert.Single(report.Criteria);
        Assert.Equal("The user must be able to export a report", criterion.When);
        Assert.Equal("[TO DEFINE] observable outcome", criterion.Then);
        Assert.Contains("Line 1: which observable outcome shows that S1 is satisfied?", report.OpenQuestions);
        Assert.Contains("Line 1: what is the precondition of S1?", report.OpenQuestions);
        Assert.Contains("Line 1: which error case applies to S1?", report.OpenQuestions);
    }

    [Fact]
    public void StoriesSplitActionAndOutcome()
    {
        var report = PrdAnalyzer.Stories("- The user must enter a code and receive a message.\n");
        Assert.Equal("The user must enter a code", report.Criteria[0].When);
        Assert.Equal("receive a message", report.Criteria[0].Then);
    }

    [Fact]
    public void StoriesNegation()
    {
        var report = PrdAnalyzer.Stories("- The system must not display passwords.\n");
        Assert.Equal("does not display passwords", report.Criteria[0].Then);
        Assert.Equal("not display passwords", report.Stories[0].Goal);
        var plain = PrdAnalyzer.Stories("- The system must not leak.\n");
        Assert.Equal("The system must not leak", plain.Criteria[0].When);
    }

    [Fact]
    public void StoriesWithoutActorOrVagueFigure()
    {
        var report = PrdAnalyzer.Stories("- Must display a banner.\n- The system must be fast.\n");
        Assert.Equal("[TO DEFINE]", report.Stories[0].Actor);
        Assert.Contains("Line 1: who is the actor of S1?", report.OpenQuestions);
        Assert.Contains("Line 2: which measurable figure defines 'fast'?", report.OpenQuestions);
    }

    [Fact]
    public void StoriesWithEmptyRest()
    {
        var report = PrdAnalyzer.Stories("- The user must\n");
        Assert.Equal("[TO DEFINE]", report.Stories[0].Goal);
        Assert.Equal("[TO DEFINE] action", report.Criteria[0].When);
    }

    [Fact]
    public void EveryGeneratedCriterionIsComplete()
    {
        var report = PrdAnalyzer.Stories(Samples.ClearPrd);
        Assert.Equal(2, report.Criteria.Count);
        Assert.All(report.Criteria, c =>
        {
            Assert.False(string.IsNullOrWhiteSpace(c.Given));
            Assert.False(string.IsNullOrWhiteSpace(c.When));
            Assert.False(string.IsNullOrWhiteSpace(c.Then));
        });
        Assert.Empty(report.Findings);
    }

    [Fact]
    public void GeneratedMarkdownRoundTripsThroughCheck()
    {
        var markdown = Renderer.ToMarkdown(PrdAnalyzer.Stories(Samples.ClearPrd));
        var checkedReport = PrdAnalyzer.Check(markdown);
        Assert.Equal(2, checkedReport.Stories.Count);
        Assert.Equal(2, checkedReport.Criteria.Count);
    }

    [Fact]
    public void CheckParsesImplicitScenarios()
    {
        var report = PrdAnalyzer.Check("## Story Login without id\n- Given a registered user\n- When the user logs in\n- Then the user sees the dashboard\n- When the user logs out\n- Then the user sees the login page\n");
        Assert.Equal("S1", report.Stories[0].Id);
        Assert.Equal("Login without id", report.Stories[0].Goal);
        Assert.Equal(2, report.Criteria.Count);
        Assert.Equal("S1-C2", report.Criteria[1].Id);
        Assert.Equal("S1-C1", report.Criteria[0].Name);
    }

    [Fact]
    public void CheckIgnoresOrphansAndHandlesAnd()
    {
        var report = PrdAnalyzer.Check("- Given orphan\n### Scenario: lost\n## Story S1: A\n- And the user exists\n- And the user is active\n- When the user acts\n- Then the user sees a message\n- But the user sees an error\n");
        var criterion = Assert.Single(report.Criteria);
        Assert.Equal("the user exists and the user is active", criterion.Given);
        Assert.Equal("the user sees a message and the user sees an error", criterion.Then);
        Assert.Empty(report.Findings);
    }

    [Fact]
    public void CheckFlagsSequenceAndMissingThen()
    {
        var sequence = PrdAnalyzer.Check("## Story S1: A\n### Scenario: x\n- Given a registered user\n- When the user logs in and then logs out\n- Then the user sees a message\n");
        Assert.Contains(sequence.Findings, f => f.Rule == "SK065-R05");
        var missing = PrdAnalyzer.Check("## Story S1: A\n### Scenario: x\n- Given a user\n- When the user acts\n");
        Assert.Contains(missing.Findings, f => f.Rule == "SK065-R03" && f.Message.Contains("no Then step", StringComparison.Ordinal));
    }

    [Fact]
    public void CheckAcceptsCriterionKeywordAndFigures()
    {
        var report = PrdAnalyzer.Check("## Story S1: A\n- Criterion: slow path\n- Given a user\n- When the user waits\n- Then the page loads in 2 seconds\n- **Given** x\n- **When** y\n- **Then** the page shows 3 items\n");
        Assert.DoesNotContain(report.Findings, f => f.Rule == "SK065-R03");
        Assert.Equal("slow path", report.Criteria[0].Name);
        Assert.Equal(2, report.Criteria.Count);
    }

    [Fact]
    public void CheckWithoutStoriesFails()
    {
        var error = Assert.Throws<PrdacException>(() => PrdAnalyzer.Check("hello"));
        Assert.Equal("no_stories", error.Code);
    }

    [Fact]
    public void InputLimits()
    {
        Assert.Equal("empty_input", Assert.Throws<PrdacException>(() => PrdAnalyzer.Lint("  \n ")).Code);
        Assert.Equal("input_too_large", Assert.Throws<PrdacException>(() => PrdAnalyzer.Stories(new string('a', PrdAnalyzer.MaxInputLength + 1))).Code);
        Assert.Throws<ArgumentNullException>(() => PrdAnalyzer.Check(null!));
    }

    [Fact]
    public void WindowsLineEndingsAreAccepted()
    {
        var report = PrdAnalyzer.Lint("- The user must log in.\r\n- The user must not log in.\r\n");
        Assert.Contains(report.Findings, f => f.Line == 2);
    }

    [Fact]
    public void RendererJsonIsDeterministicAndEscaped()
    {
        var finding = new Finding("R", 1, "a\"b\\c\n\r\t\u0001");
        var report = new Report([], [], [finding], ["q"]);
        var json = Renderer.ToJson(report);
        Assert.Contains("\"message\": \"a\\\"b\\\\c\\n\\r\\t\\u0001\"", json, StringComparison.Ordinal);
        Assert.Equal(json, Renderer.ToJson(report));
        Assert.EndsWith("\"open_questions\": [\n    \"q\"\n  ]\n}\n", json, StringComparison.Ordinal);
    }

    [Fact]
    public void RendererMarkdown()
    {
        var clean = Renderer.ToMarkdown(PrdAnalyzer.Lint(Samples.ClearPrd));
        Assert.Contains("No findings.", clean, StringComparison.Ordinal);
        Assert.Contains("None.", clean, StringComparison.Ordinal);
        var dirty = Renderer.ToMarkdown(PrdAnalyzer.Lint(Samples.VaguePositive));
        Assert.Contains("- line 1 SK065-R01: vague term 'fast' without a figure", dirty, StringComparison.Ordinal);
        var stories = Renderer.ToMarkdown(PrdAnalyzer.Stories(Samples.ClearPrd));
        Assert.Contains("## Story S1: ", stories, StringComparison.Ordinal);
        Assert.Contains("As a user, I want ", stories, StringComparison.Ordinal);
        Assert.Throws<ArgumentNullException>(() => Renderer.ToJson(null!));
        Assert.Throws<ArgumentNullException>(() => Renderer.ToMarkdown(null!));
    }

    [Fact]
    public void CatalogListsSevenRules()
    {
        Assert.Equal(7, RuleCatalog.All.Count);
        Assert.Equal("SK065-R01", RuleCatalog.All[0].Id);
        Assert.Equal("SK065-R07", RuleCatalog.All[6].Id);
        Assert.Contains("\"SK065-R03\"", Renderer.ToRules("json"), StringComparison.Ordinal);
        Assert.Contains("- SK065-R04: story without error case", Renderer.ToRules("md"), StringComparison.Ordinal);
    }

    [Fact]
    public void ExceptionConstructors()
    {
        var cause = new InvalidOperationException("cause");
        Assert.Equal("error", new PrdacException().Code);
        Assert.Equal("custom", new PrdacException("custom").Message);
        Assert.Same(cause, new PrdacException("custom", cause).InnerException);
        Assert.Equal("error", new PrdacException("custom", cause).Code);
        Assert.Equal("c1", new PrdacException("c1", "m").Code);
    }
}
