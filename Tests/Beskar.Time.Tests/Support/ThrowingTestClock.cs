using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Tests.Support;

public sealed class ThrowingTestClock : IClock
{
   private int _calls;

   public Instant GetCurrentInstant()
   {
      if (Interlocked.Increment(ref _calls) == 1)
      {
         return Instant.UnixEpoch;
      }

      throw new InvalidOperationException("Simulated backing clock failure.");
   }
}
