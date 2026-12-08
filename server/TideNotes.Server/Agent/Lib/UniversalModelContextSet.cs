using System.Collections.Concurrent;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

public abstract class UniversalModelContextSet
{
    protected IChatClient ChatInterface {get;}
    protected IList<AIContextProvider> ContextProviders {get;}
    internal IServiceProvider ServiceProvider {get;}
    protected UniversalModelContextSet(UniversalModelContextSetOptions options, IServiceProvider serviceProvider)
    {
        ChatInterface = options.ChatInterface;
        ContextProviders = options.BaseContextProviders();
        ServiceProvider = serviceProvider;
    }
    private readonly ConcurrentDictionary<Type, ModelCapabilitySet> capabilitySets = new();

    /// <summary>
    /// Returns this context's instance of <typeparamref name="T"/>, creating it on first use.
    /// Use from a getter-only property, e.g. <c>public UserCapability User => Capability&lt;UserCapability&gt;();</c>
    /// </summary>
    protected T Capability<T>() where T : ModelCapabilitySet =>
        (T)capabilitySets.GetOrAdd(typeof(T), t => (ModelCapabilitySet)Activator.CreateInstance(t, this)!);
}

public class UniversalModelContextSetOptions
{
    public required IChatClient ChatInterface {get;set;}
    public Func<IList<AIContextProvider>> BaseContextProviders {get;set;} = () => [];
}

public class CapabilitySet<T>(UniversalModelContextSet context) where T : ModelCapabilitySet
{
    // The constructor must stay public: UniversalModelContextSet creates sets with Activator.CreateInstance(setType, this).
    internal UniversalModelContextSet Context { get; } = context;
}