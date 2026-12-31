namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Zero-cost singleton implementation of the UTC (<c>+00:00</c>) <see cref="DateTimeZone"/>.
/// </summary>
public sealed class UtcDateTimeZone : DateTimeZone
{
   private static readonly ZoneInterval UtcInterval = new("UTC", null, null, UtcOffset.Zero, UtcOffset.Zero);

   /// <summary>Gets the singleton UTC time zone instance.</summary>
   public static UtcDateTimeZone Instance { get; } = new();

   private UtcDateTimeZone()
      : base("UTC", isFixed: true, UtcOffset.Zero, UtcOffset.Zero)
   {
   }

   /// <inheritdoc />
   public override ZoneInterval GetZoneInterval(Instant instant) => UtcInterval;

   /// <inheritdoc />
   public override UtcOffset GetUtcOffset(Instant instant) => UtcOffset.Zero;
}
