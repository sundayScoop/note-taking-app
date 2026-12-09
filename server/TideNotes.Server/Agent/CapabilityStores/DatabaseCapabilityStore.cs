using System.ComponentModel;
using Easy.Agent.Attributes;
using TideNotes.Server.Notes;

namespace TideNotes.Server.Agent.CapabilityStore;

public sealed class NotesCapabilitiesStore(NotesService notesService, IHttpContextAccessor httpContextAccessor)
{
    [CapabilityList<NotesCapabilitiesStore>]
    public enum NotesCapabilities
    {
        ReadNotesSingleUser,
        WriteNoteToSingleUser,
        DeleteNoteSingleUser
    }

    [Capability(NotesCapabilities.ReadNotesSingleUser)]
    [Description("Lists the current user's notes")]
    public async Task<List<NoteDto>> ListUserNotes()
    {
        var owner = httpContextAccessor.HttpContext?.User?.OwnerId() ?? throw new Exception("Could not find a user in http session");

        return await notesService.ListAsync(owner);
    }
}