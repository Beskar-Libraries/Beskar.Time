using System.Globalization;
using Beskar.Time.Contracts.Calendar;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Fixed-offset <see cref="DateTimeZone"/> with constant UTC offset and no daylight saving transitions.
/// </summary>
public sealed class FixedDateTimeZone : DateTimeZone
{
   private const int QuarterHourSeconds = 15 * TimeConstants.SecondsPerMinute;
   private const int MinQuarterHourIndex = TimeConstants.MinOffsetSeconds / QuarterHourSeconds;
   private const int MaxQuarterHourIndex = TimeConstants.MaxOffsetSeconds / QuarterHourSeconds;

   private static readonly FixedDateTimeZone?[] CachedQuarterHourZones = new FixedDateTimeZone?[MaxQuarterHourIndex - MinQuarterHourIndex + 1];

   private readonly ZoneInterval _interval;

   /// <summary>Initializes a new <see cref="FixedDateTimeZone"/> with a default <c>UTC±HH:mm</c> identifier.</summary>
   public FixedDateTimeZone(UtcOffset offset)
      : this(FormatFixedZoneId(offset), offset)
   {
   }

   /// <summary>Initializes a new <see cref="FixedDateTimeZone"/> with an explicit identifier and offset.</summary>
   public FixedDateTimeZone(string id, UtcOffset offset)
      : base(id, isFixed: true, offset, offset)
   {
      _interval = new ZoneInterval(id, null, null, offset, UtcOffset.Zero);
   }

   /// <summary>Gets the constant UTC offset of this zone.</summary>
   public UtcOffset Offset => MinOffset;

   internal static FixedDateTimeZone CreateOrCached(UtcOffset offset)
   {
      if (offset.TotalSeconds % QuarterHourSeconds == 0)
      {
         var slot = (offset.TotalSeconds / QuarterHourSeconds) - MinQuarterHourIndex;
         var existing = Volatile.Read(ref CachedQuarterHourZones[slot]);

         if (existing is not null)
         {
            return existing;
         }

         var created = new FixedDateTimeZone(offset);
         var winner = Interlocked.CompareExchange(ref CachedQuarterHourZones[slot], created, null);
         return winner ?? created;
      }

      return new FixedDateTimeZone(offset);
   }

   /// <inheritdoc />
   public override ZoneInterval GetZoneInterval(Instant instant) => _interval;

   /// <inheritdoc />
   public override UtcOffset GetUtcOffset(Instant instant) => MinOffset;

   private static string FormatFixedZoneId(UtcOffset offset)
      => offset.TotalSeconds == 0
         ? "UTC"
         : string.Concat("UTC", offset.ToString("G", CultureInfo.InvariantCulture));
}
