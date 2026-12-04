using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace TideNotes.Server.Agent;

public interface IAgentFactory
{
    AIAgent CreateAgent(string ownerId);
}

/// <summary>
/// Builds the notes agent on the shared chat client. The tools are bound to <c>ownerId</c>, which the caller takes
/// from the verified token, never from the model, so the agent can reach only that user's notes.
/// Scoped, because <see cref="NoteTools"/> uses the current request's Tide context.
/// </summary>
public sealed class AgentFactory(IChatClient chatClient, NoteTools tools, AgentPrompt prompt) : IAgentFactory
{
    public AIAgent CreateAgent(string ownerId) => new ChatClientAgent(
        chatClient,
        instructions: prompt.Base,
        name: "notes-agent",
        tools: tools.For(ownerId));
}
