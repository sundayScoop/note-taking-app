using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TideNotes.Server.Notes;

public sealed record NoteInput(string Title, string Body);

/// <summary>
/// REST API for the signed-in user's notes. Tide encryption is off for now, so no action needs a delegated
/// token or the notes policy.
/// </summary>
[Authorize]
[ApiController]
[Route("api/notes")]
public sealed class NotesController(NotesService notes) : ControllerBase
{
    private string OwnerId => User.OwnerId();

    [HttpGet]
    public async Task<IActionResult> List()
    {
        return Ok(await notes.ListAsync(OwnerId));
    }

    [HttpPost]
    public async Task<IActionResult> Create(NoteInput input)
    {
        try { return Ok(await notes.CreateAsync(OwnerId, input.Title, input.Body)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, NoteInput input)
    {
        try
        {
            var updated = await notes.UpdateAsync(OwnerId, id, input.Title, input.Body);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        return await notes.DeleteAsync(OwnerId, id) ? NoContent() : NotFound();
    }
}
