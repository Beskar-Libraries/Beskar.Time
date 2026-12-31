using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Clocks;

/// <summary>
/// Singleton <see cref="IClock"/> reading UTC wall-clock instants from <see cref="DateTimeOffset.UtcNow"/>.
/// </summary>
public sealed class SystemClock : IClock
{
   /// <summary>Gets the singleton system clock instance.</summary>
   public static SystemClock Instance { get; } = new();

   private SystemClock()
   {
   }

   /// <inheritdoc />
   public Instant GetCurrentInstant() => Instant.FromDateTimeOffset(DateTimeOffset.UtcNow);
}
