using FsCheck.Xunit;

namespace Trysac.PrdAcceptanceCriteriaVerifiable.Tests;

/// <summary>Property tests: analysis is deterministic and fails only with the typed error.</summary>
public class PrdacPropertiesTests
{
    [Property]
    public bool LintIsDeterministic(string? text)
    {
        var input = text ?? "x";
        try
        {
            return Renderer.ToJson(PrdAnalyzer.Lint(input)) == Renderer.ToJson(PrdAnalyzer.Lint(input));
        }
        catch (PrdacException)
        {
            return true;
        }
    }

    [Property]
    public bool StoriesCriteriaAreComplete(string? text)
    {
        try
        {
            return PrdAnalyzer.Stories(text ?? "x").Criteria.All(c => c.Given.Length > 0 && c.When.Length > 0 && c.Then.Length > 0);
        }
        catch (PrdacException)
        {
            return true;
        }
    }
}
