using Xunit;

namespace Trysac.PrdAcceptanceCriteriaVerifiable.Tests;

/// <summary>Checks the published documents and the lite skill (never the private pack).</summary>
public class RepoDocsTests
{
    private static string Root([System.Runtime.CompilerServices.CallerFilePath] string source = "")
    {
        foreach (var start in new[] { Path.GetDirectoryName(source) ?? ".", Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var dir = new DirectoryInfo(start);
            while (dir is not null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "README.md"))
                    && File.Exists(Path.Combine(dir.FullName, "Library.sln")))
                {
                    return dir.FullName;
                }

                dir = dir.Parent;
            }
        }

        throw new InvalidOperationException("repository root not found");
    }

    private static string Read(string relative) =>
        File.ReadAllText(Path.Combine(Root(), relative));

    [Fact]
    public void ReadmeHasSectionsAndIsShort()
    {
        var text = Read("README.md");
        Assert.Contains("## Install", text, StringComparison.Ordinal);
        Assert.Contains("## Usage", text, StringComparison.Ordinal);
        Assert.Contains("## Exit codes", text, StringComparison.Ordinal);
        Assert.True(text.Split('\n').Length <= 71, "README.md has at most 70 lines");
        using var output = new StringWriter();
        using var error = new StringWriter();
        var args = "rules --format md".Split(' ');
        Assert.Equal(0, Cli.Run(args, output, error, _ => string.Empty));
        Assert.Contains("SK065-R01", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void DocsExist()
    {
        Assert.NotEmpty(Read("docs/usage.md"));
        Assert.NotEmpty(Read("docs/rules.md"));
        Assert.Contains("SK065-R01", Read("docs/rules.md"), StringComparison.Ordinal);
    }

    [Fact]
    public void LiteSkillFrontmatterHasUseWhen()
    {
        var text = Read("skill/prd-acceptance-criteria-verifiable/SKILL.md");
        Assert.Contains("name: prd-acceptance-criteria-verifiable", text, StringComparison.Ordinal);
        Assert.Contains("Use when", text, StringComparison.Ordinal);
    }

    [Fact]
    public void PublishedDocsDoNotReferencePrivatePack()
    {
        var text = Read("README.md");
        Assert.DoesNotContain("pro/prd-acceptance-criteria-verifiable/", text, StringComparison.Ordinal);
        Assert.DoesNotContain("templates/report.md", text, StringComparison.Ordinal);
        Assert.DoesNotContain("pro/listing.md", text, StringComparison.Ordinal);
    }
}
