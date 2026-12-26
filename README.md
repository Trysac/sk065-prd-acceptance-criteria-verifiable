# prd-acceptance-criteria-verifiable

Turn a PRD into user stories with Given/When/Then acceptance criteria and flag vague terms and
untestable requirements. File-only: no network, no environment reads, deterministic output.

The repository holds the C# library `Trysac.PrdAcceptanceCriteriaVerifiable` (the `prdac` command line is
`Cli.Run`, hosted by `cli/`), the free skill under `skill/prd-acceptance-criteria-verifiable/` and the rule docs.

## Install

The NuGet package is not published yet. Reference the library from a checkout:

```sh
git clone https://github.com/Trysac/sk065-prd-acceptance-criteria-verifiable.git
dotnet add <your-project>.csproj reference sk065-prd-acceptance-criteria-verifiable/src/Library.csproj
```

From a checkout, run the command line with `dotnet run --project cli -- lint prd.md`; `dotnet publish cli -c Release` produces the `prdac` executable.

The free skill works without building anything: copy `skill/prd-acceptance-criteria-verifiable/`
into your agent skills folder and run `sh scripts/vague.sh prd.md`.

## Usage

```sh
prdac lint prd.md [--format json|md]
prdac stories prd.md
prdac check stories.md
prdac rules
```

Example input `prd.md`:

```
- The system must be fast.
```

Run `prdac lint prd.md`; output:

```
# prdac report

## Findings

- line 1 SK065-R01: vague term 'fast' without a figure

## Open questions

None.
```

From C#:

```csharp
var report = Trysac.PrdAcceptanceCriteriaVerifiable.PrdAnalyzer.Lint("- The system must be fast.");
```

Rules SK065-R01 to R07 are described in [docs/rules.md](docs/rules.md); flags in [docs/usage.md](docs/usage.md). They are lexicon heuristics: a clean report is not a proof.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | No findings |
| 1 | Findings reported |
| 2 | Usage error (bad command, flag, unreadable or empty file) |

## License

MIT.
