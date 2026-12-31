using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Time.DependencyInjection;

/// <summary>
/// Fluent builder returned by <see cref="BeskarTimeServiceCollectionExtensions"/> for chaining optional <c>Beskar.Time</c> adapters.
/// </summary>
public sealed class BeskarTimeBuilder
{
   /// <summary>Gets the underlying <see cref="IServiceCollection"/>.</summary>
   public IServiceCollection Services { get; }

   /// <summary>Initializes a new <see cref="BeskarTimeBuilder"/>.</summary>
   public BeskarTimeBuilder(IServiceCollection services)
   {
      ArgumentNullException.ThrowIfNull(services);
      Services = services;
   }
}
