using System.Globalization;
using System.Text.Json;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.Intervals;
using Beskar.Time.Serialization;

namespace Beskar.Time.Tests;

public sealed class ExhaustivePeriodAndIntervalTests
{
   [Test]
   public async Task PeriodHandlesZeroNetTimeCancellationMixedSignsNormalizationAndBetweenDirections()
   {
      var cancelingOnlyTime = new Period(seconds: 1, milliseconds: -1000);
      await Assert.That(cancelingOnlyTime.ToString("G", CultureInfo.InvariantCulture)).IsEqualTo("P0D");
      await Assert.That(Period.Parse(cancelingOnlyTime.ToString("G", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)).IsEqualTo(Period.Zero);

      var cancelingWithDate = new Period(days: 3, seconds: 1, milliseconds: -1000);
      await Assert.That(cancelingWithDate.ToString("G", CultureInfo.InvariantCulture)).IsEqualTo("P3D");
      await Assert.That(Period.Parse(cancelingWithDate.ToString("G", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)).IsEqualTo(Period.FromDays(3));

      var mixed = new Period(years: -1, months: 2, days: -5);
      var mixedStr = mixed.ToString("G", CultureInfo.InvariantCulture);
      await Assert.That(mixedStr).IsEqualTo("P-1Y2M-5D");
      await Assert.That(Period.Parse(mixedStr, CultureInfo.InvariantCulture)).IsEqualTo(mixed);

      var negFrac = Period.Parse("PT-0.5S", CultureInfo.InvariantCulture);
      await Assert.That(negFrac.Milliseconds).IsEqualTo(-500L);
      await Assert.That(negFrac.ToString("G", CultureInfo.InvariantCulture)).IsEqualTo("PT-0.5S");

      var overallNeg = Period.Parse("-P1Y2M3DT4H5M6.123456789S", CultureInfo.InvariantCulture);
      await Assert.That(overallNeg.Years).IsEqualTo(-1);
      await Assert.That(overallNeg.Months).IsEqualTo(-2);
      await Assert.That(overallNeg.Days).IsEqualTo(-3);
      await Assert.That(overallNeg.Hours).IsEqualTo(-4L);
      await Assert.That(overallNeg.Minutes).IsEqualTo(-5L);
      await Assert.That(overallNeg.Seconds).IsEqualTo(-6L);
      await Assert.That(overallNeg.Milliseconds).IsEqualTo(-123L);
      await Assert.That(overallNeg.Microseconds).IsEqualTo(-456L);
      await Assert.That(overallNeg.Nanoseconds).IsEqualTo(-789L);

      var unnormalized = new Period(days: 1, minutes: 90, seconds: 125, milliseconds: 1500);
      var normalized = unnormalized.NormalizeTime();
      await Assert.That(normalized.Days).IsEqualTo(1);
      await Assert.That(normalized.Hours).IsEqualTo(1L);
      await Assert.That(normalized.Minutes).IsEqualTo(32L);
      await Assert.That(normalized.Seconds).IsEqualTo(6L);
      await Assert.That(normalized.Milliseconds).IsEqualTo(500L);
      await Assert.That(unnormalized.ToDuration()).IsEqualTo(normalized.ToDuration());

      var builder = normalized.ToBuilder();
      builder.Weeks = 2;
      var rebuilt = builder.Build();
      await Assert.That(rebuilt.Weeks).IsEqualTo(2);
      await Assert.That((rebuilt - normalized)).IsEqualTo(Period.FromWeeks(2));

      await Assert.That(() => Period.FromMonths(1).ToDuration()).ThrowsExactly<InvalidOperationException>();

      var backDatePeriod = Period.Between(new LocalDate(2024, 3, 31), new LocalDate(2024, 2, 28), PeriodUnits.YearMonthDay);
      await Assert.That(new LocalDate(2024, 3, 31).Plus(backDatePeriod)).IsEqualTo(new LocalDate(2024, 2, 28));

      var backDtStart = new LocalDateTime(2026, 5, 12, 11, 15, 30);
      var backDtEnd = new LocalDateTime(2026, 5, 10, 14, 30, 0);
      var backDtPeriod = Period.Between(backDtStart, backDtEnd, PeriodUnits.AllUnits);
      await Assert.That(backDtStart.Plus(backDtPeriod)).IsEqualTo(backDtEnd);

      var weeksPeriod = Period.Between(new LocalDate(2026, 1, 1), new LocalDate(2026, 1, 18), PeriodUnits.Weeks | PeriodUnits.Days);
      await Assert.That(weeksPeriod.Weeks).IsEqualTo(2);
      await Assert.That(weeksPeriod.Days).IsEqualTo(3);

      string[] badPeriods = ["", "P", "PT", "P1DT", "P1Y1Y", "P1M2Y", "P1.5D", "PT1.5H", "PT1X", "1Y"];

      for (var i = 0; i < badPeriods.Length; i++)
      {
         await Assert.That(Period.TryParseResult(badPeriods[i].AsSpan()).Failed).IsTrue();
      }
   }

   [Test]
   public async Task IntervalParsesFormatsAndHandlesUnboundedAlgebraEdgeCases()
   {
      var t0 = Instant.FromUtc(2026, 1, 1, 0, 0, 0, 123, 456, 789);
      var t1 = Instant.FromUtc(2026, 1, 2, 0, 0, 0);

      Interval[] samples =
      [
         new Interval(t0, t1),
         new Interval(null, t1),
         new Interval(t0, null),
         Interval.Unbounded
      ];

      for (var i = 0; i < samples.Length; i++)
      {
         var text = samples[i].ToString("G", CultureInfo.InvariantCulture);
         var parsed = Interval.Parse(text, CultureInfo.InvariantCulture);
         await Assert.That(parsed).IsEqualTo(samples[i]);

         var utf8Parsed = RoundtripIntervalUtf8(samples[i]);
         await Assert.That(utf8Parsed).IsEqualTo(samples[i]);

         var fromStringJson = JsonSerializer.Deserialize($"\"{text}\"", TimeJsonSerializerContext.Default.Interval);
         await Assert.That(fromStringJson).IsEqualTo(samples[i]);
      }

      await Assert.That(Interval.TryParseResult("2026-01-02T00:00:00Z/2026-01-01T00:00:00Z".AsSpan()).Failed).IsTrue();
      await Assert.That(Interval.TryParseResult("not-an-interval".AsSpan()).Failed).IsTrue();
      await Assert.That(() => new Interval(t1, t0)).ThrowsExactly<ArgumentException>();
      await Assert.That(() => Interval.FromStartAndDuration(t0, Duration.FromSeconds(-1))).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => Interval.Unbounded.Duration).ThrowsExactly<InvalidOperationException>();

      var empty = new Interval(t0, t0);
      await Assert.That(empty.IsEmpty).IsTrue();
      await Assert.That(empty.Overlaps(new Interval(t0, t1))).IsFalse();

      var outer = new Interval(t0, t1.PlusHours(12));
      var inner = new Interval(t0.PlusHours(1), t1);
      await Assert.That(outer.Contains(inner)).IsTrue();
      await Assert.That(inner.Contains(outer)).IsFalse();

      var left = new Interval(t0, t0.PlusHours(2));
      var right = new Interval(t0.PlusHours(5), t0.PlusHours(7));
      await Assert.That(right.Gap(left)).IsEqualTo(new Interval(t0.PlusHours(2), t0.PlusHours(5)));
      await Assert.That(left.TryUnion(right, out _)).IsFalse();

      var subtractedUnbounded = IntervalAlgebra.Subtract(Interval.Unbounded, [new Interval(t0, t1)]);
      await Assert.That(subtractedUnbounded.Length).IsEqualTo(2);
      await Assert.That(subtractedUnbounded[0]).IsEqualTo(new Interval(null, t0));
      await Assert.That(subtractedUnbounded[1]).IsEqualTo(new Interval(t1, null));

      var fullySubtracted = IntervalAlgebra.Subtract(new Interval(t0, t1), [Interval.Unbounded]);
      await Assert.That(fullySubtracted.Length).IsEqualTo(0);

      await Assert.That(IntervalAlgebra.Coalesce([]).Length).IsEqualTo(0);
      await Assert.That(IntervalAlgebra.Coalesce([empty]).Length).IsEqualTo(0);
      await Assert.That(() => IntervalAlgebra.TotalCoveredDuration([Interval.Unbounded])).ThrowsExactly<InvalidOperationException>();
   }

   [Test]
   public async Task DateIntervalHandlesContainmentUnionIntersectionAndEnumeratorReset()
   {
      var a = new DateInterval(new LocalDate(2026, 3, 1), new LocalDate(2026, 3, 10));
      var adjacent = new DateInterval(new LocalDate(2026, 3, 11), new LocalDate(2026, 3, 15));
      var disjoint = new DateInterval(new LocalDate(2026, 3, 12), new LocalDate(2026, 3, 15));
      var inner = new DateInterval(new LocalDate(2026, 3, 3), new LocalDate(2026, 3, 5));

      await Assert.That(a.Contains(inner)).IsTrue();
      await Assert.That(a.Contains(new LocalDate(2026, 3, 10))).IsTrue();
      await Assert.That(a.Overlaps(adjacent)).IsFalse();
      await Assert.That(a.TryIntersect(adjacent, out _)).IsFalse();
      await Assert.That(a.TryIntersect(inner, out var inter)).IsTrue();
      await Assert.That(inter).IsEqualTo(inner);

      await Assert.That(a.TryUnion(adjacent, out var merged)).IsTrue();
      await Assert.That(merged).IsEqualTo(new DateInterval(new LocalDate(2026, 3, 1), new LocalDate(2026, 3, 15)));
      await Assert.That(a.TryUnion(disjoint, out _)).IsFalse();

      var enumerator = inner.GetEnumerator();
      await Assert.That(enumerator.MoveNext()).IsTrue();
      await Assert.That(enumerator.Current).IsEqualTo(new LocalDate(2026, 3, 3));
      enumerator.Reset();
      await Assert.That(enumerator.MoveNext()).IsTrue();
      await Assert.That(enumerator.Current).IsEqualTo(new LocalDate(2026, 3, 3));

      await Assert.That(() => new DateInterval(new LocalDate(2026, 3, 10), new LocalDate(2026, 3, 1))).ThrowsExactly<ArgumentException>();
      await Assert.That(DateInterval.TryParse("2026-03-10/2026-03-01", CultureInfo.InvariantCulture, out _)).IsFalse();
   }

   private static Interval RoundtripIntervalUtf8(Interval interval)
   {
      Span<byte> buf = stackalloc byte[100];

      if (!interval.TryFormat(buf, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new FormatException("Interval UTF-8 TryFormat failed.");
      }

      return Interval.Parse(buf[..written], CultureInfo.InvariantCulture);
   }
}
