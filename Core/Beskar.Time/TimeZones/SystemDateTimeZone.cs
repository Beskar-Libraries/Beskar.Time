using System.Collections.Concurrent;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.TimeZones;

/// <summary>
/// Precomputed O(log N) <see cref="DateTimeZone"/> backed by .NET's ICU/OS <see cref="TimeZoneInfo"/> transition data,
/// with exact on-demand per-year transition caching outside the primary 1900-2100 window.
/// </summary>
public sealed class SystemDateTimeZone : DateTimeZone
{
   private const int MaxOutOfWindowCachedYears = 256;

   private static readonly Instant CacheWindowStart = Instant.FromUtc(1900, 1, 1);
   private static readonly Instant CacheWindowEnd = Instant.FromUtc(2101, 1, 1);
   private static readonly Duration ProbeStep = Duration.FromDays(7);

   private readonly TimeZoneInfo _timeZoneInfo;
   private readonly ZoneInterval[] _cachedIntervals;
   private readonly ConcurrentDictionary<int, ZoneInterval[]> _extendedYearCache = new();

   private SystemDateTimeZone(
      string id,
      TimeZoneInfo timeZoneInfo,
      ZoneInterval[] cachedIntervals,
      bool isFixed,
      UtcOffset minOffset,
      UtcOffset maxOffset)
      : base(id, isFixed, minOffset, maxOffset)
   {
      _timeZoneInfo = timeZoneInfo;
      _cachedIntervals = cachedIntervals;
   }

   /// <summary>Gets the underlying BCL <see cref="System.TimeZoneInfo"/>.</summary>
   public TimeZoneInfo TimeZoneInfo => _timeZoneInfo;

   /// <summary>Builds a cached <see cref="SystemDateTimeZone"/> from a BCL <see cref="System.TimeZoneInfo"/>.</summary>
   public static SystemDateTimeZone FromTimeZoneInfo(TimeZoneInfo timeZoneInfo, string? preferredId = null)
   {
      ArgumentNullException.ThrowIfNull(timeZoneInfo);

      var canonicalId = ResolveCanonicalId(timeZoneInfo, preferredId);
      var baseOffset = UtcOffset.FromTimeSpan(timeZoneInfo.BaseUtcOffset);

      var adjustmentRules = timeZoneInfo.GetAdjustmentRules();

      if (!timeZoneInfo.SupportsDaylightSavingTime && adjustmentRules.Length == 0)
      {
         var single = new ZoneInterval(timeZoneInfo.StandardName, null, null, baseOffset, UtcOffset.Zero);
         return new SystemDateTimeZone(canonicalId, timeZoneInfo, [single], isFixed: true, baseOffset, baseOffset);
      }

      var hasActiveOutOfWindowRule = false;
      var ruleMinOffset = baseOffset;
      var ruleMaxOffset = baseOffset;

      for (var i = 0; i < adjustmentRules.Length; i++)
      {
         var rule = adjustmentRules[i];

         if ((rule.DateStart.Year < 1900 || rule.DateEnd.Year > 2100)
             && (rule.DaylightDelta != TimeSpan.Zero || rule.BaseUtcOffsetDelta != TimeSpan.Zero))
         {
            hasActiveOutOfWindowRule = true;
            var stdSeconds = (long)baseOffset.TotalSeconds + (rule.BaseUtcOffsetDelta.Ticks / TimeConstants.TicksPerSecond);

            if (stdSeconds >= TimeConstants.MinOffsetSeconds && stdSeconds <= TimeConstants.MaxOffsetSeconds)
            {
               var stdOffset = UtcOffset.FromSeconds((int)stdSeconds);

               if (stdOffset < ruleMinOffset)
               {
                  ruleMinOffset = stdOffset;
               }

               if (stdOffset > ruleMaxOffset)
               {
                  ruleMaxOffset = stdOffset;
               }
            }

            var dstSeconds = stdSeconds + (rule.DaylightDelta.Ticks / TimeConstants.TicksPerSecond);

            if (dstSeconds >= TimeConstants.MinOffsetSeconds && dstSeconds <= TimeConstants.MaxOffsetSeconds)
            {
               var dstOffset = UtcOffset.FromSeconds((int)dstSeconds);

               if (dstOffset < ruleMinOffset)
               {
                  ruleMinOffset = dstOffset;
               }

               if (dstOffset > ruleMaxOffset)
               {
                  ruleMaxOffset = dstOffset;
               }
            }
         }
      }

      var intervals = BuildTransitionTable(
         timeZoneInfo,
         CacheWindowStart,
         CacheWindowEnd,
         unboundedIfSingle: !hasActiveOutOfWindowRule,
         out var minOffset,
         out var maxOffset);

      if (ruleMinOffset < minOffset)
      {
         minOffset = ruleMinOffset;
      }

      if (ruleMaxOffset > maxOffset)
      {
         maxOffset = ruleMaxOffset;
      }

      var isFixed = !hasActiveOutOfWindowRule && intervals.Length == 1 && !intervals[0].HasStart && !intervals[0].HasEnd;
      return new SystemDateTimeZone(canonicalId, timeZoneInfo, intervals, isFixed, minOffset, maxOffset);
   }

   /// <inheritdoc />
   public override ZoneInterval GetZoneInterval(Instant instant)
   {
      if (IsFixed)
      {
         return _cachedIntervals[0];
      }

      if (instant >= CacheWindowStart && instant < CacheWindowEnd)
      {
         return BinarySearch(_cachedIntervals, instant);
      }

      var year = instant.ToUtcDate().Year;
      var yearIntervals = GetOrComputeYearIntervals(year);
      return BinarySearch(yearIntervals, instant);
   }

   private ZoneInterval[] GetOrComputeYearIntervals(int year)
   {
      if (_extendedYearCache.TryGetValue(year, out var existing))
      {
         return existing;
      }

      var yearStart = Instant.FromUtc(year, 1, 1);
      Instant? yearEnd = year < TimeConstants.MaxYear ? Instant.FromUtc(year + 1, 1, 1) : null;
      var probeEnd = yearEnd ?? Instant.MaxValue;

      var computed = BuildTransitionTable(_timeZoneInfo, yearStart, probeEnd, unboundedIfSingle: false, out _, out _);

      if (year == TimeConstants.MinYear && computed.Length > 0)
      {
         var first = computed[0];
         computed[0] = new ZoneInterval(first.Name, null, first.End, first.WallOffset, first.Savings);
      }

      if (year == TimeConstants.MaxYear && computed.Length > 0)
      {
         var last = computed[^1];
         computed[^1] = new ZoneInterval(last.Name, last.Start, null, last.WallOffset, last.Savings);
      }

      if (_extendedYearCache.Count >= MaxOutOfWindowCachedYears)
      {
         _extendedYearCache.Clear();
      }

      return _extendedYearCache.GetOrAdd(year, computed);
   }

   private static ZoneInterval BinarySearch(ZoneInterval[] intervals, Instant instant)
   {
      var lo = 0;
      var hi = intervals.Length - 1;

      while (lo <= hi)
      {
         var mid = lo + ((hi - lo) >> 1);
         var interval = intervals[mid];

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

      return intervals[^1];
   }

   private static ZoneInterval[] BuildTransitionTable(
      TimeZoneInfo tz,
      Instant windowStart,
      Instant windowEnd,
      bool unboundedIfSingle,
      out UtcOffset minOffset,
      out UtcOffset maxOffset)
   {
      var transitions = new List<Instant>(unboundedIfSingle ? 512 : 4);
      var cursor = windowStart;
      var currentOffset = GetOffsetSafe(tz, cursor);
      var currentDst = IsDstSafe(tz, cursor);

      minOffset = currentOffset;
      maxOffset = currentOffset;

      while (cursor < windowEnd)
      {
         var nextResult = cursor.TryPlus(ProbeStep);
         var next = nextResult.HasValue && nextResult.Success < windowEnd ? nextResult.Success : windowEnd;

         var nextOffset = GetOffsetSafe(tz, next);
         var nextDst = IsDstSafe(tz, next);

         if (nextOffset != currentOffset || nextDst != currentDst)
         {
            var transitionInstant = BinarySearchTransition(tz, cursor, next, currentOffset, currentDst);

            if (transitionInstant <= cursor || transitionInstant >= windowEnd)
            {
               break;
            }

            transitions.Add(transitionInstant);
            currentOffset = GetOffsetSafe(tz, transitionInstant);
            currentDst = IsDstSafe(tz, transitionInstant);

            if (currentOffset < minOffset)
            {
               minOffset = currentOffset;
            }

            if (currentOffset > maxOffset)
            {
               maxOffset = currentOffset;
            }

            cursor = transitionInstant;
         }
         else
         {
            cursor = next;
         }
      }

      if (transitions.Count == 0)
      {
         var sample = unboundedIfSingle ? Instant.UnixEpoch : windowStart;
         var soleOffset = GetOffsetSafe(tz, sample);
         var soleDst = IsDstSafe(tz, sample);
         var soleSavings = EstimateSavings(tz, soleOffset, soleDst);
         var soleName = soleDst ? tz.DaylightName : tz.StandardName;
         minOffset = soleOffset;
         maxOffset = soleOffset;

         return unboundedIfSingle
            ? [new ZoneInterval(soleName, null, null, soleOffset, soleSavings)]
            : [new ZoneInterval(soleName, windowStart, windowEnd == Instant.MaxValue ? null : windowEnd, soleOffset, soleSavings)];
      }

      var intervals = new ZoneInterval[transitions.Count + 1];

      for (var i = 0; i < intervals.Length; i++)
      {
         Instant? start = i == 0 ? windowStart : transitions[i - 1];
         Instant? end = i == transitions.Count ? (windowEnd == Instant.MaxValue ? null : windowEnd) : transitions[i];
         var sample = start.Value;
         var wallOffset = GetOffsetSafe(tz, sample);
         var isDst = IsDstSafe(tz, sample);
         var savings = EstimateSavings(tz, wallOffset, isDst);
         var name = isDst ? tz.DaylightName : tz.StandardName;

         if (wallOffset < minOffset)
         {
            minOffset = wallOffset;
         }

         if (wallOffset > maxOffset)
         {
            maxOffset = wallOffset;
         }

         intervals[i] = new ZoneInterval(name, start, end, wallOffset, savings);
      }

      return intervals;
   }

   private static Instant BinarySearchTransition(
      TimeZoneInfo tz,
      Instant low,
      Instant high,
      UtcOffset lowOffset,
      bool lowDst)
   {
      var loSec = low.ToUnixTimeSeconds();
      var hiSec = high.ToUnixTimeSeconds();

      while (loSec + 1 < hiSec)
      {
         var midSec = loSec + ((hiSec - loSec) >> 1);
         var midInstant = Instant.FromUnixTimeSeconds(midSec);
         var midOffset = GetOffsetSafe(tz, midInstant);
         var midDst = IsDstSafe(tz, midInstant);

         if (midOffset == lowOffset && midDst == lowDst)
         {
            loSec = midSec;
         }
         else
         {
            hiSec = midSec;
         }
      }

      return Instant.FromUnixTimeSeconds(hiSec);
   }

   private static UtcOffset GetOffsetSafe(TimeZoneInfo tz, Instant instant)
   {
      try
      {
         return UtcOffset.FromTimeSpan(tz.GetUtcOffset(instant.ToDateTimeUtc()));
      }
      catch (ArgumentOutOfRangeException)
      {
         return UtcOffset.FromTimeSpan(tz.BaseUtcOffset);
      }
   }

   private static bool IsDstSafe(TimeZoneInfo tz, Instant instant)
   {
      try
      {
         return tz.IsDaylightSavingTime(instant.ToDateTimeUtc());
      }
      catch (ArgumentOutOfRangeException)
      {
         return false;
      }
   }

   private static UtcOffset EstimateSavings(TimeZoneInfo tz, UtcOffset wallOffset, bool isDst)
   {
      if (!isDst)
      {
         return UtcOffset.Zero;
      }

      var baseOffset = UtcOffset.FromTimeSpan(tz.BaseUtcOffset);
      var diff = wallOffset.TotalSeconds - baseOffset.TotalSeconds;

      if (diff != 0 && Math.Abs(diff) <= 7_200)
      {
         return UtcOffset.FromSeconds(diff);
      }

      return UtcOffset.FromHours(1);
   }

   private static string ResolveCanonicalId(TimeZoneInfo tz, string? preferredId)
   {
      if (!string.IsNullOrWhiteSpace(preferredId) && TimeZoneId.IsValidIdentifier(preferredId.AsSpan()))
      {
         if (TimeZoneInfo.TryConvertWindowsIdToIanaId(preferredId, out var convertedPreferred)
             && TimeZoneId.IsValidIdentifier(convertedPreferred.AsSpan()))
         {
            return convertedPreferred;
         }

         return preferredId;
      }

      if (TimeZoneInfo.TryConvertWindowsIdToIanaId(tz.Id, out var ianaId)
          && TimeZoneId.IsValidIdentifier(ianaId.AsSpan()))
      {
         return ianaId;
      }

      return tz.Id;
   }
}
