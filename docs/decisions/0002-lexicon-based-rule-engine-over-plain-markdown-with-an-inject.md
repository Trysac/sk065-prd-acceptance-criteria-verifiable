# Lexicon-based rule engine over plain Markdown with an injectable CLI

Status: accepted (generated, pending human review)

## Context

The factory must ship a deterministic, file-only tool that checks PRDs and stories for testability without network access, an LLM or environment reads. The project files cannot be changed, so the library has no executable entry point, and the vague-term list cannot live in an extra data folder.

## Decision

Implement the SK065 rules as pure functions over lines of Markdown, using fixed word lists (modal verbs, actors, vague terms, observable and error words) embedded in the analyzer. Expose them as PrdAnalyzer (Lint, Stories, Check), render with a hand-written deterministic JSON and Markdown writer, and provide a CLI as Cli.Run with an injected file reader, so end-to-end tests need no files, no real I/O and no environment. All failures use PrdacException with a stable code; input is capped at 1,048,576 characters.

## Consequences

Output is byte-identical across runs and needs no dependencies. The rules are heuristics: the word lists miss unusual vocabulary and can flag fine text, which the docs state. The generated criteria are drafts, and everything undefined becomes an open question. A host project must supply the main method that calls Cli.Run to get a prdac executable.
