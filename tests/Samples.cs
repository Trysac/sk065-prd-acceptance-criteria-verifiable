namespace Trysac.PrdAcceptanceCriteriaVerifiable.Tests;

/// <summary>Inert sample documents for the tests (data only, never executed).</summary>
internal static class Samples
{
    public const string VaguePositive = "- The system must be fast.\n";
    public const string VagueNegative = "- The system must respond in under 200 ms.\n";
    public const string ActorPositive = "- Must export reports.\n";
    public const string ActorNegative = "- The user must export reports.\n";
    public const string ContradictionPositive = "- The user must log in.\n- The user must not log in.\n";
    public const string ContradictionNegative = "- The user must log in.\n- The user must log out.\n";
    public const string ClearPrd = "# Login\n\n- The user must be able to log in with an email and a password.\n- The system must display an error message when the password is wrong.\n";
    public const string CleanStories = "## Story S1: Login\n### Scenario: Valid login\n- Given a registered user\n- When the user submits valid credentials\n- Then the user sees the dashboard\n### Scenario: Wrong password\n- Given a registered user\n- When the user submits a wrong password\n- Then an error message is displayed\n";
    public const string NoOutcome = "## Story S1: Login\n### Scenario: Valid login\n- Given a registered user\n- When the user submits valid credentials\n- Then it works\n### Scenario: Wrong password\n- Given a registered user\n- When the user submits a wrong password\n- Then an error message is displayed\n";
    public const string NoError = "## Story S1: Login\n### Scenario: Valid login\n- Given a registered user\n- When the user submits valid credentials\n- Then the user sees the dashboard\n";
    public const string TwoActions = "## Story S1: Login\n### Scenario: Valid login\n- Given a registered user\n- When the user enters a password\n- And the user clicks submit\n- Then the user sees the dashboard\n### Scenario: Wrong password\n- Given a registered user\n- When the user submits a wrong password\n- Then an error message is displayed\n";
    public const string NoCriteria = "## Story S1: Login\n";
}
