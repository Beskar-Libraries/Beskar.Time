using Beskar.Time.Contracts.Interfaces;

namespace Beskar.Time.Clocks;

/// <summary>
/// Adapter exposing any <see cref="IClock"/> as a BCL <see cref="TimeProvider"/> for seamless framework and Beskar ecosystem interop.
/// </summary>
public sealed class ClockTimeProviderAdapter : TimeProvider
{
   private readonly IClock _clock;

   /// <summary>Initializes a new <see cref="ClockTimeProviderAdapter"/>.</summary>
   public ClockTimeProviderAdapter(IClock clock)
   {
      ArgumentNullException.ThrowIfNull(clock);
      _clock = clock;
   }

   /// <inheritdoc />
   public override DateTimeOffset GetUtcNow() => _clock.GetCurrentInstant().ToDateTimeOffset();
}
