namespace Easy.Agent.Attributes;

[AttributeUsage(AttributeTargets.Method)]
public sealed class UsesAttribute(params object[] capabilities) : Attribute
{
    public IReadOnlyList<Enum> Capabilities { get; } =
        [.. capabilities.Select(c => CapabilityAttribute.RequireEnum(c, nameof(capabilities)))];
}