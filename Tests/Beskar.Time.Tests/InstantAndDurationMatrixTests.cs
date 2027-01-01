using System.Globalization;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;

namespace Beskar.Time.Tests;

public sealed class InstantAndDurationMatrixTests
{
   [Test]
   [Arguments(0L, 1970, 1, 1, 0, 0, 0)]
   [Arguments(1L, 1970, 1, 1, 0, 0, 1)]
   [Arguments(-1L, 1969, 12, 31, 23, 59, 59)]
   [Arguments(-86400L, 1969, 12, 31, 0, 0, 0)]
   [Arguments(-86401L, 1969, 12, 30, 23, 59, 59)]
   [Arguments(86400L, 1970, 1, 2, 0, 0, 0)]
   [Arguments(946684800L, 2000, 1, 1, 0, 0, 0)]
   [Arguments(951782400L, 2000, 2, 29, 0, 0, 0)]
   [Arguments(2147483647L, 2038, 1, 19, 3, 14, 7)]
   [Arguments(2147483648L, 2038, 1, 19, 3, 14, 8)]
   [Arguments(4102444800L, 2100, 1, 1, 0, 0, 0)]
   [Arguments(-2208988800L, 1900, 1, 1, 0, 0, 0)]
   [Arguments(-62135596800L, 1, 1, 1, 0, 0, 0)]
   [Arguments(253402300799L, 9999, 12, 31, 23, 59, 59)]
   public async Task InstantUnixSecondsRoundTripAcrossHistoricalAndFutureDates(
      long unixSeconds,
      int year,
      int month,
      int day,
      int hour,
      int minute,
      int second)
   {
      var fromUnix = Instant.FromUnixTimeSeconds(unixSeconds);
      var fromUtc = Instant.FromUtc(year, month, day, hour, minute, second);

      await Assert.That(fromUnix).IsEqualTo(fromUtc);
      await Assert.That(fromUnix.ToUnixTimeSeconds()).IsEqualTo(unixSeconds);
      await Assert.That(fromUnix.ToUnixTimeMilliseconds()).IsEqualTo(unixSeconds * 1_000L);
      await Assert.That(fromUnix.ToUnixTimeMicroseconds()).IsEqualTo(unixSeconds * 1_000_000L);
      await Assert.That(fromUnix.ToUnixTimeTicks()).IsEqualTo(unixSeconds * 10_000_000L);
      await Assert.That(fromUnix.ToUnixTimeNanoseconds()).IsEqualTo((Int128)unixSeconds * 1_000_000_000L);
   }

   [Test]
   [Arguments(-1L, -1L, -1000L, -10000L, 1969, 12, 31, 23, 59, 59, 999)]
   [Arguments(-500L, -1L, -500000L, -5000000L, 1969, 12, 31, 23, 59, 59, 500)]
   [Arguments(-999L, -1L, -999000L, -9990000L, 1969, 12, 31, 23, 59, 59, 1)]
   [Arguments(-1000L, -1L, -1000000L, -10000000L, 1969, 12, 31, 23, 59, 59, 0)]
   [Arguments(-1001L, -2L, -1001000L, -10010000L, 1969, 12, 31, 23, 59, 58, 999)]
   [Arguments(0L, 0L, 0L, 0L, 1970, 1, 1, 0, 0, 0, 0)]
   [Arguments(1L, 0L, 1000L, 10000L, 1970, 1, 1, 0, 0, 0, 1)]
   [Arguments(999L, 0L, 999000L, 9990000L, 1970, 1, 1, 0, 0, 0, 999)]
   [Arguments(1000L, 1L, 1000000L, 10000000L, 1970, 1, 1, 0, 0, 1, 0)]
   [Arguments(1735689599999L, 1735689599L, 1735689599999000L, 17356895999990000L, 2024, 12, 31, 23, 59, 59, 999)]
   public async Task InstantUnixMillisecondsPreAndPostEpochFloorDivisionIsExact(
      long unixMs,
      long expectedSec,
      long expectedUs,
      long expectedTicks,
      int year,
      int month,
      int day,
      int hour,
      int minute,
      int second,
      int millisecond)
   {
      var instant = Instant.FromUnixTimeMilliseconds(unixMs);
      var expected = Instant.FromUtc(year, month, day, hour, minute, second, millisecond);

      await Assert.That(instant).IsEqualTo(expected);
      await Assert.That(instant.ToUnixTimeMilliseconds()).IsEqualTo(unixMs);
      await Assert.That(instant.ToUnixTimeSeconds()).IsEqualTo(expectedSec);
      await Assert.That(instant.ToUnixTimeMicroseconds()).IsEqualTo(expectedUs);
      await Assert.That(instant.ToUnixTimeTicks()).IsEqualTo(expectedTicks);
   }

   [Test]
   [Arguments(-1L, -1L, -1L, -1L)]
   [Arguments(-99L, -1L, -1L, -1L)]
   [Arguments(-100L, -1L, -1L, -1L)]
   [Arguments(-101L, -2L, -1L, -1L)]
   [Arguments(-1_000L, -10L, -1L, -1L)]
   [Arguments(-1_000_000L, -10_000L, -1_000L, -1L)]
   [Arguments(1L, 0L, 0L, 0L)]
   [Arguments(99L, 0L, 0L, 0L)]
   [Arguments(100L, 1L, 0L, 0L)]
   [Arguments(999L, 9L, 0L, 0L)]
   [Arguments(1_000L, 10L, 1L, 0L)]
   [Arguments(999_999_999L, 9_999_999L, 999_999L, 999L)]
   public async Task InstantNanosecondSubsecondFloorRoundingMatchesDownwardSemantics(
      long unixNanos,
      long expectedTicks,
      long expectedUs,
      long expectedMs)
   {
      var instant = Instant.FromUnixTimeNanoseconds(unixNanos);

      await Assert.That(instant.ToUnixTimeNanoseconds()).IsEqualTo((Int128)unixNanos);
      await Assert.That(instant.ToUnixTimeTicks()).IsEqualTo(expectedTicks);
      await Assert.That(instant.ToUnixTimeMicroseconds()).IsEqualTo(expectedUs);
      await Assert.That(instant.ToUnixTimeMilliseconds()).IsEqualTo(expectedMs);
   }

   [Test]
   [Arguments(-62135596801L)]
   [Arguments(253402300800L)]
   [Arguments(long.MinValue)]
   [Arguments(long.MaxValue)]
   public async Task InstantFromUnixTimeSecondsRejectsOutOfRangeValues(long seconds)
   {
      await Assert.That(() => Instant.FromUnixTimeSeconds(seconds)).ThrowsExactly<ArgumentOutOfRangeException>();
   }

   [Test]
   [Arguments(long.MinValue)]
   [Arguments(long.MaxValue)]
   [Arguments(-62135596800001L)]
   [Arguments(253402300800000L)]
   public async Task InstantFromUnixTimeMillisecondsRejectsOutOfRangeValues(long milliseconds)
   {
      await Assert.That(() => Instant.FromUnixTimeMilliseconds(milliseconds)).ThrowsExactly<ArgumentOutOfRangeException>();
   }

   [Test]
   [Arguments(long.MinValue)]
   [Arguments(long.MaxValue)]
   public async Task InstantFromUnixTimeMicrosecondsAndTicksRejectExtremes(long extreme)
   {
      await Assert.That(() => Instant.FromUnixTimeMicroseconds(extreme)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => Instant.FromUnixTimeTicks(extreme)).ThrowsExactly<ArgumentOutOfRangeException>();
   }

   [Test]
   [Arguments(0, 1, 1, 0, 0, 0, 0, 0, 0)]
   [Arguments(10000, 1, 1, 0, 0, 0, 0, 0, 0)]
   [Arguments(2026, 0, 1, 0, 0, 0, 0, 0, 0)]
   [Arguments(2026, 13, 1, 0, 0, 0, 0, 0, 0)]
   [Arguments(2025, 2, 29, 0, 0, 0, 0, 0, 0)]
   [Arguments(1900, 2, 29, 0, 0, 0, 0, 0, 0)]
   [Arguments(2026, 4, 31, 0, 0, 0, 0, 0, 0)]
   [Arguments(2026, 1, 1, 24, 0, 0, 0, 0, 0)]
   [Arguments(2026, 1, 1, 0, 60, 0, 0, 0, 0)]
   [Arguments(2026, 1, 1, 0, 0, 60, 0, 0, 0)]
   [Arguments(2026, 1, 1, 0, 0, 0, 1000, 0, 0)]
   [Arguments(2026, 1, 1, 0, 0, 0, 0, 1000, 0)]
   [Arguments(2026, 1, 1, 0, 0, 0, 0, 0, 1000)]
   [Arguments(2026, 1, 1, -1, 0, 0, 0, 0, 0)]
   public async Task InstantFromUtcRejectsInvalidComponents(
      int year,
      int month,
      int day,
      int hour,
      int minute,
      int second,
      int ms,
      int us,
      int ns)
   {
      await Assert.That(() => Instant.FromUtc(year, month, day, hour, minute, second, ms, us, ns))
         .ThrowsExactly<ArgumentOutOfRangeException>();
   }

   [Test]
   [Arguments(2026, 6, 15, 14, 17, 42, 500, 900L, 14, 15, 0, 14, 30, 0)]
   [Arguments(2026, 6, 15, 14, 15, 0, 0, 900L, 14, 15, 0, 14, 15, 0)]
   [Arguments(2026, 6, 15, 14, 0, 0, 1, 3600L, 14, 0, 0, 15, 0, 0)]
   [Arguments(2026, 6, 15, 14, 59, 59, 999, 3600L, 14, 0, 0, 15, 0, 0)]
   [Arguments(1969, 12, 31, 23, 59, 59, 500, 60L, 23, 59, 0, 0, 0, 0)]
   [Arguments(1969, 12, 31, 23, 17, 1, 0, 900L, 23, 15, 0, 23, 30, 0)]
   [Arguments(1970, 1, 1, 0, 0, 0, 0, 86400L, 0, 0, 0, 0, 0, 0)]
   [Arguments(2026, 6, 15, 0, 0, 1, 0, 5L, 0, 0, 0, 0, 0, 5)]
   public async Task InstantFloorToAndCeilingToAlignBucketsAcrossPreAndPostEpoch(
      int year,
      int month,
      int day,
      int hour,
      int minute,
      int second,
      int ms,
      long bucketSeconds,
      int floorHour,
      int floorMinute,
      int floorSecond,
      int ceilHour,
      int ceilMinute,
      int ceilSecond)
   {
      var instant = Instant.FromUtc(year, month, day, hour, minute, second, ms);
      var bucket = Duration.FromSeconds(bucketSeconds);
      var floored = instant.FloorTo(bucket);
      var ceiled = instant.CeilingTo(bucket);

      await Assert.That(floored.ToUtcTime().Hour).IsEqualTo(floorHour);
      await Assert.That(floored.ToUtcTime().Minute).IsEqualTo(floorMinute);
      await Assert.That(floored.ToUtcTime().Second).IsEqualTo(floorSecond);
      await Assert.That(floored <= instant).IsTrue();

      await Assert.That(ceiled.ToUtcTime().Hour).IsEqualTo(ceilHour);
      await Assert.That(ceiled.ToUtcTime().Minute).IsEqualTo(ceilMinute);
      await Assert.That(ceiled.ToUtcTime().Second).IsEqualTo(ceilSecond);
      await Assert.That(ceiled >= instant).IsTrue();
      await Assert.That(ceiled - floored <= bucket).IsTrue();
   }

   [Test]
   public async Task InstantFloorToAndCeilingToRejectNonPositiveBucketSizesAndOverflow()
   {
      var instant = Instant.FromUtc(2026, 1, 1, 12, 0, 0);

      await Assert.That(() => instant.FloorTo(Duration.Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => instant.FloorTo(Duration.FromSeconds(-1))).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => instant.CeilingTo(Duration.Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => instant.CeilingTo(Duration.FromSeconds(-5))).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => Instant.MaxValue.CeilingTo(1.Hours())).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(Instant.MinValue.FloorTo(1.Days())).IsEqualTo(Instant.MinValue);
   }

   [Test]
   public async Task InstantPlusMinusHelpersComparisonAndBclInteropAreConsistent()
   {
      var baseInstant = Instant.FromUtc(2026, 3, 15, 10, 20, 30, 400, 500, 600);

      await Assert.That(baseInstant.PlusSeconds(30)).IsEqualTo(Instant.FromUtc(2026, 3, 15, 10, 21, 0, 400, 500, 600));
      await Assert.That(baseInstant.PlusMilliseconds(600)).IsEqualTo(Instant.FromUtc(2026, 3, 15, 10, 20, 31, 0, 500, 600));
      await Assert.That(baseInstant.PlusMinutes(40)).IsEqualTo(Instant.FromUtc(2026, 3, 15, 11, 0, 30, 400, 500, 600));
      await Assert.That(baseInstant.PlusHours(14)).IsEqualTo(Instant.FromUtc(2026, 3, 16, 0, 20, 30, 400, 500, 600));
      await Assert.That(baseInstant.PlusDays(20)).IsEqualTo(Instant.FromUtc(2026, 4, 4, 10, 20, 30, 400, 500, 600));
      await Assert.That(baseInstant.PlusDays(-15)).IsEqualTo(Instant.FromUtc(2026, 2, 28, 10, 20, 30, 400, 500, 600));

      var other = baseInstant + 5.Seconds();
      await Assert.That(Instant.Min(baseInstant, other)).IsEqualTo(baseInstant);
      await Assert.That(Instant.Max(baseInstant, other)).IsEqualTo(other);
      await Assert.That(baseInstant < other).IsTrue();
      await Assert.That(baseInstant <= other).IsTrue();
      await Assert.That(other > baseInstant).IsTrue();
      await Assert.That(other >= baseInstant).IsTrue();
      await Assert.That(baseInstant.CompareTo(baseInstant)).IsEqualTo(0);
      await Assert.That(baseInstant.GetHashCode()).IsEqualTo(Instant.FromUnixTimeNanoseconds(baseInstant.ToUnixTimeNanoseconds()).GetHashCode());

      var dtUtc = new DateTime(2026, 3, 15, 10, 20, 30, DateTimeKind.Utc);
      await Assert.That(dtUtc.ToInstantUtc().ToDateTimeUtc()).IsEqualTo(dtUtc);
      await Assert.That(() => new DateTime(2026, 3, 15, 10, 20, 30, DateTimeKind.Unspecified).ToInstantUtc())
         .ThrowsExactly<ArgumentException>();
      await Assert.That(() => new DateTime(2026, 3, 15, 10, 20, 30, DateTimeKind.Local).ToInstantUtc())
         .ThrowsExactly<ArgumentException>();

      var dto = new DateTimeOffset(2026, 3, 15, 12, 20, 30, TimeSpan.FromHours(2));
      await Assert.That(dto.ToInstant()).IsEqualTo(Instant.FromUtc(2026, 3, 15, 10, 20, 30));
      await Assert.That(dto.ToInstant().ToDateTimeOffset()).IsEqualTo(new DateTimeOffset(2026, 3, 15, 10, 20, 30, TimeSpan.Zero));
   }

   [Test]
   public async Task InstantBoundaryMinMaxArithmeticHandlesFullSpanWithoutOverflow()
   {
      var fullSpan = Instant.MaxValue - Instant.MinValue;
      await Assert.That(Instant.MinValue + fullSpan).IsEqualTo(Instant.MaxValue);
      await Assert.That(Instant.MaxValue - fullSpan).IsEqualTo(Instant.MinValue);
      await Assert.That(Instant.MinValue - Instant.MaxValue).IsEqualTo(-fullSpan);

      await Assert.That(Instant.MaxValue.TryPlus(Duration.Zero).HasValue).IsTrue();
      await Assert.That(Instant.MinValue.TryMinus(Duration.Zero).HasValue).IsTrue();
      await Assert.That(Instant.MaxValue.TryPlus(Duration.Epsilon).Failed).IsTrue();
      await Assert.That(Instant.MinValue.TryMinus(Duration.Epsilon).Failed).IsTrue();
      await Assert.That(() => Instant.MaxValue + Duration.Epsilon).ThrowsExactly<OverflowException>();
      await Assert.That(() => Instant.MinValue - Duration.Epsilon).ThrowsExactly<OverflowException>();
      await Assert.That(Instant.MaxValue.TryWithOffset(UtcOffset.FromHours(2)).Failed).IsTrue();
      await Assert.That(Instant.MinValue.TryWithOffset(UtcOffset.FromHours(-2)).Failed).IsTrue();
   }

   [Test]
   [Arguments(0L, 0, 0, 0, 0, 0)]
   [Arguments(1L, 0, 0, 0, 0, 1)]
   [Arguments(-1L, 0, 0, 0, 0, -1)]
   [Arguments(999_999_999L, 0, 0, 0, 0, 999_999_999)]
   [Arguments(-999_999_999L, 0, 0, 0, 0, -999_999_999)]
   [Arguments(1_000_000_000L, 0, 0, 0, 1, 0)]
   [Arguments(-1_000_000_000L, 0, 0, 0, -1, 0)]
   [Arguments(3_661_000_000_001L, 0, 1, 1, 1, 1)]
   [Arguments(-3_661_000_000_001L, 0, -1, -1, -1, -1)]
   [Arguments(90_061_500_000_000L, 1, 1, 1, 1, 500_000_000)]
   [Arguments(-90_061_500_000_000L, -1, -1, -1, -1, -500_000_000)]
   [Arguments(86_400_000_000_000L, 1, 0, 0, 0, 0)]
   [Arguments(-86_400_000_000_000L, -1, 0, 0, 0, 0)]
   public async Task DurationComponentDecompositionIsSymmetricAcrossSignBoundaries(
      long totalNanos,
      int expectedDays,
      int expectedHours,
      int expectedMinutes,
      int expectedSeconds,
      int expectedSubsecondNanos)
   {
      var duration = Duration.FromNanoseconds(totalNanos);

      await Assert.That(duration.Days).IsEqualTo(expectedDays);
      await Assert.That(duration.Hours).IsEqualTo(expectedHours);
      await Assert.That(duration.Minutes).IsEqualTo(expectedMinutes);
      await Assert.That(duration.Seconds).IsEqualTo(expectedSeconds);
      await Assert.That(duration.SubsecondNanoseconds).IsEqualTo(expectedSubsecondNanos);
      await Assert.That(duration.TotalNanoseconds).IsEqualTo((Int128)totalNanos);
      await Assert.That(duration.IsZero).IsEqualTo(totalNanos == 0);
      await Assert.That(duration.IsPositive).IsEqualTo(totalNanos > 0);
      await Assert.That(duration.IsNegative).IsEqualTo(totalNanos < 0);
   }

   [Test]
   [Arguments(0, 0, 0)]
   [Arguments(5, 10, 15)]
   [Arguments(-5, 10, 5)]
   [Arguments(5, -10, -5)]
   [Arguments(-5, -10, -15)]
   [Arguments(86400, -1, 86399)]
   [Arguments(-86400, 1, -86399)]
   public async Task DurationAdditionAndSubtractionMatchExactSeconds(int leftSec, int rightSec, int expectedSumSec)
   {
      var left = Duration.FromSeconds(leftSec);
      var right = Duration.FromSeconds(rightSec);

      await Assert.That(left + right).IsEqualTo(Duration.FromSeconds(expectedSumSec));
      await Assert.That(left + right - right).IsEqualTo(left);
      await Assert.That(left.TryAdd(right).HasValue).IsTrue();
      await Assert.That(left.TrySubtract(right).HasValue).IsTrue();
   }

   [Test]
   [Arguments(100L, 3L, 300L, 33L)]
   [Arguments(-100L, 3L, -300L, -33L)]
   [Arguments(100L, -3L, -300L, -33L)]
   [Arguments(-100L, -3L, 300L, 33L)]
   [Arguments(0L, 999L, 0L, 0L)]
   [Arguments(1_000_000_000L, 1_000L, 1_000_000_000_000L, 1_000_000L)]
   public async Task DurationMultiplicationAndDivisionPreserveSignAndPrecision(
      long baseNanos,
      long factor,
      long expectedProductNanos,
      long expectedQuotientNanos)
   {
      var d = Duration.FromNanoseconds(baseNanos);

      await Assert.That(d * factor).IsEqualTo(Duration.FromNanoseconds(expectedProductNanos));
      await Assert.That(factor * d).IsEqualTo(Duration.FromNanoseconds(expectedProductNanos));
      await Assert.That(d / factor).IsEqualTo(Duration.FromNanoseconds(expectedQuotientNanos));
   }

   [Test]
   public async Task DurationEdgeBoundariesNumericExtensionsAndTimeSpanInteropHold()
   {
      await Assert.That(2.Weeks()).IsEqualTo(Duration.FromDays(14));
      await Assert.That(3.Days()).IsEqualTo(Duration.FromHours(72));
      await Assert.That(4.Hours()).IsEqualTo(Duration.FromMinutes(240));
      await Assert.That(5.Minutes()).IsEqualTo(Duration.FromSeconds(300));
      await Assert.That(6.Seconds()).IsEqualTo(Duration.FromMilliseconds(6000));
      await Assert.That(7.Milliseconds()).IsEqualTo(Duration.FromMicroseconds(7000));
      await Assert.That(8.Microseconds()).IsEqualTo(Duration.FromNanoseconds(8000));
      await Assert.That(9.Nanoseconds()).IsEqualTo(Duration.FromNanoseconds(9));

      await Assert.That(4L.Hours()).IsEqualTo(Duration.FromHours(4));
      await Assert.That(5L.Minutes()).IsEqualTo(Duration.FromMinutes(5));
      await Assert.That(6L.Seconds()).IsEqualTo(Duration.FromSeconds(6));
      await Assert.That(7L.Milliseconds()).IsEqualTo(Duration.FromMilliseconds(7));
      await Assert.That(8L.Microseconds()).IsEqualTo(Duration.FromMicroseconds(8));
      await Assert.That(9L.Nanoseconds()).IsEqualTo(Duration.FromNanoseconds(9));

      var ts = new TimeSpan(2, 3, 4, 5, 678);
      await Assert.That(ts.ToDuration().ToTimeSpan()).IsEqualTo(ts);
      await Assert.That(Duration.FromTimeSpan(TimeSpan.MinValue).ToTimeSpan()).IsEqualTo(TimeSpan.MinValue);
      await Assert.That(Duration.FromTimeSpan(TimeSpan.MaxValue).ToTimeSpan()).IsEqualTo(TimeSpan.MaxValue);
      await Assert.That(() => Duration.MaxValue.ToTimeSpan()).ThrowsExactly<OverflowException>();
      await Assert.That(() => Duration.MinValue.ToTimeSpan()).ThrowsExactly<OverflowException>();

      await Assert.That(Duration.MinValue.TryAbs().Failed).IsTrue();
      await Assert.That(() => Duration.MinValue.Abs()).ThrowsExactly<OverflowException>();
      await Assert.That(Duration.MaxValue.TryAdd(Duration.Epsilon).Failed).IsTrue();
      await Assert.That(Duration.MinValue.TrySubtract(Duration.Epsilon).Failed).IsTrue();
      await Assert.That(Duration.MaxValue.TryMultiply(2).Failed).IsTrue();
      await Assert.That(Duration.MinValue.TryDivide(-1).Failed).IsTrue();
      await Assert.That(Duration.MinValue.TryDivide(0).Error.Code).IsEqualTo(TimeErrorCode.DivisionByZero);
      await Assert.That(() => Duration.FromDays(1) / 0).ThrowsExactly<DivideByZeroException>();
      await Assert.That(() => Duration.FromWeeks(int.MaxValue)).ThrowsExactly<OverflowException>();
      await Assert.That(() => Duration.FromHours(long.MaxValue)).ThrowsExactly<OverflowException>();
      await Assert.That(() => Duration.FromMinutes(long.MaxValue)).ThrowsExactly<OverflowException>();
      await Assert.That(() => Duration.FromSeconds(long.MaxValue)).ThrowsExactly<OverflowException>();
      await Assert.That(Duration.TryFromNanoseconds(Int128.MaxValue).Failed).IsTrue();
      await Assert.That(Duration.TryFromNanoseconds(Int128.MinValue).Failed).IsTrue();

      var neg = -Duration.FromHours(2);
      await Assert.That(+neg).IsEqualTo(neg);
      await Assert.That(neg.Abs()).IsEqualTo(Duration.FromHours(2));
      await Assert.That(Duration.Min(neg, Duration.Zero)).IsEqualTo(neg);
      await Assert.That(Duration.Max(neg, Duration.Zero)).IsEqualTo(Duration.Zero);
   }

   [Test]
   [Arguments(0L, 10_000_000L, 1L)]
   [Arguments(5_000_000L, 25_000_000L, 2L)]
   [Arguments(100_000_000L, 100_000_000L, 0L)]
   [Arguments(20_000_000L, 10_000_000L, -1L)]
   public async Task MonotonicTimestampElapsedAndComparisonHold(long startRaw, long endRaw, long expectedSeconds)
   {
      var clock = new Clocks.FakeClock(Instant.UnixEpoch);
      var start = new MonotonicTimestamp(startRaw);
      var end = new MonotonicTimestamp(endRaw);

      var elapsed = start.GetElapsedDuration(end, clock);
      await Assert.That(elapsed).IsEqualTo(Duration.FromSeconds(expectedSeconds));
      await Assert.That(start.CompareTo(end)).IsEqualTo(startRaw.CompareTo(endRaw));
      await Assert.That(start < end).IsEqualTo(startRaw < endRaw);
      await Assert.That(start <= end).IsEqualTo(startRaw <= endRaw);
      await Assert.That(start > end).IsEqualTo(startRaw > endRaw);
      await Assert.That(start >= end).IsEqualTo(startRaw >= endRaw);
   }

   [Test]
   [Arguments(0L, 10L, 0L, 0L)]
   [Arguments(10L, 10L, 1L, 0L)]
   [Arguments(11L, 10L, 1L, 1L)]
   [Arguments(-1L, 10L, -1L, 9L)]
   [Arguments(-10L, 10L, -1L, 0L)]
   [Arguments(-11L, 10L, -2L, 9L)]
   [Arguments(-86400001L, 86400000L, -2L, 86399999L)]
   public async Task IsoCalendarMathFloorDivRemIsExactForLongAndInt128(
      long dividend,
      long divisor,
      long expectedQuotient,
      long expectedRemainder)
   {
      var q64 = IsoCalendarMath.FloorDivRem(dividend, divisor, out var r64);
      var q128 = IsoCalendarMath.FloorDivRem((Int128)dividend, divisor, out var r128);

      await Assert.That(q64).IsEqualTo(expectedQuotient);
      await Assert.That(r64).IsEqualTo(expectedRemainder);
      await Assert.That(q128).IsEqualTo((Int128)expectedQuotient);
      await Assert.That(r128).IsEqualTo(expectedRemainder);
   }
}
