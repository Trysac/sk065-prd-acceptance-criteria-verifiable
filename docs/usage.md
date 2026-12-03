# Usage

The command line is `Trysac.PrdAcceptanceCriteriaVerifiable.Cli.Run(args, stdout, stderr)`; hosts call it with the arguments after the program name `prdac`.

## Commands

| Command | What it does |
|---|---|
| `prdac lint <prd.md>` | Reports SK065-R01, R02 and R06 on a PRD. |
| `prdac stories <prd.md>` | Drafts one story and one Given/When/Then criterion per requirement, plus the lint findings and `open_questions` for anything the PRD does not define. |
| `prdac check <stories.md>` | Reports SK065-R03, R04, R05 and R07 on a stories document. |
| `prdac rules` | Lists the rules. |

## Flags

`--format json|md` (also `--format=json`), default `md`.

## Input conventions

- A requirement is a list item or line holding a modal verb (must, shall, should, will, debe, deben, deberá, deberán, puede, pueden). Headings, quotes, tables and fenced code are skipped.
- A stories document uses `## Story S1: title` headings, `### Scenario: name` lines and `Given`, `When`, `Then`, `And`, `But` steps. The Markdown of `stories` has this layout.
- Limit: 1,048,576 characters per input; larger input is a usage error.

## JSON output

Keys `stories`, `criteria`, `findings`, `open_questions`. Findings are sorted by line then rule id; the output is byte-identical across runs.

## Exit codes

`0` no findings, `1` findings, `2` usage error.
