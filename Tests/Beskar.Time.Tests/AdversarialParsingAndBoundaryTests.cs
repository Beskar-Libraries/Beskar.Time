using System.Globalization;
using System.Text;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Formatting;

namespace Beskar.Time.Tests;

public sealed class AdversarialParsingAndBoundaryTests
{
   [Test]
   public async Task InstantAndOffsetDateTimeHandleBoundaryValuesFractionalScalingAndRejectMalformedWireInputs()
   {
      await Assert.That(Instant.Parse("0001-01-01T00:00:00Z", CultureInfo.InvariantCulture)).IsEqualTo(Instant.MinValue);
      await Assert.That(Instant.Parse("9999-12-31T23:59:59.999999999Z", CultureInfo.InvariantCulture)).IsEqualTo(Instant.MaxValue);
      await Assert.That(Instant.Parse("2026-06-15t12:30:00z", CultureInfo.InvariantCulture)).IsEqualTo(Instant.FromUtc(2026, 6, 15, 12, 30, 0));
      await Assert.That(Instant.Parse("2026-06-15 12:30:00+02:00", CultureInfo.InvariantCulture)).IsEqualTo(Instant.FromUtc(2026, 6, 15, 10, 30, 0));
      await Assert.That(Instant.Parse("2026-06-15T12:30:00,5Z", CultureInfo.InvariantCulture)).IsEqualTo(Instant.FromUtc(2026, 6, 15, 12, 30, 0, 500));
      await Assert.That(Instant.Parse("2026-06-15T12:30:00.1Z", CultureInfo.InvariantCulture)).IsEqualTo(Instant.FromUtc(2026, 6, 15, 12, 30, 0, 100));
      await Assert.That(Instant.Parse("2026-06-15T12:30:00.01Z", CultureInfo.InvariantCulture)).IsEqualTo(Instant.FromUtc(2026, 6, 15, 12, 30, 0, 10));
      await Assert.That(Instant.Parse("2026-06-15T12:30:00.001Z", CultureInfo.InvariantCulture)).IsEqualTo(Instant.FromUtc(2026, 6, 15, 12, 30, 0, 1));
      await Assert.That(Instant.Parse("2026-06-15T12:30:00.000000001Z", CultureInfo.InvariantCulture)).IsEqualTo(Instant.FromUtc(2026, 6, 15, 12, 30, 0, 0, 0, 1));
      await Assert.That(Instant.Parse("2000-02-29T00:00:00Z", CultureInfo.InvariantCulture)).IsEqualTo(Instant.FromUtc(2000, 2, 29, 0, 0, 0));
      await Assert.That(Instant.Parse("2026-06-15T12:30:00-00:00", CultureInfo.InvariantCulture)).IsEqualTo(Instant.FromUtc(2026, 6, 15, 12, 30, 0));

      string[] malformedInstants =
      [
         "",
         " ",
         " 2026-06-15T12:30:00Z",
         "2026-06-15T12:30:00Z ",
         "2026-06-15T12:30:00Zextra",
         "2026-06-15T12:30:00",
         "2026-06-15T12:30:00.Z",
         "2026-06-15T12:30:00.0000000001Z",
         "2026-06-15T23:59:60Z",
         "2026-06-15T24:00:00Z",
         "0000-01-01T00:00:00Z",
         "1900-02-29T00:00:00Z",
         "2100-02-29T00:00:00Z",
         "2026-02-29T00:00:00Z",
         "2026-06-15T12:30:00+18:01",
         "2026-06-15T12:30:00-18:00:01",
         "2026-06-15T12:30:00+00:60",
         "2026-06-15T12:30:00+00:00:60",
         "٢٠٢٦-06-15T12:30:00Z"
      ];

      for (var i = 0; i < malformedInstants.Length; i++)
      {
         await Assert.That(Instant.TryParseResult(malformedInstants[i].AsSpan()).Failed).IsTrue();
      }

      var validMinNegOffset = OffsetDateTime.Parse("0001-01-01T00:00:00-18:00", CultureInfo.InvariantCulture);
      await Assert.That(validMinNegOffset.ToInstant()).IsEqualTo(Instant.FromUtc(1, 1, 1, 18, 0, 0));

      var underflowPosOffset = OffsetDateTime.Parse("0001-01-01T17:59:59+18:00", CultureInfo.InvariantCulture);
      await Assert.That(underflowPosOffset.TryToInstant().Failed).IsTrue();

      var validMaxPosOffset = OffsetDateTime.Parse("9999-12-31T23:59:59+18:00", CultureInfo.InvariantCulture);
      await Assert.That(validMaxPosOffset.ToInstant()).IsEqualTo(Instant.FromUtc(9999, 12, 31, 5, 59, 59));

      var overflowNegOffset = OffsetDateTime.Parse("9999-12-31T06:00:00-18:00", CultureInfo.InvariantCulture);
      await Assert.That(overflowNegOffset.TryToInstant().Failed).IsTrue();

      var oversizedUtf8 = Encoding.ASCII.GetBytes(new string('0', 80));
      await Assert.That(Instant.TryParse(oversizedUtf8, CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(Instant.TryParse([0xC3, 0xA9], CultureInfo.InvariantCulture, out _)).IsFalse();
   }

   [Test]
   public async Task DurationAndPeriodHandleExtremeOverflowsNegativeSubsecondsAndMalformedInputs()
   {
      await Assert.That(Duration.MaxValue.TryAdd(Duration.Epsilon).Failed).IsTrue();
      await Assert.That(Duration.MinValue.TrySubtract(Duration.Epsilon).Failed).IsTrue();
      await Assert.That(Duration.MaxValue.TryMultiply(2).Failed).IsTrue();
      await Assert.That(Duration.MinValue.TryMultiply(-1).Failed).IsTrue();
      await Assert.That(Duration.MinValue.TryDivide(-1).Failed).IsTrue();
      await Assert.That(() => Duration.FromSeconds(long.MaxValue)).ThrowsExactly<OverflowException>();
      await Assert.That(() => Duration.FromMinutes(long.MaxValue)).ThrowsExactly<OverflowException>();
      await Assert.That(() => Duration.FromHours(long.MaxValue)).ThrowsExactly<OverflowException>();

      var negOneNano = Duration.FromNanoseconds(-1L);
      await Assert.That(negOneNano.ToString("G", CultureInfo.InvariantCulture)).IsEqualTo("-PT0.000000001S");
      await Assert.That(Duration.Parse("-PT0.000000001S", CultureInfo.InvariantCulture)).IsEqualTo(negOneNano);
      await Assert.That(Duration.Parse("-PT0S", CultureInfo.InvariantCulture)).IsEqualTo(Duration.Zero);
      await Assert.That(Duration.Parse("+PT1H30M", CultureInfo.InvariantCulture)).IsEqualTo(Duration.FromMinutes(90));
      await Assert.That(Duration.Parse("P0DT0H0M0.000000000S", CultureInfo.InvariantCulture)).IsEqualTo(Duration.Zero);

      var minTicksDuration = Duration.FromTicks(long.MinValue);
      await Assert.That(minTicksDuration.TotalTicks).IsEqualTo(long.MinValue);

      await Assert.That(Period.Parse("+P1Y", CultureInfo.InvariantCulture)).IsEqualTo(Period.FromYears(1));
      await Assert.That(Period.Parse("-P0D", CultureInfo.InvariantCulture)).IsEqualTo(Period.Zero);
      await Assert.That(Period.Parse("P0Y0M0DT0H0M0S", CultureInfo.InvariantCulture)).IsEqualTo(Period.Zero);
      await Assert.That(Period.Parse("PT-1S", CultureInfo.InvariantCulture) + Period.Parse("PT1S", CultureInfo.InvariantCulture)).IsEqualTo(Period.Zero);
      await Assert.That(Period.TryParseResult("PT9999999999999999999999S".AsSpan()).Error.Code).IsEqualTo(TimeErrorCode.Overflow);
      await Assert.That(Period.TryParseResult("P9999999999D".AsSpan()).Error.Code).IsEqualTo(TimeErrorCode.Overflow);
      await Assert.That(() => -new Period(days: int.MinValue)).ThrowsExactly<OverflowException>();
   }

   [Test]
   public async Task Rfc9557AndHttpDateFormatsRejectAdversarialPayloadsAndHandleDstBothSides()
   {
      var fallFirst = ZonedDateTimeFormat.TryParseResult("2026-10-25T02:30:00+02:00[Europe/Berlin]".AsSpan());
      var fallSecond = ZonedDateTimeFormat.TryParseResult("2026-10-25T02:30:00+01:00[Europe/Berlin]".AsSpan());

      await Assert.That(fallFirst.HasValue).IsTrue();
      await Assert.That(fallSecond.HasValue).IsTrue();
      await Assert.That(fallSecond.Success - fallFirst.Success).IsEqualTo(Duration.FromHours(1));

      var skippedAsWinter = ZonedDateTimeFormat.TryParseResult("2026-03-29T02:30:00+01:00[Europe/Berlin]".AsSpan());
      var skippedAsSummer = ZonedDateTimeFormat.TryParseResult("2026-03-29T02:30:00+02:00[Europe/Berlin]".AsSpan());
      await Assert.That(skippedAsWinter.Failed).IsTrue();
      await Assert.That(skippedAsWinter.Error.Code).IsEqualTo(TimeErrorCode.ZoneMismatch);
      await Assert.That(skippedAsSummer.Failed).IsTrue();
      await Assert.That(skippedAsSummer.Error.Code).IsEqualTo(TimeErrorCode.ZoneMismatch);

      var fixedMatch = ZonedDateTimeFormat.TryParseResult("2026-06-15T12:00:00+05:30[UTC+05:30]".AsSpan());
      var fixedMismatch = ZonedDateTimeFormat.TryParseResult("2026-06-15T12:00:00+05:00[UTC+05:30]".AsSpan());
      await Assert.That(fixedMatch.HasValue).IsTrue();
      await Assert.That(fixedMismatch.Failed).IsTrue();
      await Assert.That(fixedMismatch.Error.Code).IsEqualTo(TimeErrorCode.ZoneMismatch);

      string[] malformedRfc9557 =
      [
         "",
         "2026-06-15T12:00:00Z",
         "2026-06-15T12:00:00Z[UTC]extra",
         "2026-06-15T12:00:00Z[[UTC]]",
         "2026-06-15T12:00:00Z[UTC",
         "2026-06-15T12:00:00Z[Europe/../UTC]",
         $"2026-06-15T12:00:00Z[{new string('A', 200)}]"
      ];

      for (var i = 0; i < malformedRfc9557.Length; i++)
      {
         await Assert.That(ZonedDateTimeFormat.TryParseResult(malformedRfc9557[i].AsSpan()).Failed).IsTrue();
      }

      await Assert.That(HttpDateFormat.TryParse("Thu, 29 Feb 2024 12:00:00 GMT".AsSpan(), out var leapHttp)).IsTrue();
      await Assert.That(leapHttp).IsEqualTo(Instant.FromUtc(2024, 2, 29, 12, 0, 0));

      string[] badHttpDates =
      [
         "Sat, 29 Feb 2025 12:00:00 GMT",
         "thu, 29 Feb 2024 12:00:00 GMT",
         "Thu, 29 Feb 2024 12:00:00 gmt",
         "Thu, 29 Feb 2024 24:00:00 GMT",
         "Thu, 29 Feb 2024 23:59:60 GMT",
         "Thu, 00 Feb 2024 12:00:00 GMT",
         "Thu, 29 Feb 0000 12:00:00 GMT"
      ];

      for (var i = 0; i < badHttpDates.Length; i++)
      {
         await Assert.That(HttpDateFormat.TryParse(badHttpDates[i].AsSpan(), out _)).IsFalse();
      }
   }
}
