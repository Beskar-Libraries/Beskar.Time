using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Contracts.Interfaces;

/// <summary>
/// Abstraction supplying the current UTC <see cref="Instant"/> for testable, deterministic timekeeping.
/// </summary>
public interface IClock
{
   /// <summary>Returns the current instant on the UTC timeline.</summary>
   public Instant GetCurrentInstant();
}
