namespace Easy.Agent.Attributes;

/// <summary>
/// The capabilities a capability set's goals may use: its ceiling. Every goal's <see cref="UsesAttribute"/> must be
/// within it. A set without [Allows] allows nothing. Not inherited, so every set states its own.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class AllowsAttribute(params object[] capabilities) : Attribute
{
    public IReadOnlySet<Enum> Capabilities { get; } =
        capabilities.Select(c => CapabilityAttribute.RequireEnum(c, nameof(capabilities))).ToHashSet();
}
