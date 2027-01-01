using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Example;

/// <summary>
/// Sample EF Core entity demonstrating native persistence of <c>Beskar.Time</c> value types.
/// </summary>
public sealed class ScheduledDeploymentEntity
{
   /// <summary>Gets or sets the primary key.</summary>
   public int Id { get; set; }

   /// <summary>Gets or sets the deployment release code.</summary>
   public string ReleaseCode { get; set; } = string.Empty;

   /// <summary>Gets or sets the UTC creation instant with nanosecond precision.</summary>
   public Instant CreatedAtUtc { get; set; }

   /// <summary>Gets or sets the zoned maintenance start timestamp (RFC 9557).</summary>
   public ZonedDateTime MaintenanceStart { get; set; }

   /// <summary>Gets or sets the target release calendar date.</summary>
   public LocalDate ReleaseDate { get; set; }

   /// <summary>Gets or sets the target local cutoff time.</summary>
   public LocalTime CutoffTime { get; set; }

   /// <summary>Gets or sets the expected maintenance duration.</summary>
   public Duration ExpectedDuration { get; set; }

   /// <summary>Gets or sets the warranty calendar period.</summary>
   public Period SupportPeriod { get; set; }

   /// <summary>Gets or sets the billing year-month.</summary>
   public YearMonth BillingCycle { get; set; }

   /// <summary>Gets or sets the annual renewal month and day.</summary>
   public AnnualDate AnnualRenewal { get; set; }

   /// <summary>Gets or sets the owner time zone ID.</summary>
   public TimeZoneId OwnerTimeZone { get; set; }

   /// <summary>Gets or sets the freeze date range.</summary>
   public DateInterval FreezeDates { get; set; }

   /// <summary>Gets or sets the exact UTC rollout window interval.</summary>
   public Interval RolloutWindow { get; set; }
}
