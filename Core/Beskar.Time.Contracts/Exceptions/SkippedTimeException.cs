using System.Globalization;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Contracts.Exceptions;

/// <summary>
/// Exception thrown when a local wall-clock date and time does not occur in a time zone due to a forward transition gap.
/// </summary>
public sealed class SkippedTimeException : Exception
{
   /// <summary>Gets the skipped local date and time.</summary>
   public LocalDateTime LocalDateTime { get; }

   /// <summary>Gets the time zone in which the local time was skipped.</summary>
   public DateTimeZone Zone { get; }

   /// <summary>Gets the zone interval immediately before the gap.</summary>
   public ZoneInterval IntervalBefore { get; }

   /// <summary>Gets the zone interval immediately after the gap.</summary>
   public ZoneInterval IntervalAfter { get; }

   /// <summary>Initializes a new <see cref="SkippedTimeException"/>.</summary>
   public SkippedTimeException(
      LocalDateTime localDateTime,
      DateTimeZone zone,
      ZoneInterval intervalBefore,
      ZoneInterval intervalAfter)
      : base($"Local time '{localDateTime.ToString("G", CultureInfo.InvariantCulture)}' does not exist in time zone '{zone.Id}' due to a transition from {intervalBefore.WallOffset.ToString("G", CultureInfo.InvariantCulture)} to {intervalAfter.WallOffset.ToString("G", CultureInfo.InvariantCulture)}.")
   {
      LocalDateTime = localDateTime;
      Zone = zone;
      IntervalBefore = intervalBefore;
      IntervalAfter = intervalAfter;
   }
}
