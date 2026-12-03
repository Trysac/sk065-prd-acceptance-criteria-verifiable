# Given/When/Then template

```
## Story S1: <short goal>
As a <actor>, I want <goal>.

### Scenario: <happy path>
- Given <precondition>
- When <one action>
- Then <observable result>

### Scenario: <error case>
- Given <precondition>
- When <invalid or failing action>
- Then <visible error or rejection>
```

Unknown parts go to a list of open questions, never into the criteria.
