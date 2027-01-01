using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Tests.Support;

public sealed class TestTimeEntity
{
   public int Id { get; set; }

   public string Label { get; set; } = string.Empty;

   public Instant CreatedUtc { get; set; }

   public Duration Elapsed { get; set; }

   public LocalDate CalendarDate { get; set; }

   public LocalTime WallTime { get; set; }

   public LocalDateTime LocalTimestamp { get; set; }

   public UtcOffset Offset { get; set; }

   public OffsetDateTime OffsetTimestamp { get; set; }

   public OffsetDate OffsetDay { get; set; }

   public OffsetTime OffsetClockTime { get; set; }

   public ZonedDateTime ZonedTimestamp { get; set; }

   public YearMonth BillingMonth { get; set; }

   public AnnualDate RenewalDay { get; set; }

   public TimeZoneId ZoneId { get; set; }

   public Period RetentionPeriod { get; set; }

   public DateInterval ActiveDates { get; set; }

   public Interval ActiveWindow { get; set; }
}
