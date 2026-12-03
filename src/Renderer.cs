using System.Globalization;
using System.Text;

namespace Trysac.PrdAcceptanceCriteriaVerifiable;

/// <summary>Renders reports as deterministic JSON or Markdown (LF line endings, stable order).</summary>
public static class Renderer
{
    /// <summary>Renders a report as JSON with the keys stories, criteria, findings and open_questions.</summary>
    /// <param name="report">The report.</param>
    /// <returns>The JSON text ending with a newline.</returns>
    public static string ToJson(Report report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var sb = new StringBuilder("{\n");
        AppendArray(
            sb,
            "stories",
            report.Stories.Select(s => "{\"id\": " + Quote(s.Id) + ", \"actor\": " + Quote(s.Actor) + ", \"goal\": " + Quote(s.Goal) + ", \"line\": " + Num(s.Line) + "}").ToList(),
            false);
        AppendArray(
            sb,
            "criteria",
            report.Criteria.Select(c => "{\"id\": " + Quote(c.Id) + ", \"story\": " + Quote(c.StoryId) + ", \"name\": " + Quote(c.Name) + ", \"given\": " + Quote(c.Given) + ", \"when\": " + Quote(c.When) + ", \"then\": " + Quote(c.Then) + "}").ToList(),
            false);
        AppendArray(
            sb,
            "findings",
            report.Findings.Select(f => "{\"rule\": " + Quote(f.Rule) + ", \"line\": " + Num(f.Line) + ", \"message\": " + Quote(f.Message) + "}").ToList(),
            false);
        AppendArray(sb, "open_questions", report.OpenQuestions.Select(Quote).ToList(), true);
        sb.Append("}\n");
        return sb.ToString();
    }

    /// <summary>Renders a report as Markdown; the story and scenario layout is readable by <see cref="PrdAnalyzer.Check"/>.</summary>
    /// <param name="report">The report.</param>
    /// <returns>The Markdown text ending with a newline.</returns>
    public static string ToMarkdown(Report report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var sb = new StringBuilder("# prdac report\n\n");
        foreach (var story in report.Stories)
        {
            sb.Append("## Story ").Append(story.Id).Append(": ").Append(story.Goal).Append('\n');
            if (story.Actor.Length > 0)
            {
                sb.Append("As a ").Append(story.Actor).Append(", I want ").Append(story.Goal).Append(". (line ").Append(Num(story.Line)).Append(")\n");
            }

            sb.Append('\n');
            foreach (var c in report.Criteria.Where(c => c.StoryId == story.Id))
            {
                sb.Append("### Scenario: ").Append(c.Name).Append('\n');
                sb.Append("- Given ").Append(c.Given).Append('\n');
                sb.Append("- When ").Append(c.When).Append('\n');
                sb.Append("- Then ").Append(c.Then).Append("\n\n");
            }
        }

        sb.Append("## Findings\n\n");
        if (report.Findings.Count == 0)
        {
            sb.Append("No findings.\n");
        }

        foreach (var f in report.Findings)
        {
            sb.Append("- line ").Append(Num(f.Line)).Append(' ').Append(f.Rule).Append(": ").Append(f.Message).Append('\n');
        }

        sb.Append("\n## Open questions\n\n");
        if (report.OpenQuestions.Count == 0)
        {
            sb.Append("None.\n");
        }

        foreach (var q in report.OpenQuestions)
        {
            sb.Append("- ").Append(q).Append('\n');
        }

        return sb.ToString();
    }

    /// <summary>Renders the rule catalog.</summary>
    /// <param name="format">Either <c>json</c> or <c>md</c>.</param>
    /// <returns>The rendered catalog.</returns>
    public static string ToRules(string format)
    {
        var sb = new StringBuilder();
        if (format == "json")
        {
            var items = RuleCatalog.All.Select(r => "{\"id\": " + Quote(r.Id) + ", \"title\": " + Quote(r.Title) + "}").ToList();
            sb.Append("{\n");
            AppendArray(sb, "rules", items, true);
            sb.Append("}\n");
            return sb.ToString();
        }

        sb.Append("# Rules\n\n");
        foreach (var r in RuleCatalog.All)
        {
            sb.Append("- ").Append(r.Id).Append(": ").Append(r.Title).Append('\n');
        }

        return sb.ToString();
    }

    private static string Num(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static void AppendArray(StringBuilder sb, string name, List<string> items, bool last)
    {
        sb.Append("  \"").Append(name).Append("\": ");
        if (items.Count == 0)
        {
            sb.Append("[]");
        }
        else
        {
            sb.Append("[\n");
            for (var i = 0; i < items.Count; i++)
            {
                sb.Append("    ").Append(items[i]);
                if (i < items.Count - 1)
                {
                    sb.Append(',');
                }

                sb.Append('\n');
            }

            sb.Append("  ]");
        }

        if (!last)
        {
            sb.Append(',');
        }

        sb.Append('\n');
    }

    private static string Quote(string value)
    {
        var sb = new StringBuilder("\"");
        foreach (var c in value)
        {
            switch (c)
            {
                case '"':
                    sb.Append("\\\"");
                    break;
                case '\\':
                    sb.Append("\\\\");
                    break;
                case '\n':
                    sb.Append("\\n");
                    break;
                case '\r':
                    sb.Append("\\r");
                    break;
                case '\t':
                    sb.Append("\\t");
                    break;
                default:
                    if (c < ' ')
                    {
                        sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        sb.Append(c);
                    }

                    break;
            }
        }

        return sb.Append('"').ToString();
    }
}
