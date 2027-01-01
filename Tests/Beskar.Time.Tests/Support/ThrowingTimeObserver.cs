using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Tests.Support;

public sealed class ThrowingTimeObserver : ITimeObserver
{
   public ValueTask OnEventAsync(TimeEvent timeEvent, CancellationToken ct = default)
      => throw new InvalidOperationException("Simulated observer failure.");
}
