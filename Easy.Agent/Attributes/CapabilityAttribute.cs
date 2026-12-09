namespace Easy.Agent.Attributes;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class CapabilityAttribute(object capability) : Attribute
{
    public Enum Capability { get; } = RequireEnum(capability, nameof(capability));

    /// <summary>The one rule for capability values, shared with <see cref="UsesAttribute"/>.</summary>
    internal static Enum RequireEnum(object? capability, string paramName) =>
        capability is Enum value && value.GetType().IsDefined(typeof(CapabilityListAttribute), inherit: false)
            ? value
            : throw new ArgumentException($"A capability must be a value of an enum marked [CapabilityList<TStore>], but got {capability?.GetType().Name ?? "null"}.", paramName);
}