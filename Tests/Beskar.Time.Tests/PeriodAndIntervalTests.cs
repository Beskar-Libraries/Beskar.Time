using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.Intervals;

namespace Beskar.Time.Tests;

public sealed class PeriodAndIntervalTests
{
   [Test]
   public async Task PeriodBetweenComputesExactCalendarAndClockComponents()
   {
      var start = new LocalDate(2024, 1, 31);
      var end = new LocalDate(2026, 3, 15);
      var period = Period.Between(start, end, PeriodUnits.YearMonthDay);

      await Assert.That(period.Years).IsEqualTo(2);
      await Assert.That(period.Months).IsEqualTo(1);
      await Assert.That(period.Days).IsEqualTo(15);
      await Assert.That(start.Plus(period)).IsEqualTo(end);

      var dtStart = new LocalDateTime(2026, 5, 10, 14, 30, 0);
      var dtEnd = new LocalDateTime(2026, 5, 12, 11, 15, 30);
      var dtPeriod = Period.Between(dtStart, dtEnd, PeriodUnits.AllUnits);

      await Assert.That(dtPeriod.Days).IsEqualTo(1);
      await Assert.That(dtPeriod.Hours).IsEqualTo(20);
      await Assert.That(dtPeriod.Minutes).IsEqualTo(45);
      await Assert.That(dtPeriod.Seconds).IsEqualTo(30);
      await Assert.That(dtStart.Plus(dtPeriod)).IsEqualTo(dtEnd);
   }

   [Test]
   public async Task IntervalOperationsHandleBoundedUnboundedAndGaps()
   {
      var t0 = Instant.FromUtc(2026, 1, 1, 10, 0);
      var t1 = Instant.FromUtc(2026, 1, 1, 12, 0);
      var t2 = Instant.FromUtc(2026, 1, 1, 14, 0);
      var t3 = Instant.FromUtc(2026, 1, 1, 16, 0);

      var first = new Interval(t0, t1);
      var second = new Interval(t2, t3);
      var overlapping = new Interval(t0.PlusHours(1), t2.PlusHours(1));

      await Assert.That(first.Contains(t0)).IsTrue();
      await Assert.That(first.Contains(t1)).IsFalse();
      await Assert.That(first.Overlaps(second)).IsFalse();
      await Assert.That(first.Gap(second)).IsEqualTo(new Interval(t1, t2));

      await Assert.That(first.TryIntersect(overlapping, out var intersection)).IsTrue();
      await Assert.That(intersection).IsEqualTo(new Interval(t0.PlusHours(1), t1));

      await Assert.That(first.TryUnion(overlapping, out var union)).IsTrue();
      await Assert.That(union).IsEqualTo(new Interval(t0, t2.PlusHours(1)));

      var unbounded = new Interval(t1, null);
      await Assert.That(unbounded.Contains(Instant.MaxValue)).IsTrue();
      await Assert.That(unbounded.Contains(t0)).IsFalse();
   }

   [Test]
   public async Task DateIntervalEnumeratesAllDaysWithoutSkipping()
   {
      var interval = new DateInterval(new LocalDate(2024, 2, 27), new LocalDate(2024, 3, 2));
      var collected = new List<LocalDate>();

      foreach (var date in interval)
      {
         collected.Add(date);
      }

      await Assert.That(interval.Length).IsEqualTo(5);
      await Assert.That(collected.Count).IsEqualTo(5);
      await Assert.That(collected[2]).IsEqualTo(new LocalDate(2024, 2, 29));
      await Assert.That(collected[4]).IsEqualTo(new LocalDate(2024, 3, 2));
   }

   [Test]
   public async Task IntervalAlgebraCoalescesAndSubtractsBlackoutWindows()
   {
      var baseStart = Instant.FromUtc(2026, 6, 1, 8, 0);
      var fullDay = Interval.FromStartAndDuration(baseStart, 10.Hours());

      Interval[] rawBlackouts =
      [
         Interval.FromStartAndDuration(baseStart.PlusHours(5), 1.Hours()),
         Interval.FromStartAndDuration(baseStart.PlusHours(2), 90.Minutes()),
         Interval.FromStartAndDuration(baseStart.PlusHours(3), 1.Hours())
      ];

      var coalesced = IntervalAlgebra.Coalesce(rawBlackouts);
      await Assert.That(coalesced.Length).IsEqualTo(2);
      await Assert.That(coalesced[0].Duration).IsEqualTo(2.Hours());
      await Assert.That(coalesced[1].Duration).IsEqualTo(1.Hours());

      var remaining = IntervalAlgebra.Subtract(fullDay, rawBlackouts);
      await Assert.That(remaining.Length).IsEqualTo(3);
      await Assert.That(IntervalAlgebra.TotalCoveredDuration(remaining)).IsEqualTo(7.Hours());
   }
}
