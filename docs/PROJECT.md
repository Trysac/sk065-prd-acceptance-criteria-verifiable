# Project record

## Objective

Convert a PRD into user stories with Given/When/Then acceptance criteria, flagging vague terms and untestable requirements. Each criterion is checked for an observable outcome. File-only

## Scope

- In scope: the public API documented in [README.md](../README.md), documented and tested.
- Out of scope: anything that needs dependencies or I/O without an accepted ADR.

## Timeline

| Date | Event |
|---|---|
| 2026 | Repository created from the factory utility template. |

## Effort metrics

Measured values only; a value that has not been measured stays "pending measurement".

| Metric | Value |
|---|---|
| Tokens (input / output) | 2149404 / 140481 |
| Hours (human) | pending measurement |
| Cost (USD) | 1.6458 |

## Factory run sk065 (measured from API usage)

| Date (UTC) | Phase | Model | Batch | Input | Output | Cache write | Cache read | Cost (USD) |
|---|---|---|---|---|---|---|---|---|
| 2026-12-03 | generation | claude-sonnet-5-5 | yes | 4867 | 82164 | 6009 | 0 | 0.4277 |
| 2026-12-03 | fix-1 | claude-sonnet-5-5 | no | 12 | 1036 | 10128 | 106802 | 0.0830 |
| 2026-12-03 | fix-2 | claude-sonnet-5-5 | no | 28 | 4712 | 24978 | 334513 | 0.2095 |
| 2026-12-03 | audit | claude-sonnet-5-5 | no | 16 | 5605 | 43001 | 172702 | 0.1809 |
| 2026-12-03 | fix-3 | claude-sonnet-5-5 | no | 48 | 38064 | 82643 | 1493028 | 0.7366 |
| 2026-12-03 | docs | claude-haiku-5-5 | no | 37388 | 8900 | 0 | 0 | 0.0082 |

Total: $1.6458. Prices: Anthropic list prices. Providers serve the current version of each model id, so the date tells which version answered; versions, launch stages and price sources per line are in the factory's model register (docs/MODELS.md).
