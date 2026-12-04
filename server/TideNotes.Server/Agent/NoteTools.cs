using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.AI;
using TideNotes.Server.Notes;

namespace TideNotes.Server.Agent;

/// <summary>
/// The agent's tools. They are built per request, bound to the signed-in owner. The owner id is passed in by the
/// server and is never read from the model's output, so the model cannot reach another user's notes.
/// There is deliberately no delete or export tool: the agent can read and add, not destroy.
/// </summary>
public sealed class NoteTools(NoteService notes)
{
    public IList<AITool> For(string ownerId) =>
    [
        AIFunctionFactory.Create(
            async () =>
            {
                var all = await notes.ListAsync(ownerId);
                return JsonSerializer.Serialize(all
                    .OrderByDescending(n => n.UpdatedAt)
                    .Select(n => new { n.Id, n.Title, n.CreatedAt, n.UpdatedAt }));
            },
            "list_notes",
            $"List the headers of the user's notes as JSON with id, title, creation and update times, without bodies. Returns at most {NoteService.MaxListSize} notes."),

        AIFunctionFactory.Create(
            async ([Description("Text to look for")] string query) =>
            {
                var hits = await notes.SearchAsync(ownerId, query);
                return hits.Count == 0 ? "[]" : JsonSerializer.Serialize(hits);
            },
            "search_notes",
            "Search the user's notes by text in the title or body. Returns up to 10 matches as JSON with id, title and body."),

        AIFunctionFactory.Create(
            async ([Description("Note id")] string id) =>
            {
                var note = await notes.GetAsync(ownerId, id);
                return note is null ? "ERROR: No note with that id." : JsonSerializer.Serialize(note);
            },
            "read_note",
            "Read one of the user's notes by id. Use an id returned by list_notes or search_notes."),

        AIFunctionFactory.Create(
            async (string title, string body) => JsonSerializer.Serialize(await notes.CreateAsync(ownerId, title, body)),
            "create_note",
            "Create a new note for the user. Use only when the user asks to save or write a note."),
    ];
}
