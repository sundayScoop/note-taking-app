using Easy.Agent.Attributes;
using Easy.Agent.ContextSets;
using Easy.Agent.Options;
using TideNotes.Server.Agent.CapabilityStore;

namespace TideNotes.Server.Agent;

[Allows(NotesCapabilitiesStore.NotesCapabilities.ReadNotesSingleUser)]
public class UserCapability : ModelCapabilitySubSet
{
   // private readonly string _prompt;
    public UserCapability(UniversalModelContextSet parent) : base(parent)
    {
        // get _prompt from IConfiguration later

    }

    public override string BasePrompt => "You are the assistant inside a private notes app.";

    [Uses(NotesCapabilitiesStore.NotesCapabilities.ReadNotesSingleUser)]
    [Goal("Manage and help analyse the user's notes as per their query with the tools provided. You can see only this user's notes.")] // how to enforce you can only read X user notes??????
    public Task<string> AnswerUserQuery(string userQuery) => Execute<string>([userQuery]);
}