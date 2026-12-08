using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Agents.AI;
using TideNotes.Server.Agent.Actions;

public abstract class ModelCapabilitySet(UniversalModelContextSet parent)
{
    public abstract string BasePrompt { get; }
    public required IList<AIContextProvider> Provider {get; set;} 
    public required ActionRunner Runner { get; init; }
    public abstract IReadOnlyList<Enum> AvailableCapabilities {get;}
    protected UniversalModelContextSet Parent {get;} = parent;



    /// <summary>
    /// Runs the calling action, described by its attributes. Pass its inputs in parameter order.
    /// </summary>
    protected Task<T> Execute<T>(object?[] args, CancellationToken cancellationToken = default, [CallerMemberName] string action = "")
    {
        var httpContext = Parent.ServiceProvider.GetRequiredService<IHttpContextAccessor>();


        return Runner.ExecuteAsync<T>(this, ActionDescriptor.From(GetType().GetMethod(action, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!), args, cancellationToken);
    }    
}