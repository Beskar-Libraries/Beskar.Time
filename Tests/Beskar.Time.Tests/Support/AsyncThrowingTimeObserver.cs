using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Tests.Support;

public sealed class AsyncThrowingTimeObserver : ITimeObserver
{
   public async ValueTask OnEventAsync(TimeEvent timeEvent, CancellationToken ct = default)
   {
      await Task.Yield();
      throw new InvalidOperationException("Simulated async observer failure.");
   }
}
