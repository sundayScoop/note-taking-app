using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace TideNotes.Server.Notes;

/// <summary>
/// For actions that lock or unlock notes. Until the notes policy is live in TideCloak (it may be awaiting admin
/// approval), answers 202 with the reason instead of running the action. Runs after [RequireExchangeApproval],
/// which is an authorization filter, so the caller's delegated token is available to add the policy.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireNotesPolicyAttribute() : TypeFilterAttribute(typeof(Filter))
{
    private sealed class Filter(TideNoteCrypto crypto) : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (await crypto.EnsurePolicyAsync() is { } pending)
            {
                context.Result = new AcceptedResult(location: (string?)null, value: new { message = pending });
                return;
            }

            await next();
        }
    }
}
