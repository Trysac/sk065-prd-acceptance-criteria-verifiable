---
name: prd-acceptance-criteria-verifiable
description: "Convert a PRD into user stories with Given/When/Then acceptance criteria, flagging vague terms and untestable requirements. Each criterion is checked for an observable outcome. File-only. Use when turning a PRD into user stories or checking that requirements are testable."
metadata:
  version: "1.0.0"
---

# PRD to verifiable acceptance criteria (lite)

## When to use

- Turning a PRD (`prd.md`, `requirements.md`) into user stories.
- Writing acceptance criteria or checking that requirements are testable.
- Looking for ambiguity in a specification.

## When NOT to use

- Writing the automated tests for the criteria: use go-test-craft or the test framework of your stack.
- Reviewing technical design: use design-doc-rfc-review.
- Prioritizing features or estimating effort: the skill makes requirements testable; it does not rank them.
- Accessibility acceptance criteria in depth: use eaa-wcag-conformance-report.
- Analytics events for a feature: use analytics-tracking-plan.

## Agent flow

1. Read the PRD and its context.
2. Run `sh scripts/vague.sh prd.md` to list vague terms without a figure.
3. Ask the user for a measurable figure for every vague term; never invent one.
4. Write each story with `references/template.md`: precondition (Given), one action (When), observable result (Then).
5. Review each criterion with `references/checklist.md`.
6. Add an error scenario per story.
7. Deliver the stories in Markdown and a list of open questions for everything the PRD does not define.

## Scripts

`scripts/vague.sh <file>` prints `file:line: SK065-R01 message` for each line with a vague term and no digit. Exit 0 no findings, 1 findings, 2 usage error. It needs only grep and awk and works without building the CLI. Defensive use on your own documents only.
