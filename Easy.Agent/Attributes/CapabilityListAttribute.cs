namespace Easy.Agent.Attributes;

/// <summary>
/// Marks an enum as a list of capabilities and names the store whose <see cref="CapabilityAttribute"/> methods implement them.
/// Read it without knowing the store type: <c>capability.GetType().GetCustomAttribute&lt;CapabilityListAttribute&gt;()?.Store</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Enum, AllowMultiple = false)]
public abstract class CapabilityListAttribute : Attribute
{
    public abstract Type Store { get; }
}

/// <inheritdoc/>
[AttributeUsage(AttributeTargets.Enum, AllowMultiple = false)]
public sealed class CapabilityListAttribute<TStore> : CapabilityListAttribute where TStore : class
{
    public override Type Store => typeof(TStore);
}
