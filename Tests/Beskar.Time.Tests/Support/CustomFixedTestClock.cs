using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Tests.Support;

public sealed class CustomFixedTestClock : IClock
{
   public static Instant FixedInstant { get; } = Instant.FromUtc(2026, 9, 15, 8, 30, 0);

   public Instant GetCurrentInstant() => FixedInstant;
}
