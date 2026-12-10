using Orion.ContextSets;
using Orion.Options;

namespace TideNotes.Server.Agent;

public class DefaultAgentContext(UniversalModelContextSetOptions opts, IServiceProvider serviceProvider) : UniversalModelContextSet(opts, serviceProvider)
{
    public UserCapability User => Capability<UserCapability>();
}