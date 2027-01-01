using System.Globalization;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Exceptions;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Tests;

public sealed class OffsetAndZonedDateTimeMatrixTests
{
   [Test]
   [Arguments(0, 0, 0, "+00:00")]
   [Arguments(1, 0, 3600, "+01:00")]
   [Arguments(-5, 0, -18000, "-05:00")]
   [Arguments(5, 30, 19800, "+05:30")]
   [Arguments(5, 45, 20700, "+05:45")]
   [Arguments(8, 45, 31500, "+08:45")]
   [Arguments(12, 45, 45900, "+12:45")]
   [Arguments(-3, -30, -12600, "-03:30")]
   [Arguments(-9, -30, -34200, "-09:30")]
   [Arguments(14, 0, 50400, "+14:00")]
   [Arguments(18, 0, 64800, "+18:00")]
   [Arguments(-18, 0, -64800, "-18:00")]
   public async Task UtcOffsetFactoriesFormattingAndNegationAreExact(
      int hours,
      int minutes,
      int expectedTotalSeconds,
      string expectedFormatted)
   {
      var offset = UtcOffset.FromHoursAndMinutes(hours, minutes);

      await Assert.That(offset.TotalSeconds).IsEqualTo(expectedTotalSeconds);
      await Assert.That(offset.Hours).IsEqualTo(hours);
      await Assert.That(offset.Minutes).IsEqualTo(minutes);
      await Assert.That(offset.Seconds).IsEqualTo(0);
      await Assert.That(offset.ToString("G", CultureInfo.InvariantCulture)).IsEqualTo(expectedFormatted);
      await Assert.That((-offset).TotalSeconds).IsEqualTo(-expectedTotalSeconds);
      await Assert.That(+offset).IsEqualTo(offset);
      await Assert.That(offset.ToTimeSpan().ToUtcOffset()).IsEqualTo(offset);
      await Assert.That(offset.ToDuration()).IsEqualTo(Duration.FromSeconds(expectedTotalSeconds));
      await Assert.That(UtcOffset.Parse(expectedFormatted, CultureInfo.InvariantCulture)).IsEqualTo(offset);
   }

   [Test]
   [Arguments(64801)]
   [Arguments(-64801)]
   [Arguments(int.MaxValue)]
   [Arguments(int.MinValue)]
   public async Task UtcOffsetRejectsSecondsBeyondEighteenHours(int totalSeconds)
   {
      await Assert.That(UtcOffset.TryFromSeconds(totalSeconds).Failed).IsTrue();
      await Assert.That(() => UtcOffset.FromSeconds(totalSeconds)).ThrowsExactly<ArgumentOutOfRangeException>();
   }

   [Test]
   [Arguments(1, -30)]
   [Arguments(-1, 30)]
   [Arguments(0, 60)]
   [Arguments(0, -60)]
   [Arguments(18, 1)]
   [Arguments(-18, -1)]
   public async Task UtcOffsetFromHoursAndMinutesRejectsMixedSignsAndOverflow(int hours, int minutes)
   {
      await Assert.That(() => UtcOffset.FromHoursAndMinutes(hours, minutes)).Throws<ArgumentException>();
   }

   [Test]
   public async Task UtcOffsetArithmeticAndSubSecondTimeSpanRejectionWork()
   {
      var plus2 = UtcOffset.FromHours(2);
      var plus3 = UtcOffset.FromHours(3);

      await Assert.That(plus2 + plus3).IsEqualTo(UtcOffset.FromHours(5));
      await Assert.That(plus2 - plus3).IsEqualTo(UtcOffset.FromHours(-1));
      await Assert.That(plus2 < plus3).IsTrue();
      await Assert.That(plus2 <= plus3).IsTrue();
      await Assert.That(plus3 > plus2).IsTrue();
      await Assert.That(plus3 >= plus2).IsTrue();
      await Assert.That(() => UtcOffset.MaxValue + UtcOffset.FromSeconds(1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => UtcOffset.MinValue - UtcOffset.FromSeconds(1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => UtcOffset.FromTimeSpan(TimeSpan.FromMilliseconds(500))).ThrowsExactly<ArgumentException>();
   }

   [Test]
   [Arguments(0, 2, 12, 0, 14, 0)]
   [Arguments(2, -5, 14, 0, 7, 0)]
   [Arguments(-5, 9, 20, 0, 10, 0)]
   [Arguments(5, -4, 3, 30, 18, 30)]
   public async Task OffsetDateTimeWithOffsetPreservesInstantAcrossDateRollovers(
      int fromOffsetHours,
      int toOffsetHours,
      int startHour,
      int startMinute,
      int expectedHour,
      int expectedMinute)
   {
      var original = new OffsetDateTime(
         new LocalDate(2026, 6, 15),
         new LocalTime(startHour, startMinute),
         UtcOffset.FromHours(fromOffsetHours));

      var converted = original.WithOffset(UtcOffset.FromHours(toOffsetHours));

      await Assert.That(converted.ToInstant()).IsEqualTo(original.ToInstant());
      await Assert.That(converted.Hour).IsEqualTo(expectedHour);
      await Assert.That(converted.Minute).IsEqualTo(expectedMinute);
      await Assert.That(OffsetDateTime.InstantComparer.Equals(original, converted)).IsTrue();
      await Assert.That(OffsetDateTime.InstantComparer.Compare(original, converted)).IsEqualTo(0);
      await Assert.That(OffsetDateTime.InstantComparer.GetHashCode(original))
         .IsEqualTo(OffsetDateTime.InstantComparer.GetHashCode(converted));
      await Assert.That(original.Equals(converted)).IsFalse();
      await Assert.That(original - converted).IsEqualTo(Duration.Zero);
   }

   [Test]
   public async Task OffsetDateTimeOffsetDateAndOffsetTimeComposeAndRoundTrip()
   {
      var offset = UtcOffset.FromHoursAndMinutes(5, 30);
      var offsetDate = new LocalDate(2026, 8, 15).WithOffset(offset);
      var offsetTime = new LocalTime(14, 45, 12, 345).WithOffset(offset);

      var odtFromDate = offsetDate.At(offsetTime.TimeOfDay);
      var odtFromTime = offsetTime.On(offsetDate.Date);

      await Assert.That(odtFromDate).IsEqualTo(odtFromTime);
      await Assert.That(odtFromDate.ToDateTimeOffset().ToOffsetDateTime()).IsEqualTo(
         new OffsetDateTime(new LocalDate(2026, 8, 15), new LocalTime(14, 45, 12, 345), offset));

      var fixedZdt = odtFromDate.InFixedZone();
      await Assert.That(fixedZdt.Offset).IsEqualTo(offset);
      await Assert.That(fixedZdt.ToInstant()).IsEqualTo(odtFromDate.ToInstant());
      await Assert.That(fixedZdt.Zone.IsFixed).IsTrue();
      await Assert.That(odtFromDate + 30.Minutes()).IsEqualTo(new OffsetDateTime(new LocalDate(2026, 8, 15), new LocalTime(15, 15, 12, 345), offset));
      await Assert.That(odtFromDate - 30.Minutes()).IsEqualTo(new OffsetDateTime(new LocalDate(2026, 8, 15), new LocalTime(14, 15, 12, 345), offset));
   }

   [Test]
   [Arguments(TransitionResolveMode.Lenient, 3, 0, 2)]
   [Arguments(TransitionResolveMode.ShiftForward, 3, 30, 2)]
   [Arguments(TransitionResolveMode.ReturnEndOfIntervalBefore, 1, 59, 1)]
   public async Task ZoneLocalMappingResolvesSpringForwardGapAcrossPermissiveModes(
      TransitionResolveMode mode,
      int expectedHour,
      int expectedMinute,
      int expectedOffsetHours)
   {
      var zone = CreateDeterministicBerlinRuleZone();
      var gapLocal = new LocalDateTime(2026, 3, 29, 2, 30, 0);
      var mapping = zone.MapLocal(gapLocal);

      await Assert.That(mapping.Kind).IsEqualTo(LocalMappingKind.Skipped);
      await Assert.That(mapping.Count).IsEqualTo(0);

      var resolved = mapping.Resolve(mode);
      var tryResolved = mapping.TryResolve(mode);

      await Assert.That(tryResolved.HasValue).IsTrue();
      await Assert.That(tryResolved.Success).IsEqualTo(resolved);
      await Assert.That(resolved.Hour).IsEqualTo(expectedHour);
      await Assert.That(resolved.Minute).IsEqualTo(expectedMinute);
      await Assert.That(resolved.Offset).IsEqualTo(UtcOffset.FromHours(expectedOffsetHours));
   }

   [Test]
   [Arguments(TransitionResolveMode.Strict)]
   [Arguments(TransitionResolveMode.ReturnEarlier)]
   [Arguments(TransitionResolveMode.ReturnLater)]
   public async Task ZoneLocalMappingRejectsSpringForwardGapInStrictAndOverlapOnlyModes(TransitionResolveMode mode)
   {
      var zone = CreateDeterministicBerlinRuleZone();
      var gapLocal = new LocalDateTime(2026, 3, 29, 2, 30, 0);
      var mapping = zone.MapLocal(gapLocal);

      var tryResolved = mapping.TryResolve(mode);
      await Assert.That(tryResolved.Failed).IsTrue();
      await Assert.That(tryResolved.Error.Code).IsEqualTo(TimeErrorCode.SkippedTime);
      await Assert.That(() => mapping.Resolve(mode)).ThrowsExactly<SkippedTimeException>();
   }

   [Test]
   [Arguments(TransitionResolveMode.Lenient, 2)]
   [Arguments(TransitionResolveMode.ReturnEarlier, 2)]
   [Arguments(TransitionResolveMode.ShiftForward, 2)]
   [Arguments(TransitionResolveMode.ReturnLater, 1)]
   [Arguments(TransitionResolveMode.ReturnEndOfIntervalBefore, 1)]
   public async Task ZoneLocalMappingResolvesFallBackOverlapAcrossModes(
      TransitionResolveMode mode,
      int expectedOffsetHours)
   {
      var zone = CreateDeterministicBerlinRuleZone();
      var overlapLocal = new LocalDateTime(2026, 10, 25, 2, 30, 0);
      var mapping = zone.MapLocal(overlapLocal);

      await Assert.That(mapping.Kind).IsEqualTo(LocalMappingKind.Ambiguous);
      await Assert.That(mapping.Count).IsEqualTo(2);

      var resolved = mapping.Resolve(mode);
      await Assert.That(resolved.LocalDateTime).IsEqualTo(overlapLocal);
      await Assert.That(resolved.Offset).IsEqualTo(UtcOffset.FromHours(expectedOffsetHours));
      await Assert.That(mapping.First().Offset).IsEqualTo(UtcOffset.FromHours(2));
      await Assert.That(mapping.Last().Offset).IsEqualTo(UtcOffset.FromHours(1));
   }

   [Test]
   public async Task ZoneLocalMappingStrictModeThrowsAmbiguousAndSkippedExceptions()
   {
      var zone = CreateDeterministicBerlinRuleZone();
      var gapLocal = new LocalDateTime(2026, 3, 29, 2, 15, 0);
      var overlapLocal = new LocalDateTime(2026, 10, 25, 2, 15, 0);
      var normalLocal = new LocalDateTime(2026, 6, 15, 12, 0, 0);

      await Assert.That(() => zone.MapLocal(gapLocal).Single()).ThrowsExactly<SkippedTimeException>();
      await Assert.That(() => zone.MapLocal(gapLocal).First()).ThrowsExactly<SkippedTimeException>();
      await Assert.That(() => zone.MapLocal(gapLocal).Last()).ThrowsExactly<SkippedTimeException>();
      await Assert.That(() => zone.MapLocal(overlapLocal).Single()).ThrowsExactly<AmbiguousTimeException>();
      await Assert.That(zone.MapLocal(overlapLocal).TryResolve(TransitionResolveMode.Strict).Error.Code)
         .IsEqualTo(TimeErrorCode.AmbiguousTime);

      var single = zone.MapLocal(normalLocal);
      await Assert.That(single.Kind).IsEqualTo(LocalMappingKind.Unambiguous);
      await Assert.That(single.Count).IsEqualTo(1);
      await Assert.That(single.Single()).IsEqualTo(single.First());
      await Assert.That(single.Single()).IsEqualTo(single.Last());
   }

   [Test]
   public async Task ZonedDateTimeDurationVsPeriodArithmeticDivergesCorrectlyAcrossDst()
   {
      var zone = CreateDeterministicBerlinRuleZone();
      var beforeSpring = new LocalDateTime(2026, 3, 28, 12, 0, 0).InZoneStrictly(zone);

      var plus24Hours = beforeSpring.Plus(24.Hours());
      var plus1DayPeriod = beforeSpring.PlusDays(1);

      await Assert.That(plus24Hours.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 3, 29, 13, 0, 0));
      await Assert.That(plus1DayPeriod.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 3, 29, 12, 0, 0));
      await Assert.That(plus1DayPeriod - beforeSpring).IsEqualTo(23.Hours());
      await Assert.That(plus24Hours - beforeSpring).IsEqualTo(24.Hours());
      await Assert.That(beforeSpring.IsDaylightSavingTime()).IsFalse();
      await Assert.That(plus1DayPeriod.IsDaylightSavingTime()).IsTrue();

      var beforeFall = new LocalDateTime(2026, 10, 24, 12, 0, 0).InZoneStrictly(zone);
      var fallPlus24Hours = beforeFall.Plus(24.Hours());
      var fallPlus1Day = beforeFall.PlusDays(1);

      await Assert.That(fallPlus24Hours.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 10, 25, 11, 0, 0));
      await Assert.That(fallPlus1Day.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 10, 25, 12, 0, 0));
      await Assert.That(fallPlus1Day - beforeFall).IsEqualTo(25.Hours());

      var inUtc = beforeSpring.WithZone(DateTimeZone.Utc);
      await Assert.That(ZonedDateTime.InstantComparer.Equals(beforeSpring, inUtc)).IsTrue();
      await Assert.That(ZonedDateTime.InstantComparer.Compare(beforeSpring, inUtc)).IsEqualTo(0);
      await Assert.That(ZonedDateTime.InstantComparer.GetHashCode(beforeSpring))
         .IsEqualTo(ZonedDateTime.InstantComparer.GetHashCode(inUtc));
      await Assert.That(beforeSpring.Equals(inUtc)).IsFalse();
      await Assert.That(beforeSpring.PlusMonths(1).Month).IsEqualTo(4);
      await Assert.That(beforeSpring.PlusYears(1).Year).IsEqualTo(2027);
      await Assert.That(beforeSpring.PlusHours(2).PlusMinutes(30).PlusSeconds(15).Second).IsEqualTo(15);
   }

   [Test]
   public async Task RuleDateTimeZoneValidatesContiguityAndFixedZonesWork()
   {
      var t1 = Instant.FromUtc(2026, 3, 29, 1, 0, 0);
      var t2 = Instant.FromUtc(2026, 3, 29, 2, 0, 0);

      var gapIntervals = new ZoneInterval[]
      {
         new("A", null, t1, UtcOffset.Zero, UtcOffset.Zero),
         new("B", t2, null, UtcOffset.FromHours(1), UtcOffset.Zero)
      };

      await Assert.That(() => new RuleDateTimeZone("Test/Gap", gapIntervals)).ThrowsExactly<ArgumentException>();

      var overlapIntervals = new ZoneInterval[]
      {
         new("A", null, t2, UtcOffset.Zero, UtcOffset.Zero),
         new("B", t1, null, UtcOffset.FromHours(1), UtcOffset.Zero)
      };

      await Assert.That(() => new RuleDateTimeZone("Test/Overlap", overlapIntervals)).ThrowsExactly<ArgumentException>();
      await Assert.That(() => new RuleDateTimeZone("Test/Empty", [])).ThrowsExactly<ArgumentException>();

      var boundedStart = new ZoneInterval[]
      {
         new("A", t1, null, UtcOffset.Zero, UtcOffset.Zero)
      };

      await Assert.That(() => new RuleDateTimeZone("Test/BoundedStart", boundedStart)).ThrowsExactly<ArgumentException>();

      var boundedEnd = new ZoneInterval[]
      {
         new("A", null, t1, UtcOffset.Zero, UtcOffset.Zero)
      };

      await Assert.That(() => new RuleDateTimeZone("Test/BoundedEnd", boundedEnd)).ThrowsExactly<ArgumentException>();

      var singleUnbounded = new RuleDateTimeZone("Test/Fixed", [new("FIX", null, null, UtcOffset.FromHours(3), UtcOffset.FromHours(3))]);
      await Assert.That(singleUnbounded.IsFixed).IsTrue();
      await Assert.That(singleUnbounded.MinOffset).IsEqualTo(UtcOffset.FromHours(3));
      await Assert.That(singleUnbounded.MaxOffset).IsEqualTo(UtcOffset.FromHours(3));

      var fixedOffsetZone = DateTimeZone.ForOffset(UtcOffset.FromHoursAndMinutes(5, 30));
      await Assert.That(fixedOffsetZone.IsFixed).IsTrue();
      await Assert.That(fixedOffsetZone.GetUtcOffset(Instant.UnixEpoch)).IsEqualTo(UtcOffset.FromHoursAndMinutes(5, 30));
      await Assert.That(DateTimeZone.ForOffset(UtcOffset.Zero)).IsSameReferenceAs(DateTimeZone.Utc);
   }

   [Test]
   [Arguments(0)]
   [Arguments(-12)]
   [Arguments(12)]
   [Arguments(14)]
   [Arguments(-18)]
   [Arguments(18)]
   public async Task FixedDateTimeZoneMapsEveryInstantDeterministically(int offsetHours)
   {
      var offset = UtcOffset.FromHours(offsetHours);
      var zone = DateTimeZone.ForOffset(offset);
      var instant = Instant.FromUtc(2026, 7, 1, 12, 0, 0);
      var zdt = instant.InZone(zone);

      await Assert.That(zdt.Offset).IsEqualTo(offset);
      await Assert.That(zdt.ToInstant()).IsEqualTo(instant);
      await Assert.That(zdt.IsDaylightSavingTime()).IsFalse();
      await Assert.That(zone.GetZoneInterval(instant).Contains(instant)).IsTrue();
      await Assert.That(zone.GetZoneInterval(instant).ToString()).Contains("..");
   }

   private static RuleDateTimeZone CreateDeterministicBerlinRuleZone()
   {
      var std = UtcOffset.FromHours(1);
      var dst = UtcOffset.FromHours(2);
      var spring = Instant.FromUtc(2026, 3, 29, 1, 0, 0);
      var fall = Instant.FromUtc(2026, 10, 25, 1, 0, 0);

      return new RuleDateTimeZone(
         "Test/Berlin",
         [
            new ZoneInterval("CET", null, spring, std, UtcOffset.Zero),
            new ZoneInterval("CEST", spring, fall, dst, UtcOffset.FromHours(1)),
            new ZoneInterval("CET", fall, null, std, UtcOffset.Zero)
         ]);
   }
}
