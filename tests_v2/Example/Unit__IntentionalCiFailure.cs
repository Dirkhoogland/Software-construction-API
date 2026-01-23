using System;
using Xunit;

namespace Example;

public sealed class Unit__IntentionalCiFailure
{
    [Fact]
    public void Intentional_failure_on_GitHub_Actions_only()
    {
        var runningOnGitHubActions = string.Equals(
            Environment.GetEnvironmentVariable("GITHUB_ACTIONS"),
            "true",
            StringComparison.OrdinalIgnoreCase);

        if (!runningOnGitHubActions)
        {
            return;
        }

        Assert.True(false, "Intentional CI failure: verify GitHub Actions test summary table renders failed tests.");
    }
}
