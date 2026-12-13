namespace Calculations.Api.Common;

/// <summary>
/// Who acts - goes to calculated_by / closed_by / recorded_by / acted_by. No sign-in yet, so a fixed login,
/// the same as the Quarkus backend ("app"); with OIDC/JWT read it from the token.
/// </summary>
public sealed class CurrentPerson
{
    public string Login => "app";
}

/// <summary>datetime2(0) columns hold UTC to the second.</summary>
public static class UtcClock
{
    extension(TimeProvider clock)
    {
        public DateTime UtcNowToSecond()
        {
            var now = clock.GetUtcNow().UtcDateTime;
            return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
        }
    }
}
