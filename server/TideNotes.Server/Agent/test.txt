using System.ComponentModel;
using Easy.Agent.Attributes;
using Easy.Agent.ContextSets;
using Easy.Agent.Options;
using Microsoft.Agents.AI;
using static DatabaseCapabilitiesStore;

public class Qwen4Context(UniversalModelContextSetOptions opts, IServiceProvider services, ClockProvider clock) : UniversalModelContextSet(opts, services)
{
    public UserCapability User => Capability<UserCapability>();
    public AdminCapability Admin => Capability<AdminCapability>();
    protected override IEnumerable<AIContextProvider> ContextProviders => [clock]; // from DI: a capability set takes the ones it wants with AcceptContext<T>()
}


[Allows(DatabaseCapabilities.ReadOnlyNotesAccess)]
public class UserCapability: ModelCapabilitySubSet
{
    public UserCapability(UniversalModelContextSet parent) : base(parent)
    {
        ContextProviders = [AcceptContext<ClockProvider>()]; // gets clock provider from UniversalContextSet
    }
    public override string BasePrompt => throw new NotImplementedException();

    [Uses(DatabaseCapabilities.ReadOnlyNotesAccess)]
    [Goal("Manage and help analyse the user's notes as per their query with the tools provided. You can see only this user's notes.")] // how to enforce you can only read X user notes??????
    public Task<string> AnswerUserQuery(string userQuery) => Execute<string>([userQuery]);
}


[Allows(DatabaseCapabilities.ReadOnlyUserDbAccess, DatabaseCapabilities.WriteToUserDbAccess)]
public class AdminCapability : ModelCapabilitySubSet
{
    public AdminCapability(UniversalModelContextSet parent) : base(parent)
    {
        ContextProviders = [AcceptContext<ClockProvider>()];
    }

    private const string _prompt = "You perform actions on behalf of a notes app admin, responsible for managing users and settings on the app.";
    public override string BasePrompt { get => _prompt; }

    [Uses(DatabaseCapabilities.ReadOnlyUserDbAccess)]
    [Goal("Diagnose the user's error given the user's error description and this admin hint.")]
    public Task<DiagnosisResonse> DiagnoseUserError(string userErrorDescription, string adminErrorHint) => Execute<DiagnosisResonse>([userErrorDescription, adminErrorHint]);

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

public sealed class DatabaseCapabilitiesStore(IServiceProvider serviceProvider, HttpContextAccessor httpContext)
{

    [CapabilityList<DatabaseCapabilitiesStore>]
    public enum DatabaseCapabilities
    {
        ReadOnlyUserDbAccess,
        WriteToUserDbAccess,
        ReadOnlyNotesAccess
    }

    [Capability(DatabaseCapabilities.ReadOnlyUserDbAccess)]
    [Description("Gets a user's account details by user id.")]
    public Task<string?> GetUser()
    {
        var userid = serviceProvider.GetRequiredService<HttpContextAccessor>().HttpContext?.User?.Identity?.Name;
        // get user details from db give the userid
        throw new NotFiniteNumberException();
    }

    [Capability(DatabaseCapabilities.ReadOnlyUserDbAccess)]
    [Description("Finds users whose name or email contains the search text.")]
    public Task<IReadOnlyList<UserRecord>> FindUsers(string search) => users.SearchAsync(search);


    [Capability(DatabaseCapabilities.WriteToUserDbAccess)]
    [Description("Update a user.")]
    public Task<IReadOnlyList<UserRecord>> UpdateUser(string search) => users.SearchAsync(search);
}