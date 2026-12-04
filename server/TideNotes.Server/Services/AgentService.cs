using TideNotes.Server.Agent;

public interface IAgentService
{
    public Task<string> GetGenericUserNotesRequest(string ownerId, string message, CancellationToken ct);
}

/// <summary>Runs the notes agent for one user turn. The agent is built per call, bound to <c>ownerId</c>.</summary>
public sealed class AgentService(IAgentFactory agentFactory, ILogger<AgentService> logger) : IAgentService
{
    public async Task<string> GetGenericUserNotesRequest(string ownerId, string message, CancellationToken ct)
    {
        if(message.Length > 2048) return "Message length too long. Shorten it please.";

        var agent = agentFactory.CreateAgent(ownerId);

        var response = await agent.RunAsync(message, cancellationToken: ct);

        if (string.IsNullOrWhiteSpace(response.Text))
        {
            logger.LogWarning("Agent returned no text, finish reason {Reason}", response.FinishReason);
            return "Agent returned no text, finish reason {Reason}";
        }

        return response.Text;
    }
}
