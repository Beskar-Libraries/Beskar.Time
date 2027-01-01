using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Tests.Support;

public sealed class TestUtcDateTimeEntity
{
   public int Id { get; set; }

   public Instant RecordedAtUtc { get; set; }

   public ZonedDateTime CustomZonedAt { get; set; }
}
