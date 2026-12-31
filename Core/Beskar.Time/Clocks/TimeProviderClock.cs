using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Clocks;

/// <summary>
/// Adapter exposing any BCL <see cref="TimeProvider"/> as a <c>Beskar.Time</c> <see cref="IClock"/>.
/// </summary>
public sealed class TimeProviderClock : IClock
{
   private readonly TimeProvider _timeProvider;

   /// <summary>Initializes a new <see cref="TimeProviderClock"/> wrapping <paramref name="timeProvider"/>.</summary>
   public TimeProviderClock(TimeProvider timeProvider)
   {
      ArgumentNullException.ThrowIfNull(timeProvider);
      _timeProvider = timeProvider;
   }

   /// <inheritdoc />
   public Instant GetCurrentInstant() => Instant.FromDateTimeOffset(_timeProvider.GetUtcNow());
}
