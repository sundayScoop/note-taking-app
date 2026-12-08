using System.Globalization;
using Microsoft.Agents.AI;

public sealed class ClockProvider : AIContextProvider
{
    protected override ValueTask<AIContext> ProvideAIContextAsync(InvokingContext context, CancellationToken cancellationToken = default)
    {

        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        string today = now.ToString("dddd, d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture);
        return ValueTask.FromResult(new AIContext { Instructions = $"Right now it's {today} UTC." });
    }
}