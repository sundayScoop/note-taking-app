using System.ComponentModel;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI.Chat;
using TideNotes.Server.Agent.Actions;

public class Qwen4Context(UniversalModelContextSetOptions opts, IServiceProvider services) : UniversalModelContextSet(opts, services)
{
    public UserCapability User => Capability<UserCapability>();
    public AdminCapability Admin => Capability<AdminCapability>();
}


public class UserCapability(UniversalModelContextSet parent) : ModelCapabilitySet(parent)
{
    public override string BasePrompt => throw new NotImplementedException();

    public override IReadOnlyList<Enum> AvailableCapabilities => [
        DatabaseCapabilities.ReadOnlyNotesAccess
    ];

    [Uses(DatabaseCapabilities.ReadOnlyNotesAccess)]
    [Goal("Manage and help analyse the user's notes as per their query with the tools provided. You can see only this user's notes.")] // how to enforce you can only read X user notes??????
    public Task<string> AnswerUserQuery([Untrusted] string userQuery) => Execute<string>([userQuery]);
}


public class AdminCapability(UniversalModelContextSet parent) : ModelCapabilitySet(parent)
{
    private const string _prompt = "You perform actions on behalf of a notes app admin, responsible for managing users and settings on the app.";
    public override string BasePrompt { get => _prompt; }

    public override IReadOnlyList<Enum> AvailableCapabilities => [
        DatabaseCapabilities.ReadOnlyUserDbAccess,
        DatabaseCapabilities.WriteToUserDbAccess
    ];

    [Uses(DatabaseCapabilities.ReadOnlyUserDbAccess)]
    [Goal("Diagnose the user's error given the user's error description and this admin hint.")]
    public Task<DiagnosisResonse> DiagnoseUserError([Untrusted] string userErrorDescription, string adminErrorHint) => Execute<DiagnosisResonse>([userErrorDescription, adminErrorHint]);

    public class DiagnosisResonse
    {
        public bool IsUserError;
        public bool IsSystemError;
        public string? ResponseText;
    }
}

public class LogginCapabilities
{
    
}

[CapacityStore]
public sealed class DatabaseCapabilitiesStore(IServiceProvider serviceProvider)
{
    [Capability(DatabaseCapabilities.ReadOnlyUserDbAccess)]
    [Description("Gets a user's account details by user id.")]
    public Task<UserRecord?> GetUser()
    {
        var userid = serviceProvider.GetRequiredService<HttpContextAccessor>().HttpContext?.User?.Identity?.Name;
        // get user details from db give the userid

    }

    [Capability(DatabaseCapabilities.ReadOnlyUserDbAccess)]
    [Description("Finds users whose name or email contains the search text.")]
    public Task<IReadOnlyList<UserRecord>> FindUsers(string search) => users.SearchAsync(search);
}

public enum DatabaseCapabilities
{
    ReadOnlyUserDbAccess,
    WriteToUserDbAccess,
    ReadOnlyNotesAccess
}

// get Qwen4Context on instanciation to add the tools to user + admin capabilty classes



public class A
{
    public A()
    {
        IChatClient chatClient = new ChatClient("", "").AsIChatClient();
        
        var qwen4Context = new Qwen4Context(new UniversalModelContextSetOptions
        {
            ChatInterface = chatClient,      // connecting to llm
            BaseContextProviders = () => [] // logging, max tokens etc
        });
        

        qwen4Context.Admin.DiagnoseUserError()
    }
}