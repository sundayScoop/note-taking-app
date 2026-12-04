using Microsoft.Agents.AI;

public interface IAgentService
{
    public Task<string> GetGenericUserNotesRequest(string message, CancellationToken ct);
}

public sealed class AgentService(AIAgent agent, ILogger<AgentService> logger) : IAgentService
{
    public async Task<string> GetGenericUserNotesRequest(string message, CancellationToken ct)
    {
        if(message.Length > 2048) return "Message length too long. Shorten it please.";
        
        var response = await agent.RunAsync(message, cancellationToken: ct);
    
        if (string.IsNullOrWhiteSpace(response.Text))
        {
            logger.LogWarning("Agent returned no text, finish reason {Reason}", response.FinishReason);
            return "Agent returned no text, finish reason {Reason}";
        }

        return response.Text;
    }
}