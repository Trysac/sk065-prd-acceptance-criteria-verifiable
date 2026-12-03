namespace Trysac.PrdAcceptanceCriteriaVerifiable;

/// <summary>A rule violation found in a document.</summary>
/// <param name="Rule">Rule id such as SK065-R01.</param>
/// <param name="Line">1-based line of the violation.</param>
/// <param name="Message">Short description of the violation.</param>
public sealed record Finding(string Rule, int Line, string Message);

/// <summary>A user story.</summary>
/// <param name="Id">Story id such as S1.</param>
/// <param name="Actor">The actor, or the placeholder when undefined; empty when parsed from a stories document.</param>
/// <param name="Goal">What the actor wants.</param>
/// <param name="Line">1-based source line.</param>
public sealed record Story(string Id, string Actor, string Goal, int Line);

/// <summary>A Given/When/Then acceptance criterion.</summary>
/// <param name="Id">Criterion id such as S1-C1.</param>
/// <param name="StoryId">Id of the owning story.</param>
/// <param name="Name">Criterion name.</param>
/// <param name="Given">Precondition.</param>
/// <param name="When">Action.</param>
/// <param name="Then">Observable result.</param>
public sealed record Criterion(string Id, string StoryId, string Name, string Given, string When, string Then);

/// <summary>The result of an analysis.</summary>
/// <param name="Stories">Stories in document order.</param>
/// <param name="Criteria">Criteria in document order.</param>
/// <param name="Findings">Findings sorted by line then rule id.</param>
/// <param name="OpenQuestions">Things the source does not define.</param>
public sealed record Report(
    IReadOnlyList<Story> Stories,
    IReadOnlyList<Criterion> Criteria,
    IReadOnlyList<Finding> Findings,
    IReadOnlyList<string> OpenQuestions);

/// <summary>Description of a rule.</summary>
/// <param name="Id">Rule id.</param>
/// <param name="Title">Short title.</param>
public sealed record RuleInfo(string Id, string Title);

/// <summary>The catalog of SK065 rules.</summary>
public static class RuleCatalog
{
    internal const string R01 = "SK065-R01";
    internal const string R02 = "SK065-R02";
    internal const string R03 = "SK065-R03";
    internal const string R04 = "SK065-R04";
    internal const string R05 = "SK065-R05";
    internal const string R06 = "SK065-R06";
    internal const string R07 = "SK065-R07";

    /// <summary>Gets every rule in id order.</summary>
    public static IReadOnlyList<RuleInfo> All { get; } =
    [
        new RuleInfo(R01, "vague term without a figure"),
        new RuleInfo(R02, "requirement without actor"),
        new RuleInfo(R03, "criterion without observable outcome"),
        new RuleInfo(R04, "story without error case"),
        new RuleInfo(R05, "criterion with several actions"),
        new RuleInfo(R06, "contradictory requirement"),
        new RuleInfo(R07, "story without criteria"),
    ];
}
