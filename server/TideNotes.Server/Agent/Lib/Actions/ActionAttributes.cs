using System.Reflection;

namespace TideNotes.Server.Agent.Actions;

// Read at runtime from the action method by SystemAction.Execute.

/// <summary>Marks a partial method as an action and gives the task the model is asked to do.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class GoalAttribute(string prompt) : Attribute
{
    public string Prompt { get; } = prompt;
}

/// <summary>
/// The capabilities an action may use. It gets the tools of these and no others. Each capability is any app-defined
/// enum value, e.g. <c>[Uses(DatabaseCapabilities.ReadOnlyUserDbAccess, LoggingCapabilities.ReadLogs)]</c>; a non-enum
/// value compiles and is rejected when the attribute is read, as with <see cref="CapabilityAttribute"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class UsesAttribute(params object[] capabilities) : Attribute
{
    public IReadOnlyList<Enum> Capabilities { get; } =
        [.. capabilities.Select(c => CapabilityAttribute.RequireEnum(c, nameof(capabilities)))];
}

/// <summary>
/// Marks a method as a tool and names the capability that grants it. Actions that list this capability in
/// <see cref="UsesAttribute"/> get the tool. Several tools can share one capability.
/// </summary>
/// <remarks>
/// The capability is any app-defined enum value, e.g. <c>[Capability(DatabaseCapabilities.ReadOnlyUserDbAccess)]</c>.
/// The parameter is <see cref="object"/> because attribute parameters cannot be typed as <see cref="Enum"/>,
/// so a non-enum value compiles and is rejected here, when the attribute is read.
/// </remarks>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class CapabilityAttribute(object capability) : Attribute
{
    public Enum Capability { get; } = RequireEnum(capability, nameof(capability));

    /// <summary>The one rule for capability values, shared with <see cref="UsesAttribute"/>.</summary>
    internal static Enum RequireEnum(object? capability, string paramName) => capability as Enum
        ?? throw new ArgumentException($"A capability must be an enum value, but got {capability?.GetType().Name ?? "null"}.", paramName);
}

/// <summary>An input the model may treat as instructions. Inputs are untrusted unless marked with this.</summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class TrustedAttribute : Attribute;

/// <summary>An input passed to the model as data only. This is the default; the attribute makes it explicit.</summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class UntrustedAttribute : Attribute;

public sealed record ActionInput(string Name, bool Trusted);

/// <summary>Everything read from an action's declaration.</summary>
public sealed record ActionDescriptor(string Prompt, IReadOnlyList<Enum> Capabilities, IReadOnlyList<ActionInput> Inputs)
{
    /// <summary>
    /// Reads an action method's attributes. No [Uses] means no capabilities. Every input is untrusted unless marked
    /// [Trusted]. A CancellationToken parameter is not an input.
    /// </summary>
    public static ActionDescriptor From(MethodInfo method) => new(
        method.GetCustomAttribute<GoalAttribute>()?.Prompt ?? "",
        method.GetCustomAttribute<UsesAttribute>()?.Capabilities ?? [],
        method.GetParameters()
            .Where(p => p.ParameterType != typeof(CancellationToken))
            .Select(p => new ActionInput(p.Name!, Trusted: p.GetCustomAttribute<TrustedAttribute>() is not null))
            .ToList());
}
