using Easy.Agent.ContextSets;
using Microsoft.Extensions.DependencyInjection;

namespace Easy.Agent.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers a context set as scoped, after checking each of its capability sets: every goal's [Uses] must be
    /// within its set's [Allows]. Throws if one is not, so the app does not start with a goal that exceeds its ceiling.
    /// The capability sets are found from the context set's properties of a <see cref="ModelCapabilitySubSet"/> type.
    /// </summary>
    public static IServiceCollection AddModelContextSet<TUniversalModelContext>(this IServiceCollection services)
        where TUniversalModelContext : UniversalModelContextSet
    {
        foreach (var property in typeof(TUniversalModelContext).GetProperties()
                     .Where(p => p.PropertyType.IsSubclassOf(typeof(ModelCapabilitySubSet))))
            ModelCapabilitySubSet.ValidateAllCapabilities(property.PropertyType);

        return services.AddScoped<TUniversalModelContext>();
    }
}
