using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Easy.Agent.Options;

namespace Easy.Agent.ContextSets;

public abstract class UniversalModelContextSet
{
    protected internal IChatClient ChatInterface {get;}
    /// <summary>
    /// Context providers this context, which DI creates, passes on to its capability sets. A set takes the ones it
    /// wants with <see cref="ModelCapabilitySubSet.AcceptContext{T}"/>. None run unless a set takes them.
    /// </summary>
    protected virtual IEnumerable<AIContextProvider> ContextProviders => [];
    internal IServiceProvider ServiceProvider {get;}

    /// <summary>
    /// <see cref="ContextProviders"/>, read once, so every set that accepts a provider gets the same instance for the
    /// life of this context, even when the override creates new providers on every read.
    /// </summary>
    internal IReadOnlyList<AIContextProvider> OfferedProviders => offeredProviders.Value;
    private readonly Lazy<IReadOnlyList<AIContextProvider>> offeredProviders;

    protected UniversalModelContextSet(UniversalModelContextSetOptions options, IServiceProvider serviceProvider)
    {
        ChatInterface = options.ChatInterface;
        ServiceProvider = serviceProvider;
        offeredProviders = new(() => [.. ContextProviders]);
    }
    private readonly ConcurrentDictionary<Type, ModelCapabilitySubSet> capabilitySets = new();

    /// <summary>
    /// Returns this context's instance of <typeparamref name="T"/>, creating it on first use.
    /// Use from a getter-only property, e.g. <c>public UserCapability User => Capability&lt;UserCapability&gt;();</c>
    /// </summary>
    /// <remarks>An exception from the set's constructor reaches the caller as is, not wrapped in a TargetInvocationException.</remarks>
    protected T Capability<T>() where T : ModelCapabilitySubSet =>
        (T)capabilitySets.GetOrAdd(typeof(T), t => (ModelCapabilitySubSet)Activator.CreateInstance(
            t, BindingFlags.Instance | BindingFlags.Public | BindingFlags.DoNotWrapExceptions, binder: null, args: [this], culture: null)!);
}