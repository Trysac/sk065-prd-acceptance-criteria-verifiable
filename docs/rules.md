# Rules

All rules are lexicon heuristics over plain Markdown; they can miss problems and can flag fine text.

## SK065-R01

What: a vague term (fast, easy, intuitive, simple, robust, rápido, fácil, intuitivo and similar) in a requirement without any digit.
Why: nobody can write a test for it.
Fix: state a figure, for example `respond in under 200 ms`.
Caveat: any digit on the line silences the rule, and the lexicon is fixed.

## SK065-R02

What: a requirement whose subject before the modal verb names no known actor (user, admin, system, usuario, sistema and similar, or `as a X`).
Why: an unowned requirement cannot be verified from anyone's point of view.
Fix: name the actor.
Caveat: actors outside the list are reported.

## SK065-R03

What: a criterion with no Then step, or whose Then steps show nothing observable (no display, return, message, saved state or figure).
Why: a criterion without an observable outcome cannot become a test.
Fix: write what the actor sees or what the system returns.
Caveat: the observable verb list is fixed.

## SK065-R04

What: a story with criteria but none that covers an error, invalid input, rejection or timeout.
Why: unhappy paths cause most rework.
Fix: add a scenario such as `Wrong password`.
Caveat: detected by error words in the criteria.

## SK065-R05

What: a criterion with several actions: more than one When or And step in the action phase, or `and then` inside a When.
Why: two actions make a failing test ambiguous.
Fix: split it into two scenarios.
Caveat: `and` inside one step is not flagged.

## SK065-R06

What: two requirements with the same actor and text where one is negated (`must` against `must not`, `debe` against `no debe`).
Why: they cannot both hold.
Fix: decide with the product owner and remove one.
Caveat: only exact wording matches are found.

## SK065-R07

What: a story heading with no scenario or Given/When/Then step under it.
Why: a story without criteria has no definition of done.
Fix: add at least one scenario.
Caveat: steps without a Scenario line create an implicit scenario.
