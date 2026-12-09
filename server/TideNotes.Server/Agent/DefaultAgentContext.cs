using Easy.Agent.ContextSets;
using Easy.Agent.Options;

namespace TideNotes.Server.Agent;

public class DefaultAgentContext(UniversalModelContextSetOptions opts, IServiceProvider serviceProvider) : UniversalModelContextSet(opts, serviceProvider)
{
    public UserCapability User => Capability<UserCapability>();
}