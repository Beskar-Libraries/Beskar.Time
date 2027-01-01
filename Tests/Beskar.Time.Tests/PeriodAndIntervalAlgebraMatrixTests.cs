using System.Globalization;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.Intervals;

namespace Beskar.Time.Tests;

public sealed class PeriodAndIntervalAlgebraMatrixTests
{
   [Test]
   [Arguments(2024, 1, 31, 2024, 2, 29, PeriodUnits.YearMonthDay, 0, 1, 0, 0)]
   [Arguments(2024, 1, 31, 2024, 3, 1, PeriodUnits.YearMonthDay, 0, 1, 0, 1)]
   [Arguments(2023, 1, 31, 2023, 2, 28, PeriodUnits.YearMonthDay, 0, 1, 0, 0)]
   [Arguments(2024, 2, 29, 2025, 2, 28, PeriodUnits.YearMonthDay, 1, 0, 0, 0)]
   [Arguments(2024, 2, 29, 2028, 2, 29, PeriodUnits.YearMonthDay, 4, 0, 0, 0)]
   [Arguments(2026, 1, 1, 2026, 1, 22, PeriodUnits.Weeks | PeriodUnits.Days, 0, 0, 3, 0)]
   [Arguments(2026, 1, 1, 2026, 1, 25, PeriodUnits.Weeks | PeriodUnits.Days, 0, 0, 3, 3)]
   [Arguments(2026, 1, 1, 2026, 12, 31, PeriodUnits.Days, 0, 0, 0, 364)]
   [Arguments(2024, 1, 1, 2024, 12, 31, PeriodUnits.Days, 0, 0, 0, 365)]
   [Arguments(2026, 6, 15, 2026, 6, 15, PeriodUnits.YearMonthDay, 0, 0, 0, 0)]
   [Arguments(2026, 6, 15, 2025, 6, 15, PeriodUnits.YearMonthDay, -1, 0, 0, 0)]
   [Arguments(2026, 3, 15, 2026, 1, 10, PeriodUnits.YearMonthDay, 0, -2, 0, -5)]
   public async Task PeriodBetweenLocalDatesMatchesAllRequestedUnits(
      int y1,
      int m1,
      int d1,
      int y2,
      int m2,
      int d2,
      PeriodUnits units,
      int expYears,
      int expMonths,
      int expWeeks,
      int expDays)
   {
      var start = new LocalDate(y1, m1, d1);
      var end = new LocalDate(y2, m2, d2);
      var period = Period.Between(start, end, units);

      await Assert.That(period.Years).IsEqualTo(expYears);
      await Assert.That(period.Months).IsEqualTo(expMonths);
      await Assert.That(period.Weeks).IsEqualTo(expWeeks);
      await Assert.That(period.Days).IsEqualTo(expDays);
      await Assert.That(start + period).IsEqualTo(end);
   }

   [Test]
   [Arguments(PeriodUnits.Hours, 25L, 0L, 0L, 0L)]
   [Arguments(PeriodUnits.Minutes, 0L, 1530L, 0L, 0L)]
   [Arguments(PeriodUnits.Seconds, 0L, 0L, 91845L, 0L)]
   [Arguments(PeriodUnits.Hours | PeriodUnits.Minutes | PeriodUnits.Seconds, 25L, 30L, 45L, 0L)]
   [Arguments(PeriodUnits.AllTimeUnits, 25L, 30L, 45L, 500L)]
   public async Task PeriodBetweenLocalDateTimesCoversEveryTimeUnitMask(
      PeriodUnits units,
      long expHours,
      long expMinutes,
      long expSeconds,
      long expMs)
   {
      var start = new LocalDateTime(2026, 5, 1, 10, 0, 0);
      var end = new LocalDateTime(2026, 5, 2, 11, 30, 45, 500);
      var period = Period.Between(start, end, units);

      await Assert.That(period.Hours).IsEqualTo(expHours);
      await Assert.That(period.Minutes).IsEqualTo(expMinutes);
      await Assert.That(period.Seconds).IsEqualTo(expSeconds);
      await Assert.That(period.Milliseconds).IsEqualTo(expMs);
   }

   [Test]
   public async Task PeriodBuilderNormalizationOperatorsAndTimeDurationWork()
   {
      var builder = new PeriodBuilder
      {
         Years = 1,
         Months = 2,
         Weeks = 1,
         Days = 3,
         Hours = 25,
         Minutes = 90,
         Seconds = 125,
         Milliseconds = 1500
      };

      var raw = builder.Build();
      var normalized = raw.NormalizeTime();

      await Assert.That(raw.HasDateUnits).IsTrue();
      await Assert.That(raw.HasTimeUnits).IsTrue();
      await Assert.That(raw.IsZero).IsFalse();
      await Assert.That(normalized.Hours).IsEqualTo(26L);
      await Assert.That(normalized.Minutes).IsEqualTo(32L);
      await Assert.That(normalized.Seconds).IsEqualTo(6L);
      await Assert.That(normalized.Milliseconds).IsEqualTo(500L);
      await Assert.That(raw.ToTimeDuration()).IsEqualTo(normalized.ToTimeDuration());
      await Assert.That(() => raw.ToDuration()).ThrowsExactly<InvalidOperationException>();

      var timeOnly = Period.FromHours(2) + Period.FromMinutes(30) + Period.FromSeconds(15);
      await Assert.That(timeOnly.ToDuration()).IsEqualTo(Duration.FromSeconds(9015));
      await Assert.That((-timeOnly).ToDuration()).IsEqualTo(Duration.FromSeconds(-9015));
      await Assert.That(timeOnly - timeOnly).IsEqualTo(Period.Zero);
      await Assert.That(raw.ToBuilder().Build()).IsEqualTo(raw);

      var dateOnly = Period.FromYears(1) + Period.FromMonths(2) + Period.FromWeeks(3) + Period.FromDays(4);
      await Assert.That(dateOnly.HasDateUnits).IsTrue();
      await Assert.That(dateOnly.HasTimeUnits).IsFalse();
      await Assert.That(new LocalDate(2026, 1, 1) + dateOnly).IsEqualTo(new LocalDate(2027, 3, 26));
   }

   [Test]
   [Arguments("P0D", 0, 0, 0, 0, 0L, 0L, 0L)]
   [Arguments("P1Y", 1, 0, 0, 0, 0L, 0L, 0L)]
   [Arguments("P2M", 0, 2, 0, 0, 0L, 0L, 0L)]
   [Arguments("P3W", 0, 0, 3, 0, 0L, 0L, 0L)]
   [Arguments("P4D", 0, 0, 0, 4, 0L, 0L, 0L)]
   [Arguments("PT5H", 0, 0, 0, 0, 5L, 0L, 0L)]
   [Arguments("PT6M", 0, 0, 0, 0, 0L, 6L, 0L)]
   [Arguments("PT7S", 0, 0, 0, 0, 0L, 0L, 7L)]
   [Arguments("P1Y2M3W4DT5H6M7S", 1, 2, 3, 4, 5L, 6L, 7L)]
   [Arguments("-P1Y2M3DT4H5M6S", -1, -2, 0, -3, -4L, -5L, -6L)]
   public async Task PeriodIsoParsingAndRoundTripFormattingAreExact(
      string text,
      int years,
      int months,
      int weeks,
      int days,
      long hours,
      long minutes,
      long seconds)
   {
      var parsed = Period.Parse(text, CultureInfo.InvariantCulture);

      await Assert.That(parsed.Years).IsEqualTo(years);
      await Assert.That(parsed.Months).IsEqualTo(months);
      await Assert.That(parsed.Weeks).IsEqualTo(weeks);
      await Assert.That(parsed.Days).IsEqualTo(days);
      await Assert.That(parsed.Hours).IsEqualTo(hours);
      await Assert.That(parsed.Minutes).IsEqualTo(minutes);
      await Assert.That(parsed.Seconds).IsEqualTo(seconds);

      var formatted = parsed.ToString("G", CultureInfo.InvariantCulture);
      await Assert.That(Period.Parse(formatted, CultureInfo.InvariantCulture)).IsEqualTo(parsed);
   }

   [Test]
   public async Task IntervalBoundedHalfBoundedUnboundedAndEmptySemanticsHold()
   {
      var t0 = Instant.FromUtc(2026, 1, 1, 0, 0, 0);
      var t1 = Instant.FromUtc(2026, 1, 1, 1, 0, 0);
      var t2 = Instant.FromUtc(2026, 1, 1, 2, 0, 0);
      var t3 = Instant.FromUtc(2026, 1, 1, 3, 0, 0);

      await Assert.That(() => new Interval(t2, t1)).ThrowsExactly<ArgumentException>();
      await Assert.That(() => Interval.FromStartAndDuration(t1, Duration.FromSeconds(-1))).ThrowsExactly<ArgumentOutOfRangeException>();

      var empty = new Interval(t1, t1);
      await Assert.That(empty.IsEmpty).IsTrue();
      await Assert.That(empty.IsBounded).IsTrue();
      await Assert.That(empty.Duration).IsEqualTo(Duration.Zero);
      await Assert.That(empty.Contains(t1)).IsFalse();

      var a = new Interval(t0, t2);
      var b = new Interval(t1, t3);
      var c = new Interval(t2, t3);

      await Assert.That(a.Contains(t0)).IsTrue();
      await Assert.That(a.Contains(t1)).IsTrue();
      await Assert.That(a.Contains(t2)).IsFalse();
      await Assert.That(a.Overlaps(b)).IsTrue();
      await Assert.That(a.Overlaps(c)).IsFalse();
      await Assert.That(a.OverlapsOrAbuts(c)).IsTrue();
      await Assert.That(a.TryIntersect(b, out var inter)).IsTrue();
      await Assert.That(inter).IsEqualTo(new Interval(t1, t2));
      await Assert.That(a.TryUnion(c, out var union)).IsTrue();
      await Assert.That(union).IsEqualTo(new Interval(t0, t3));
      await Assert.That(new Interval(t0, t1).Gap(new Interval(t2, t3))).IsEqualTo(new Interval(t1, t2));
      await Assert.That(a.Gap(b)).IsNull();
      await Assert.That(a.Contains(new Interval(t0, t1))).IsTrue();
      await Assert.That(a.Contains(b)).IsFalse();

      var unbounded = Interval.Unbounded;
      await Assert.That(unbounded.IsBounded).IsFalse();
      await Assert.That(unbounded.HasStart).IsFalse();
      await Assert.That(unbounded.HasEnd).IsFalse();
      await Assert.That(unbounded.Contains(Instant.MinValue)).IsTrue();
      await Assert.That(unbounded.Contains(Instant.MaxValue)).IsTrue();
      await Assert.That(() => unbounded.Duration).ThrowsExactly<InvalidOperationException>();

      var leftOpen = new Interval(null, t1);
      var rightOpen = new Interval(t1, null);
      await Assert.That(leftOpen.Overlaps(rightOpen)).IsFalse();
      await Assert.That(leftOpen.OverlapsOrAbuts(rightOpen)).IsTrue();
      await Assert.That(leftOpen.TryUnion(rightOpen, out var full)).IsTrue();
      await Assert.That(full).IsEqualTo(Interval.Unbounded);
   }

   [Test]
   public async Task DateIntervalOperationsEnumerationAndBoundsAreExact()
   {
      var d1 = new LocalDate(2026, 5, 1);
      var d2 = new LocalDate(2026, 5, 5);
      var d3 = new LocalDate(2026, 5, 3);
      var d4 = new LocalDate(2026, 5, 10);
      var d5 = new LocalDate(2026, 5, 6);

      await Assert.That(() => new DateInterval(d2, d1)).ThrowsExactly<ArgumentException>();

      var a = new DateInterval(d1, d2);
      var b = new DateInterval(d3, d4);
      var adjacent = new DateInterval(d5, d4);

      await Assert.That(a.Length).IsEqualTo(5);
      await Assert.That(a.Contains(d1)).IsTrue();
      await Assert.That(a.Contains(d2)).IsTrue();
      await Assert.That(a.Contains(d5)).IsFalse();
      await Assert.That(a.Contains(new DateInterval(d1, d3))).IsTrue();
      await Assert.That(a.Overlaps(b)).IsTrue();
      await Assert.That(a.Overlaps(adjacent)).IsFalse();
      await Assert.That(a.TryIntersect(b, out var inter)).IsTrue();
      await Assert.That(inter).IsEqualTo(new DateInterval(d3, d2));
      await Assert.That(a.TryUnion(adjacent, out var union)).IsTrue();
      await Assert.That(union).IsEqualTo(new DateInterval(d1, d4));
      await Assert.That(a.TryUnion(new DateInterval(new LocalDate(2026, 5, 7), d4), out _)).IsFalse();

      var collected = new List<LocalDate>();

      foreach (var day in a)
      {
         collected.Add(day);
      }

      await Assert.That(collected.Count).IsEqualTo(5);
      await Assert.That(collected[0]).IsEqualTo(d1);
      await Assert.That(collected[^1]).IsEqualTo(d2);
   }

   [Test]
   [Arguments(0)]
   [Arguments(1)]
   [Arguments(2)]
   [Arguments(16)]
   [Arguments(31)]
   [Arguments(32)]
   [Arguments(33)]
   [Arguments(64)]
   [Arguments(128)]
   [Arguments(300)]
   public async Task IntervalAlgebraCoalesceMergesAdjacentIntervalsAcrossStackAndPooledPaths(int count)
   {
      var baseInstant = Instant.FromUtc(2026, 1, 1, 0, 0, 0);
      var input = new Interval[count];

      for (var i = 0; i < count; i++)
      {
         var reversed = count - 1 - i;
         var start = baseInstant + Duration.FromHours(reversed);
         input[i] = new Interval(start, start + 1.Hours());
      }

      var coalesced = IntervalAlgebra.Coalesce(input);
      var covered = IntervalAlgebra.TotalCoveredDuration(input);

      if (count == 0)
      {
         await Assert.That(coalesced.Length).IsEqualTo(0);
         await Assert.That(covered).IsEqualTo(Duration.Zero);
      }
      else
      {
         await Assert.That(coalesced.Length).IsEqualTo(1);
         await Assert.That(coalesced[0]).IsEqualTo(new Interval(baseInstant, baseInstant + Duration.FromHours(count)));
         await Assert.That(covered).IsEqualTo(Duration.FromHours(count));
      }
   }

   [Test]
   [Arguments(1)]
   [Arguments(10)]
   [Arguments(31)]
   [Arguments(32)]
   [Arguments(33)]
   [Arguments(80)]
   [Arguments(200)]
   public async Task IntervalAlgebraCoalescePreservesDisjointCountAcrossStackAndPooledPaths(int count)
   {
      var baseInstant = Instant.FromUtc(2026, 1, 1, 0, 0, 0);
      var input = new Interval[count * 2];

      for (var i = 0; i < count; i++)
      {
         var start = baseInstant + Duration.FromHours(i * 3);
         var interval = new Interval(start, start + 1.Hours());
         input[i] = interval;
         input[(count * 2) - 1 - i] = interval;
      }

      var coalesced = IntervalAlgebra.Coalesce(input);
      var covered = IntervalAlgebra.TotalCoveredDuration(input);

      await Assert.That(coalesced.Length).IsEqualTo(count);
      await Assert.That(covered).IsEqualTo(Duration.FromHours(count));

      for (var i = 1; i < coalesced.Length; i++)
      {
         await Assert.That(coalesced[i - 1].End.HasValue).IsTrue();
         await Assert.That(coalesced[i].Start.HasValue).IsTrue();

         if (coalesced[i - 1].End is { } previousEnd && coalesced[i].Start is { } currentStart)
         {
            await Assert.That(previousEnd < currentStart).IsTrue();
         }
      }
   }

   [Test]
   [Arguments(0)]
   [Arguments(1)]
   [Arguments(15)]
   [Arguments(31)]
   [Arguments(32)]
   [Arguments(33)]
   [Arguments(75)]
   [Arguments(150)]
   public async Task IntervalAlgebraSubtractSplitsSourceCorrectlyAcrossStackAndPooledPaths(int exclusionCount)
   {
      var baseInstant = Instant.FromUtc(2026, 1, 1, 0, 0, 0);
      var totalHours = (exclusionCount * 2) + 1;
      var source = new Interval(baseInstant, baseInstant + Duration.FromHours(totalHours));
      var exclusions = new Interval[exclusionCount];

      for (var i = 0; i < exclusionCount; i++)
      {
         var cutIndex = exclusionCount - 1 - i;
         var start = baseInstant + Duration.FromHours((cutIndex * 2) + 1);
         exclusions[i] = new Interval(start, start + 1.Hours());
      }

      var remaining = IntervalAlgebra.Subtract(source, exclusions);
      var remainingDuration = IntervalAlgebra.TotalCoveredDuration(remaining);

      await Assert.That(remaining.Length).IsEqualTo(exclusionCount + 1);
      await Assert.That(remainingDuration).IsEqualTo(Duration.FromHours(exclusionCount + 1));
   }

   [Test]
   public async Task IntervalAlgebraHandlesUnboundedEmptyAndCoveringExclusions()
   {
      var t0 = Instant.FromUtc(2026, 1, 1, 0, 0, 0);
      var t1 = Instant.FromUtc(2026, 1, 1, 1, 0, 0);
      var t2 = Instant.FromUtc(2026, 1, 1, 2, 0, 0);

      var emptyOnly = IntervalAlgebra.Coalesce([new Interval(t0, t0), new Interval(t1, t1)]);
      await Assert.That(emptyOnly.Length).IsEqualTo(0);

      var withUnbounded = IntervalAlgebra.Coalesce([new Interval(t1, t2), Interval.Unbounded, new Interval(null, t0)]);
      await Assert.That(withUnbounded.Length).IsEqualTo(1);
      await Assert.That(withUnbounded[0]).IsEqualTo(Interval.Unbounded);

      await Assert.That(() => IntervalAlgebra.TotalCoveredDuration([Interval.Unbounded]))
         .ThrowsExactly<InvalidOperationException>();

      var splitUnbounded = IntervalAlgebra.Subtract(Interval.Unbounded, [new Interval(t0, t1)]);
      await Assert.That(splitUnbounded.Length).IsEqualTo(2);
      await Assert.That(splitUnbounded[0]).IsEqualTo(new Interval(null, t0));
      await Assert.That(splitUnbounded[1]).IsEqualTo(new Interval(t1, null));

      var wipedOut = IntervalAlgebra.Subtract(new Interval(t0, t2), [new Interval(null, t2)]);
      await Assert.That(wipedOut.Length).IsEqualTo(0);

      var emptySource = IntervalAlgebra.Subtract(new Interval(t0, t0), [new Interval(t0, t1)]);
      await Assert.That(emptySource.Length).IsEqualTo(0);

      var noExclusions = IntervalAlgebra.Subtract(new Interval(t0, t1), []);
      await Assert.That(noExclusions.Length).IsEqualTo(1);
      await Assert.That(noExclusions[0]).IsEqualTo(new Interval(t0, t1));

      var emptyExclusions = IntervalAlgebra.Subtract(new Interval(t0, t1), [new Interval(t0, t0)]);
      await Assert.That(emptyExclusions.Length).IsEqualTo(1);
      await Assert.That(emptyExclusions[0]).IsEqualTo(new Interval(t0, t1));
   }
}
