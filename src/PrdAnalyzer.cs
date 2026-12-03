using System.Globalization;

namespace Trysac.PrdAcceptanceCriteriaVerifiable;

/// <summary>Analyzes PRDs and story documents against the SK065 rules. Lexicon data only, never executed.</summary>
public static class PrdAnalyzer
{
    /// <summary>Maximum accepted input length in characters.</summary>
    public const int MaxInputLength = 1_048_576;

    /// <summary>Marker for text the source document does not define.</summary>
    public const string Placeholder = "[TO DEFINE]";

    private const string TbdPrecondition = Placeholder + " precondition";
    private const string TbdAction = Placeholder + " action";
    private const string TbdOutcome = Placeholder + " observable outcome";

    private static readonly char[] Delimiters = [' ', ':'];
    private static readonly HashSet<string> Modals = ToSet("must shall should will debe deben deberá deberán puede pueden");
    private static readonly HashSet<string> Negations = ToSet("not never no nunca");
    private const string VagueList = "fast faster quick quickly easy easily intuitive user-friendly simple seamless robust scalable efficient flexible modern rápido rápida rápidamente fácil fácilmente intuitivo intuitiva sencillo sencilla eficiente escalable robusto robusta";
    private const int FigureWindow = 4;
    private static readonly HashSet<string> Vague = ToSet(VagueList);
    private static readonly HashSet<string> Connectors = ToSet("and y then luego or o");
    private static readonly HashSet<string> ActionVerbs = ToSet("click clicks press presses tap taps submit submits enter enters type types select selects choose chooses open opens close closes log logs sign signs upload uploads download downloads save saves send sends confirm confirms fill fills navigate navigates visit visits pay pays delete deletes search searches haz hace hacen envía ingresa selecciona abre cierra guarda elimina");
    private static readonly HashSet<string> Actors = ToSet("user users admin admins administrator administrators customer customers visitor visitors guest guests member members operator operators system api service app application server client developer developers agent usuario usuarios administrador administradores cliente clientes visitante visitantes sistema servicio aplicación servidor desarrollador");
    private static readonly HashSet<string> Triggers = ToSet("when after once cuando después tras");
    private static readonly HashSet<string> States = ToSet("if while si given");
    private static readonly HashSet<string> Observable = ToSet("see sees seen display displays displayed show shows shown return returns returned respond responds response receive receives received redirect redirects redirected contain contains send sends sent create creates created delete deletes deleted update updates updated list lists listed reject rejects rejected deny denies denied appear appears save saves saved store stores stored notify notified equal equals loads visible muestra devuelve recibe redirige contiene envía crea elimina actualiza guarda aparece");
    private static readonly HashSet<string> ErrorWords = ToSet("error errors invalid fails fail failure failed rejected rejects denied unauthorized forbidden timeout expired missing incorrect wrong cannot unavailable offline empty inválido inválida falla rechazado denegado incorrecto vacío vacía");

    /// <summary>Lints a PRD: vague terms (R01), missing actors (R02) and contradictions (R06).</summary>
    /// <param name="text">The PRD in Markdown.</param>
    /// <returns>A report with findings only.</returns>
    /// <exception cref="PrdacException">The input is empty or larger than <see cref="MaxInputLength"/>.</exception>
    public static Report Lint(string text)
    {
        var candidates = Candidates(Prepare(text));
        return new Report([], [], LintRequirements(candidates, Extract(candidates)), []);
    }

    /// <summary>The vague terms the analyzer flags (mirrors <c>data/vague.txt</c>).</summary>
    /// <returns>The terms in list order.</returns>
    public static IReadOnlyList<string> VagueTerms() => VagueList.Split(' ');

    /// <summary>Drafts one story and one Given/When/Then criterion per requirement; undefined parts become open questions.</summary>
    /// <param name="text">The PRD in Markdown.</param>
    /// <returns>A report with stories, criteria, lint findings and open questions.</returns>
    /// <exception cref="PrdacException">The input is empty or larger than <see cref="MaxInputLength"/>.</exception>
    public static Report Stories(string text)
    {
        var candidates = Candidates(Prepare(text));
        var requirements = Extract(candidates);
        var stories = new List<Story>();
        var criteria = new List<Criterion>();
        var questions = new List<string>();
        var number = 0;
        foreach (var r in requirements)
        {
            number++;
            var id = "S" + number.ToString(CultureInfo.InvariantCulture);
            var line = r.Line.ToString(CultureInfo.InvariantCulture);
            var actor = FindActor(r);
            if (actor is null)
            {
                actor = Placeholder;
                questions.Add($"Line {line}: who is the actor of {id}?");
            }

            foreach (var term in UnfiguredVague(r.Text))
            {
                questions.Add($"Line {line}: which measurable figure defines '{term}'?");
            }

            var negation = r.Negated ? "does not " : string.Empty;
            var rest = r.Rest;
            var k = rest.FindIndex(Observable.Contains);
            string action;
            string outcome;
            if (r.Trigger is not null)
            {
                action = r.Trigger;
                outcome = k >= 0 ? negation + Slice(r, 0, rest.Count) : TbdOutcome;
            }
            else if (k < 0)
            {
                action = rest.Count > 0 ? Subject(r, actor) + Slice(r, 0, rest.Count) : TbdAction;
                outcome = TbdOutcome;
            }
            else if (k == 0)
            {
                action = TbdAction;
                outcome = negation + Slice(r, 0, rest.Count);
            }
            else
            {
                var end = k;
                while (end > 0 && Connectors.Contains(rest[end - 1]))
                {
                    end--;
                }

                action = end > 0 ? Subject(r, actor) + Slice(r, 0, end) : TbdAction;
                outcome = negation + Slice(r, k, rest.Count);
            }

            var given = r.Given ?? TbdPrecondition;
            if (given == TbdPrecondition)
            {
                questions.Add($"Line {line}: what is the precondition of {id}?");
            }

            if (action == TbdAction)
            {
                questions.Add($"Line {line}: which action triggers {id}?");
            }

            if (outcome == TbdOutcome)
            {
                questions.Add($"Line {line}: which observable outcome shows that {id} is satisfied?");
            }

            questions.Add($"Line {line}: which error case applies to {id}?");
            var goal = rest.Count > 0 ? (r.Negated ? "not " : string.Empty) + Slice(r, 0, rest.Count) : Placeholder;
            stories.Add(new Story(id, actor, goal, r.Line));
            criteria.Add(new Criterion(id + "-C1", id, "Main flow", given, action, outcome));
        }

        return new Report(stories, criteria, LintRequirements(candidates, requirements), questions);
    }

    /// <summary>Checks a stories document: R03, R04, R05 and R07.</summary>
    /// <param name="text">Markdown with <c>## Story</c> headings, <c>Scenario:</c> lines and Given/When/Then steps.</param>
    /// <returns>A report with the parsed stories, criteria and findings.</returns>
    /// <exception cref="PrdacException">The input is empty, too large, or holds no story (code <c>no_stories</c>).</exception>
    public static Report Check(string text)
    {
        var lines = Prepare(text);
        var builders = new List<StoryBuilder>();
        StoryBuilder? story = null;
        CriterionBuilder? current = null;
        for (var i = 0; i < lines.Length; i++)
        {
            var raw = lines[i].Trim();
            var isHeading = raw.StartsWith('#');
            var body = raw.TrimStart('#', '-', '*', '+', '>', ' ', '\t');
            if (body.Length == 0)
            {
                continue;
            }

            var (keyword, remainder) = SplitKeyword(body);
            if (isHeading && keyword == "story")
            {
                story = NewStory(builders.Count + 1, remainder, i + 1);
                builders.Add(story);
                current = null;
            }
            else if (keyword is "scenario" or "criterion")
            {
                if (story is not null)
                {
                    current = new CriterionBuilder(i + 1, remainder);
                    story.Criteria.Add(current);
                }
            }
            else if (keyword is "given" or "when" or "then" or "and" or "but")
            {
                if (story is not null)
                {
                    current = ApplyStep(story, current, keyword, remainder, i + 1);
                }
            }
            else if (isHeading)
            {
                story = null;
                current = null;
            }
        }

        if (builders.Count == 0)
        {
            throw new PrdacException("no_stories", "no story heading found");
        }

        var stories = new List<Story>();
        var criteria = new List<Criterion>();
        var findings = new List<Finding>();
        foreach (var sb in builders)
        {
            stories.Add(new Story(sb.Id, string.Empty, sb.Title, sb.Line));
            if (sb.Criteria.Count == 0)
            {
                findings.Add(new Finding(RuleCatalog.R07, sb.Line, $"story {sb.Id} has no criteria"));
                continue;
            }

            var hasError = false;
            var index = 0;
            foreach (var c in sb.Criteria)
            {
                index++;
                var cid = sb.Id + "-C" + index.ToString(CultureInfo.InvariantCulture);
                criteria.Add(new Criterion(
                    cid,
                    sb.Id,
                    c.Name.Length > 0 ? c.Name : cid,
                    string.Join(" and ", c.Givens),
                    string.Join(" and ", c.Whens),
                    string.Join(" and ", c.Thens)));
                if (c.Thens.Count == 0)
                {
                    findings.Add(new Finding(RuleCatalog.R03, c.Line, $"criterion {cid} has no Then step"));
                }
                else if (!c.Thens.Exists(HasObservable))
                {
                    findings.Add(new Finding(RuleCatalog.R03, c.Line, $"criterion {cid} has no observable outcome"));
                }

                if (c.Whens.Count > 1 || c.Whens.Exists(HasSequence))
                {
                    findings.Add(new Finding(RuleCatalog.R05, c.Line, $"criterion {cid} has several actions"));
                }

                var all = c.Givens.Concat(c.Whens).Concat(c.Thens).Append(c.Name);
                if (Words(string.Join(' ', all)).Exists(ErrorWords.Contains))
                {
                    hasError = true;
                }
            }

            if (!hasError)
            {
                findings.Add(new Finding(RuleCatalog.R04, sb.Line, $"story {sb.Id} has no error case"));
            }
        }

        return new Report(stories, criteria, Sort(findings), []);
    }

    private static HashSet<string> ToSet(string words) => new(words.Split(' '), StringComparer.Ordinal);

    private static string[] Prepare(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length > MaxInputLength)
        {
            throw new PrdacException("input_too_large", "input exceeds the 1048576 character limit");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new PrdacException("empty_input", "input is empty");
        }

        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
    }

    private static List<Token> Tokenize(string text)
    {
        var tokens = new List<Token>();
        var start = -1;
        for (var i = 0; i <= text.Length; i++)
        {
            var inWord = i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '-' || text[i] == '\'');
            if (inWord)
            {
                if (start < 0)
                {
                    start = i;
                }

                continue;
            }

            if (start >= 0)
            {
                AddToken(tokens, text, start, i);
                start = -1;
            }
        }

        return tokens;
    }

    private static void AddToken(List<Token> tokens, string text, int start, int end)
    {
        var from = start;
        var to = end;
        while (from < to && (text[from] == '-' || text[from] == '\''))
        {
            from++;
        }

        while (to > from && (text[to - 1] == '-' || text[to - 1] == '\''))
        {
            to--;
        }

        if (to > from)
        {
            tokens.Add(new Token(text[from..to].ToLowerInvariant(), from, to));
        }
    }

    private static List<string> Words(string text) => Tokenize(text).ConvertAll(t => t.Word);

    private static string Slice(Requirement r, int from, int to) =>
        r.Body[r.RestTokens[from].Start..r.RestTokens[to - 1].End];

    private static string Subject(Requirement r, string actor) =>
        r.Prefix.Count > 0 ? r.Lead + " " : actor + " " + r.Lead + " ";

    private static bool HasObservable(string text) => Words(text).Exists(Observable.Contains);

    private static bool HasSequence(string text)
    {
        var words = Words(text.Replace(',', ' '));
        var segments = 0;
        var hasVerb = false;
        foreach (var word in words)
        {
            if (Connectors.Contains(word))
            {
                if (hasVerb)
                {
                    segments++;
                }

                hasVerb = false;
            }
            else if (ActionVerbs.Contains(word))
            {
                hasVerb = true;
            }
        }

        return segments + (hasVerb ? 1 : 0) > 1;
    }

    private static bool HasFigureNear(List<string> words, int index)
    {
        var last = Math.Min(words.Count - 1, index + FigureWindow);
        for (var j = Math.Max(0, index - FigureWindow); j <= last; j++)
        {
            if (j != index && char.IsDigit(words[j][0]))
            {
                return true;
            }
        }

        return false;
    }

    private static List<string> UnfiguredVague(string text)
    {
        var words = Words(text);
        var terms = new List<string>();
        for (var i = 0; i < words.Count; i++)
        {
            if (Vague.Contains(words[i]) && !terms.Contains(words[i]) && !HasFigureNear(words, i))
            {
                terms.Add(words[i]);
            }
        }

        return terms;
    }

    private static List<Finding> Sort(List<Finding> findings) =>
        findings.OrderBy(f => f.Line).ThenBy(f => f.Rule, StringComparer.Ordinal).ToList();

    private static string StripMarker(string line)
    {
        var t = line.Trim();
        if (t.Length > 1 && (t[0] == '-' || t[0] == '*' || t[0] == '+') && t[1] == ' ')
        {
            return t[2..].Trim();
        }

        var i = 0;
        while (i < t.Length && char.IsDigit(t[i]))
        {
            i++;
        }

        if (i > 0 && i < t.Length - 1 && (t[i] == '.' || t[i] == ')') && t[i + 1] == ' ')
        {
            return t[(i + 1)..].Trim();
        }

        return t;
    }

    private static List<Requirement> Extract(List<Candidate> candidates)
    {
        var result = new List<Requirement>();
        foreach (var c in candidates)
        {
            var requirement = ParseRequirement(c.Line, c.Text);
            if (requirement is not null)
            {
                result.Add(requirement);
            }
        }

        return result;
    }

    private static List<Candidate> Candidates(string[] lines)
    {
        var result = new List<Candidate>();
        var inFence = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;
                continue;
            }

            if (inFence || trimmed.Length == 0 || trimmed[0] == '#' || trimmed[0] == '>' || trimmed[0] == '|')
            {
                continue;
            }

            result.Add(new Candidate(i + 1, StripMarker(trimmed)));
        }

        return result;
    }

    private static Requirement? ParseRequirement(int line, string text)
    {
        if (!Words(text).Exists(Modals.Contains))
        {
            return null;
        }

        string? given = null;
        string? trigger = null;
        var body = text;
        var space = text.IndexOf(' ', StringComparison.Ordinal);
        var comma = text.IndexOf(',', StringComparison.Ordinal);
        if (space > 0 && comma > space)
        {
            var lead = text[..space].ToLowerInvariant();
            var clause = text[(space + 1)..comma].Trim();
            var tail = text[(comma + 1)..];
            if (clause.Length > 0 && (Triggers.Contains(lead) || States.Contains(lead)) && Words(tail).Exists(Modals.Contains))
            {
                body = tail;
                if (Triggers.Contains(lead))
                {
                    trigger = clause;
                }
                else
                {
                    given = clause;
                }
            }
        }

        var tokens = Tokenize(body);
        var index = tokens.FindIndex(t => Modals.Contains(t.Word));
        var prefix = tokens.GetRange(0, index).ConvertAll(t => t.Word);
        var rest = tokens.GetRange(index + 1, tokens.Count - index - 1);
        var negated = false;
        var leadEnd = tokens[index].End;
        if (prefix.Count > 0 && Negations.Contains(prefix[^1]))
        {
            negated = true;
            prefix.RemoveAt(prefix.Count - 1);
        }
        else if (rest.Count > 0 && Negations.Contains(rest[0].Word))
        {
            negated = true;
            leadEnd = rest[0].End;
            rest.RemoveAt(0);
        }

        var subject = body[tokens[0].Start..leadEnd];
        return new Requirement(line, text, body, subject, given, trigger, prefix, rest, negated);
    }

    private static string? FindActor(Requirement r)
    {
        for (var i = 0; i < r.Prefix.Count; i++)
        {
            if (Actors.Contains(r.Prefix[i]))
            {
                return r.Prefix[i];
            }

            if (r.Prefix[i] == "as" && i + 2 < r.Prefix.Count && r.Prefix[i + 1] is "a" or "an")
            {
                return r.Prefix[i + 2];
            }
        }

        return null;
    }

    private static string Join(List<string> words) => string.Join(' ', words);

    private static List<Finding> LintRequirements(List<Candidate> candidates, List<Requirement> requirements)
    {
        var findings = new List<Finding>();
        foreach (var c in candidates)
        {
            var vague = UnfiguredVague(c.Text);
            if (vague.Count > 0)
            {
                findings.Add(new Finding(RuleCatalog.R01, c.Line, "vague term '" + string.Join("', '", vague) + "' without a figure"));
            }
        }

        var seen = new Dictionary<string, Requirement>(StringComparer.Ordinal);
        foreach (var r in requirements)
        {
            if (FindActor(r) is null)
            {
                findings.Add(new Finding(RuleCatalog.R02, r.Line, "requirement has no actor"));
            }

            if (r.RestTokens.Count > 0)
            {
                var key = Join(r.Prefix) + "|" + Join(r.Rest);
                var mine = (r.Negated ? "n|" : "p|") + key;
                var other = (r.Negated ? "p|" : "n|") + key;
                if (seen.TryGetValue(other, out var earlier))
                {
                    findings.Add(new Finding(
                        RuleCatalog.R06,
                        r.Line,
                        "contradicts the requirement on line " + earlier.Line.ToString(CultureInfo.InvariantCulture)));
                }

                seen.TryAdd(mine, r);
            }
        }

        return Sort(findings);
    }

    private static (string Keyword, string Remainder) SplitKeyword(string body)
    {
        var end = body.IndexOfAny(Delimiters);
        if (end < 0)
        {
            return (body.TrimEnd('*').ToLowerInvariant(), string.Empty);
        }

        return (body[..end].TrimEnd('*').ToLowerInvariant(), body[end..].TrimStart(':', ' ', '*').Trim());
    }

    private static StoryBuilder NewStory(int number, string remainder, int line)
    {
        var id = "S" + number.ToString(CultureInfo.InvariantCulture);
        var title = remainder;
        var colon = remainder.IndexOf(':', StringComparison.Ordinal);
        if (colon > 0)
        {
            var candidate = remainder[..colon].Trim();
            if (candidate.Length > 0 && !candidate.Contains(' ', StringComparison.Ordinal))
            {
                id = candidate;
                title = remainder[(colon + 1)..].Trim();
            }
        }

        return new StoryBuilder(id, title, line);
    }

    private static CriterionBuilder ApplyStep(StoryBuilder story, CriterionBuilder? crit, string keyword, string text, int line)
    {
        var phase = keyword switch
        {
            "given" => 0,
            "when" => 1,
            "then" => 2,
            _ => -1,
        };
        var current = crit;
        if (current is null || (phase == 0 && current.Phase >= 1) || (phase == 1 && current.Phase == 2))
        {
            current = new CriterionBuilder(line, string.Empty);
            story.Criteria.Add(current);
        }

        if (phase >= 0)
        {
            current.Phase = phase;
        }
        else if (current.Phase < 0)
        {
            current.Phase = 0;
        }

        var target = current.Phase switch
        {
            0 => current.Givens,
            1 => current.Whens,
            _ => current.Thens,
        };
        target.Add(text);
        return current;
    }

    private sealed record Token(string Word, int Start, int End);

    private sealed record Candidate(int Line, string Text);

    private sealed record Requirement(int Line, string Text, string Body, string Lead, string? Given, string? Trigger, List<string> Prefix, List<Token> RestTokens, bool Negated)
    {
        public List<string> Rest => RestTokens.ConvertAll(t => t.Word);
    }

    private sealed class StoryBuilder(string id, string title, int line)
    {
        public string Id { get; } = id;

        public string Title { get; } = title;

        public int Line { get; } = line;

        public List<CriterionBuilder> Criteria { get; } = [];
    }

    private sealed class CriterionBuilder(int line, string name)
    {
        public int Line { get; } = line;

        public string Name { get; } = name;

        public int Phase { get; set; } = -1;

        public List<string> Givens { get; } = [];

        public List<string> Whens { get; } = [];

        public List<string> Thens { get; } = [];
    }
}
