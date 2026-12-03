using System.Text;

namespace Trysac.PrdAcceptanceCriteriaVerifiable;

/// <summary>The prdac command line: lint, stories, check and rules. No network, no environment reads.</summary>
public static class Cli
{
    /// <summary>Exit code when there are no findings.</summary>
    public const int ExitOk = 0;

    /// <summary>Exit code when there are findings.</summary>
    public const int ExitFindings = 1;

    /// <summary>Exit code on a usage error.</summary>
    public const int ExitUsage = 2;

    private const string Usage = "usage: prdac <lint|stories|check> <file.md> [--format json|md] | prdac rules [--format json|md]";

    /// <summary>Runs the CLI reading files from disk.</summary>
    /// <param name="args">Arguments after the program name.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The exit code.</returns>
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error) =>
        Run(args, output, error, ReadFileLimited);

    /// <summary>Runs the CLI with an injected file reader.</summary>
    /// <param name="args">Arguments after the program name.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <param name="readFile">Reads the text of a path.</param>
    /// <returns>0 without findings, 1 with findings, 2 on a usage or input error.</returns>
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error, Func<string, string> readFile)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(readFile);
        try
        {
            return Execute(args, output, readFile);
        }
        catch (PrdacException ex)
        {
            return Fail(error, ex.Message);
        }
        catch (IOException ex)
        {
            return Fail(error, ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Fail(error, ex.Message);
        }
    }

    /// <summary>Reads a UTF-8 file, rejecting files larger than four times the character limit.</summary>
    /// <param name="path">The file path.</param>
    /// <returns>The file text.</returns>
    /// <exception cref="PrdacException">The file is too large.</exception>
    public static string ReadFileLimited(string path)
    {
        var info = new FileInfo(path);
        if (info.Exists && info.Length > 4L * PrdAnalyzer.MaxInputLength)
        {
            throw new PrdacException("input_too_large", "file exceeds the size limit");
        }

        return File.ReadAllText(path, Encoding.UTF8);
    }

    private static int Fail(TextWriter error, string message)
    {
        error.Write("prdac: " + Clip(message) + "\n");
        return ExitUsage;
    }

    private static string Clip(string text) => text.Length <= 200 ? text : text[..200];

    private static int Execute(IReadOnlyList<string> args, TextWriter output, Func<string, string> readFile)
    {
        if (args.Count == 0)
        {
            throw new PrdacException("usage", Usage);
        }

        var command = args[0];
        if (command is not ("lint" or "stories" or "check" or "rules"))
        {
            throw new PrdacException("usage", "unknown command: " + Clip(command));
        }

        string? path = null;
        var format = "md";
        for (var i = 1; i < args.Count; i++)
        {
            var arg = args[i];
            if (arg == "--format")
            {
                i++;
                if (i >= args.Count)
                {
                    throw new PrdacException("usage", "--format needs a value");
                }

                format = args[i];
            }
            else if (arg.StartsWith("--format=", StringComparison.Ordinal))
            {
                format = arg["--format=".Length..];
            }
            else if (arg.StartsWith('-'))
            {
                throw new PrdacException("usage", "unknown option: " + Clip(arg));
            }
            else if (path is not null)
            {
                throw new PrdacException("usage", "too many arguments");
            }
            else
            {
                path = arg;
            }
        }

        if (format is not ("json" or "md"))
        {
            throw new PrdacException("usage", "format must be json or md");
        }

        if (command == "rules")
        {
            if (path is not null)
            {
                throw new PrdacException("usage", "rules takes no file");
            }

            output.Write(Renderer.ToRules(format));
            return ExitOk;
        }

        if (path is null)
        {
            throw new PrdacException("usage", "missing file argument");
        }

        var text = readFile(path);
        var report = command switch
        {
            "lint" => PrdAnalyzer.Lint(text),
            "stories" => PrdAnalyzer.Stories(text),
            _ => PrdAnalyzer.Check(text),
        };
        output.Write(format == "json" ? Renderer.ToJson(report) : Renderer.ToMarkdown(report));
        return report.Findings.Count > 0 ? ExitFindings : ExitOk;
    }
}
