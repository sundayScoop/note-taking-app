using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tide.Asgard.AspNetCore.Authentication.TokenExchange;
using TideNotes.Server.Notes;

namespace TideNotes.Server.Agent;

public sealed record AgentRequest(string Message);

[Authorize]
[ApiController]
[Route("user/agent")]
public sealed class AgentController(Qwen4Context qwen4Context) : ControllerBase
{
    [HttpPost]
    [RequireExchangeApproval(ApprovalRequirement.TideEnabled)]
    [RequireNotesPolicy]
    public async Task<IActionResult> Ask(AgentRequest request)
    {
        var reply = await qwen4Context.User.AnswerUserQuery(request.Message);
        return Ok(new { reply });
    }
}
