using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tide.Asgard.AspNetCore.Authentication.TokenExchange;
using TideNotes.Server.Notes;

namespace TideNotes.Server.Agent;

public sealed record AgentRequest(string Message);

[Authorize]
[ApiController]
[Route("api/agent")]
public sealed class AgentController(IAgentService agent) : ControllerBase
{
    /// <summary>One chat turn. The agent may search, read or create notes on the caller's behalf.</summary>
    [HttpPost]
    [RequireExchangeApproval(ApprovalRequirement.TideEnabled)]
    [RequireNotesPolicy]
    public async Task<IActionResult> Ask(AgentRequest request, CancellationToken ct)
    {
        var reply = await agent.GetGenericUserNotesRequest(User.OwnerId(), request.Message, ct);
        return Ok(new { reply });
    }
}
