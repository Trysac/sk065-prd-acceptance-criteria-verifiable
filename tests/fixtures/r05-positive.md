## Story S1: Login
### Scenario: Valid login
- Given a registered user
- When the user clicks Save and submits the form
- Then the user sees the dashboard
### Scenario: Wrong password
- Given a registered user
- When the user submits a wrong password
- Then an error message is displayed
