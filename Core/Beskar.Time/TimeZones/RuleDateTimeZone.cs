using Beskar.Time.Contracts.Models;

namespace Beskar.Time.TimeZones;

/// <summary>
/// Deterministic, OS-independent <see cref="DateTimeZone"/> backed by an immutable sorted table of contiguous <see cref="ZoneInterval"/>s.
/// </summary>
public sealed class RuleDateTimeZone : DateTimeZone
{
   private readonly ZoneInterval[] _intervals;

   /// <summary>Initializes a new <see cref="RuleDateTimeZone"/> from contiguous, strictly ordered <see cref="ZoneInterval"/>s.</summary>
   public RuleDateTimeZone(string id, IReadOnlyList<ZoneInterval> intervals)
      : base(id, ComputeIsFixed(intervals), ComputeMinOffset(intervals), ComputeMaxOffset(intervals))
   {
      ValidateContiguous(intervals);
      _intervals = [.. intervals];
   }

   /// <summary>Gets the immutable sequence of precomputed <see cref="ZoneInterval"/> entries.</summary>
   public IReadOnlyList<ZoneInterval> Intervals => _intervals;

   /// <inheritdoc />
   public override ZoneInterval GetZoneInterval(Instant instant)
   {
      var lo = 0;
      var hi = _intervals.Length - 1;

      while (lo <= hi)
      {
         var mid = lo + ((hi - lo) >> 1);
         var interval = _intervals[mid];

         if (interval.Start.HasValue && instant < interval.Start.Value)
         {
            hi = mid - 1;
         }
         else if (interval.End.HasValue && instant >= interval.End.Value)
         {
            lo = mid + 1;
         }
         else
         {
            return interval;
         }
      }

      return _intervals[^1];
   }

   private static bool ComputeIsFixed(IReadOnlyList<ZoneInterval> intervals)
   {
      ArgumentNullException.ThrowIfNull(intervals);

      if (intervals.Count == 0)
      {
         throw new ArgumentException("At least one ZoneInterval is required.", nameof(intervals));
      }

      for (var i = 0; i < intervals.Count; i++)
      {
         if (intervals[i] is null)
         {
            throw new ArgumentException("ZoneIntervals must not contain null entries.", nameof(intervals));
         }
      }

      return intervals.Count == 1 && !intervals[0].HasStart && !intervals[0].HasEnd;
   }

   private static UtcOffset ComputeMinOffset(IReadOnlyList<ZoneInterval> intervals)
   {
      var min = intervals[0].WallOffset;

      for (var i = 1; i < intervals.Count; i++)
      {
         if (intervals[i].WallOffset < min)
         {
            min = intervals[i].WallOffset;
         }
      }

      return min;
   }

   private static UtcOffset ComputeMaxOffset(IReadOnlyList<ZoneInterval> intervals)
   {
      var max = intervals[0].WallOffset;

      for (var i = 1; i < intervals.Count; i++)
      {
         if (intervals[i].WallOffset > max)
         {
            max = intervals[i].WallOffset;
         }
      }

      return max;
   }

   private static void ValidateContiguous(IReadOnlyList<ZoneInterval> intervals)
   {
      if (intervals[0].HasStart)
      {
         throw new ArgumentException("The first ZoneInterval in a RuleDateTimeZone must have Start == null.", nameof(intervals));
      }

      if (intervals[^1].HasEnd)
      {
         throw new ArgumentException("The last ZoneInterval in a RuleDateTimeZone must have End == null.", nameof(intervals));
      }

      for (var i = 0; i < intervals.Count - 1; i++)
      {
         var current = intervals[i];
         var next = intervals[i + 1];

         if (!current.End.HasValue || !next.Start.HasValue || current.End.Value != next.Start.Value)
         {
            throw new ArgumentException("ZoneIntervals must be contiguous with each interval's End equal to the next interval's Start.", nameof(intervals));
         }
      }
   }
}
