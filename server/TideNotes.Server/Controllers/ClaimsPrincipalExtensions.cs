using System.Security.Claims;

namespace TideNotes.Server;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// The signed-in user's id from the verified token. Falls back to NameIdentifier because the JWT handler can
    /// rename "sub" to it when it maps inbound claims.
    /// </summary>
    public static string OwnerId(this ClaimsPrincipal user) =>
        user.FindFirst("sub")?.Value
        ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? throw new UnauthorizedAccessException("Token has no sub claim.");
}
