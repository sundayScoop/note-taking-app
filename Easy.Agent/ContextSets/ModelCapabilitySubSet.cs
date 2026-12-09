using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Easy.Agent.Attributes;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Easy.Agent.ContextSets;

public abstract class ModelCapabilitySubSet(UniversalModelContextSet parent)
{
    public abstract string BasePrompt { get; }
    protected UniversalModelContextSet Parent {get;} = parent;

    /// <summary>
    /// Context providers for this set's goals, set in the constructor. May include the context set's, via
    /// <see cref="AcceptContext{T}"/>. No two of the same type.
    /// </summary>
    protected IReadOnlyList<AIContextProvider> ContextProviders
    {
        get;
        init
        {
            EnsureUniqueProviderTypes(value, GetType());
            field = value;
        }
    } = [];

    /// <summary>The context set's <typeparamref name="T"/>. Throws if it has none, or more than one.</summary>
    protected T AcceptContext<T>() where T : AIContextProvider
    {
        var matches = Parent.OfferedProviders.OfType<T>().ToList();
        return matches.Count switch
        {
            1 => matches[0],
            0 => throw new InvalidOperationException(
                $"{GetType().Name} uses {typeof(T).Name}, which {Parent.GetType().Name} does not provide."),
            _ => throw new InvalidOperationException(
                $"{Parent.GetType().Name} provides more than one {typeof(T).Name}, so {GetType().Name} cannot pick one by type."),
        };
    }

    /// <summary>
    /// Runs the calling goal as one agent run, with only the tools its [Uses] grants. Pass inputs in parameter order.
    /// A string goal returns text; other types use structured output.
    /// </summary>
    protected async Task<T> Execute<T>(object?[] args, CancellationToken cancellationToken = default, [CallerMemberName] string action = "")
    {
        // The goal method that called Execute.
        var method = GetType().GetMethod(action, GoalMethods)
            ?? throw new InvalidOperationException($"Execute must be called from a goal method of {GetType().Name}, but was called from '{action}'.");

        // Rechecked here in case registration was skipped.
        EnsureCapabilityAllowed(GetType(), method);

        var uses = method.GetCustomAttribute<UsesAttribute>();
        var goal = method.GetCustomAttribute<GoalAttribute>() ?? throw new InvalidOperationException($"{GetType().Name}.{method.Name} calls Execute but has no [Goal].");

        var stores = (uses?.Capabilities ?? [])
            .Select(c => c.GetType().GetCustomAttribute<CapabilityListAttribute>()!.Store)
            .Distinct()
            .ToList();

        // Filled inside the try, so stores created before a failure are still disposed.
        var storeInstances = new Dictionary<Type, object>();
        try
        {
            // One instance per store, built with DI.
            foreach (var store in stores)
                storeInstances[store] = ActivatorUtilities.CreateInstance(Parent.ServiceProvider, store);

            // Only methods of granted capabilities; a store may hold others.
            var granted = uses?.Capabilities ?? [];
            var tools = storeInstances
                .SelectMany(store => store.Key
                    .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(m => m.GetCustomAttribute<CapabilityAttribute>() is { } attribute
                                && granted.Contains(attribute.Capability))
                    .Select(m => AIFunctionFactory.Create(m, store.Value)))
                .ToList();

            var agent = new ChatClientAgent(Parent.ChatInterface, new ChatClientAgentOptions
            {
                ChatOptions = new ChatOptions
                {
                    Instructions = $"{BasePrompt}\n\n## Task\n{goal.Prompt}\n\nThe inputs are in the user message, one per line as name: value.",
                    Tools = [.. tools],
                },
                AIContextProviders = [.. ContextProviders],
            }, services: Parent.ServiceProvider);

            var message = Message(method, args);

            // String goals: plain text, no response schema.
            if (typeof(T) == typeof(string))
                return (T)(object)(await agent.RunAsync(message, cancellationToken: cancellationToken)).Text;

            return (await agent.RunAsync<T>(message, cancellationToken: cancellationToken)).Result;
        }
        finally
        {
            // Not owned by the DI scope, so dispose them here.
            foreach (var store in storeInstances.Values)
            {
                if (store is IAsyncDisposable asyncDisposable) await asyncDisposable.DisposeAsync();
                else if (store is IDisposable disposable) disposable.Dispose();
            }
        }
    }

    private const BindingFlags GoalMethods = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>Checks every goal against the set's <see cref="AllowsAttribute"/>. Run at registration.</summary>
    internal static void ValidateAllCapabilities(Type modelCapabilitySubsetType)
    {
        foreach (var goal in modelCapabilitySubsetType.GetMethods(GoalMethods).Where(m => m.IsDefined(typeof(GoalAttribute))))
            EnsureCapabilityAllowed(modelCapabilitySubsetType, goal);
    }

    /// <summary>Throws if <paramref name="goal"/> uses a capability its set doesn't allow.</summary>
    private static void EnsureCapabilityAllowed(Type modelCapabilitySubsetType, MethodInfo goal)
    {
        var allowed = modelCapabilitySubsetType.GetCustomAttribute<AllowsAttribute>()?.Capabilities ?? new HashSet<Enum>();
        var denied = (goal.GetCustomAttribute<UsesAttribute>()?.Capabilities ?? [])
            .Where(c => !allowed.Contains(c))
            .ToList();

        if (denied.Count > 0)
            throw new InvalidOperationException(
                $"{modelCapabilitySubsetType.Name}.{goal.Name} uses {string.Join(", ", denied.Select(c => $"{c.GetType().Name}.{c}"))}, which {modelCapabilitySubsetType.Name} does not allow. " +
                $"Add it to [Allows] on {modelCapabilitySubsetType.Name} if it should.");
    }

    /// <summary>
    /// Throws if two providers share a type, e.g. <c>[AcceptContext&lt;ClockProvider&gt;(), new ClockProvider()]</c>.
    /// </summary>
    private static void EnsureUniqueProviderTypes(IEnumerable<AIContextProvider> providers, Type modelCapabilitySubsetType)
    {
        var duplicated = providers
            .GroupBy(p => p.GetType())
            .Where(g => g.Count() > 1)
            .Select(g => g.Key.Name)
            .ToList();

        if (duplicated.Count > 0)
            throw new InvalidOperationException(
                $"{modelCapabilitySubsetType.Name}.ContextProviders has more than one {string.Join(", ", duplicated)}. List each provider type once.");
    }

    /// <summary>The user message: one "name: value" per input, or "(no inputs)". CancellationToken is skipped.</summary>
    private static string Message(MethodInfo goal, object?[] args)
    {
        var inputs = goal.GetParameters().Where(p => p.ParameterType != typeof(CancellationToken)).ToList();
        if (inputs.Count != args.Length)
            throw new ArgumentException(
                $"{goal.DeclaringType?.Name}.{goal.Name} has {inputs.Count} inputs but passed {args.Length} to Execute.", nameof(args));

        // The agent rejects an empty message.
        if (inputs.Count == 0) return "(no inputs)";

        return string.Join("\n\n", inputs.Select((input, i) => $"{input.Name}: {AsText(args[i])}"));
    }

    /// <summary>Strings as is; anything else as JSON.</summary>
    private static string AsText(object? value) => value switch
    {
        null => "",
        string text => text,
        _ => JsonSerializer.Serialize(value, AIJsonUtilities.DefaultOptions),
    };
}

