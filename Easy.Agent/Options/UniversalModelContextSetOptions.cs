using Microsoft.Extensions.AI;

namespace Easy.Agent.Options;

/// <summary>
/// Options for every context set. Stores need no registration here: a capability's store is named by
/// [CapabilityList&lt;TStore&gt;] on its enum.
/// </summary>
public class UniversalModelContextSetOptions
{
    public required IChatClient ChatInterface {get;set;}
}
