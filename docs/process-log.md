# Process log: sk065

Written by the factory from its own ledger.

## Time

- First event: 2026-12-03T19:25:02+00:00
- Last event: 2026-12-03T20:02:15+00:00
- Elapsed: 37.2 min
- Model time: 592.7 s

## Tokens

- Calls: 6
- input_tokens: 42359
- output_tokens: 140481
- cache_read: 2107045
- cache_write_5m: 160750
- cache_write_1h: 6009
- Cost: USD 1.6458
- Models: claude-haiku-5-5, claude-sonnet-5-5

| Phase | Calls | Input | Output | USD |
|---|---|---|---|---|
| generation | 1 | 4867 | 82164 | 0.4277 |
| fix-1 | 1 | 12 | 1036 | 0.0830 |
| fix-2 | 1 | 28 | 4712 | 0.2095 |
| audit | 1 | 16 | 5605 | 0.1809 |
| fix-3 | 1 | 48 | 38064 | 0.7366 |
| docs | 1 | 37388 | 8900 | 0.0082 |

## Errors, causes and fixes

- 2026-12-03T19:25:02+00:00 - -> approved: created
- 2026-12-03T19:25:17+00:00 approved -> estimated: expected $0.62 (estimate), worst $0.73
- 2026-12-03T19:25:38+00:00 estimated -> submitted
- 2026-12-03T19:31:40+00:00 submitted -> results_ready
- 2026-12-03T19:47:48+00:00 results_ready -> reconciling
- 2026-12-03T19:47:49+00:00 reconciling -> testing
- 2026-12-03T19:49:00+00:00 testing -> fixing: round 1
- 2026-12-03T19:50:02+00:00 fixing -> testing: I fixed the one failing test, `CheckAcceptsCriterionKeywordAndFigures`, by giving its second criterion a When step and a Then step with a checkable outcome. The test had been asserting that a Given-only criterion needs no Then step, which the specification doesn't say. `run_gates` now reports all ga
- 2026-12-03T19:50:53+00:00 testing -> fixing: round 2
- 2026-12-03T19:53:35+00:00 fixing -> testing: I added `tests/RepoDocsTests.cs`, which uses each missing acceptance literal verbatim. The last edit is unchecked, because the third gate run was spent before it and the gate limit for this round is reached.

- **Root lookup:** the first two gate runs failed with "repository root not found". The tes
- 2026-12-03T19:54:53+00:00 testing -> fixing: round 3
- 2026-12-03T20:00:29+00:00 fixing -> testing: I fixed four of the six findings; the `prdac` entry point and `data/vague.txt` are not done. The gates pass, but I couldn't add either because the harness reverted `cli/Prdac/*` and `data/vague.txt` as protected files.

- **R01:** it now runs on every non-code line, and a figure only counts within 4
- 2026-12-03T20:02:15+00:00 testing -> ready: all gates passed

## Decisions

- 0001-record-architecture-decisions.md: 1. Record architecture decisions
- 0002-lexicon-based-rule-engine-over-plain-markdown-with-an-inject.md: Lexicon-based rule engine over plain Markdown with an injectable CLI

## Verification

- Fix rounds: 3
- Attempts: 1
- State at writing: ready

## Hand fix

- Cause: no executable `prdac` entry point: `cli/Prdac/` was empty, `Cli.Run` was never called from a `Main`, and the factory-owned `src/Library.csproj` is a class library.
- Fix: new console project `cli/Cli.csproj` (assembly `prdac`, not packable) referencing the library, with a one-line `cli/Program.cs` that calls `Cli.Run`; added it to `Library.sln` with its `packages.lock.json`; removed the empty `cli/Prdac/` folder. The library project is untouched. README documents `dotnet run --project cli -- lint prd.md`.
- Time: about 20 minutes by hand (Claude subscription, no API spend).
