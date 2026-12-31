using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Contracts.Interfaces;

/// <summary>
/// Observer receiving temporal telemetry, DST rejection diagnostics, unknown time zone lookups, and clock drift alerts.
/// </summary>
public interface ITimeObserver
{
   /// <summary>Handles an emitted <see cref="TimeEvent"/> asynchronously.</summary>
   public ValueTask OnEventAsync(TimeEvent timeEvent, CancellationToken ct = default);
}
