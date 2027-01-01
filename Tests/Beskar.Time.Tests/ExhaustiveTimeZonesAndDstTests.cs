using System.Globalization;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Exceptions;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.Formatting;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Tests;

public sealed class ExhaustiveTimeZonesAndDstTests
{
   [Test]
   public async Task SystemDateTimeZoneComputesExactTransitionsBeyondPrimaryCacheWindowAndAtTimelineBounds()
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");

      var futureSpringGap = new LocalDateTime(2150, 3, 29, 2, 30, 0);
      var gapMapping = berlin.MapLocal(futureSpringGap);
      await Assert.That(gapMapping.Kind).IsEqualTo(LocalMappingKind.Skipped);

      var futureFallOverlap = new LocalDateTime(2150, 10, 25, 2, 30, 0);
      var overlapMapping = berlin.MapLocal(futureFallOverlap);
      await Assert.That(overlapMapping.Kind).IsEqualTo(LocalMappingKind.Ambiguous);
      await Assert.That(overlapMapping.First().Offset).IsEqualTo(UtcOffset.FromHours(2));
      await Assert.That(overlapMapping.Last().Offset).IsEqualTo(UtcOffset.FromHours(1));

      var minInterval = berlin.GetZoneInterval(Instant.MinValue);
      var maxInterval = berlin.GetZoneInterval(Instant.MaxValue);
      await Assert.That(minInterval.Contains(Instant.MinValue)).IsTrue();
      await Assert.That(maxInterval.Contains(Instant.MaxValue)).IsTrue();
   }

   [Test]
   public async Task SystemTimeZoneProviderSupportsExoticOffsetsHalfHourDstWindowsIdsAndFixedCaching()
   {
      var provider = DateTimeZoneProviders.System;
      var summer2026 = Instant.FromUtc(2026, 7, 15, 12, 0, 0);
      var winter2026 = Instant.FromUtc(2026, 1, 15, 12, 0, 0);

      var kathmandu = provider.GetZone("Asia/Kathmandu");
      await Assert.That(kathmandu.GetUtcOffset(summer2026)).IsEqualTo(UtcOffset.FromHoursAndMinutes(5, 45));

      var stJohns = provider.GetZone("America/St_Johns");
      await Assert.That(stJohns.GetUtcOffset(winter2026)).IsEqualTo(UtcOffset.FromHoursAndMinutes(-3, -30));
      await Assert.That(stJohns.GetUtcOffset(summer2026)).IsEqualTo(UtcOffset.FromHoursAndMinutes(-2, -30));

      var lordHowe = provider.GetZone("Australia/Lord_Howe");
      await Assert.That(lordHowe.GetUtcOffset(winter2026)).IsEqualTo(UtcOffset.FromHoursAndMinutes(11, 0));
      await Assert.That(lordHowe.GetUtcOffset(summer2026)).IsEqualTo(UtcOffset.FromHoursAndMinutes(10, 30));
      await Assert.That(lordHowe.GetZoneInterval(winter2026).Savings).IsEqualTo(UtcOffset.FromHoursAndMinutes(0, 30));

      var windowsResolved = provider.GetZone("W. Europe Standard Time");
      await Assert.That(windowsResolved.Id).IsEqualTo("Europe/Berlin");

      var fixedA = provider.GetZone("+05:30");
      var fixedB = provider.GetZone("UTC+05:30");
      await Assert.That(ReferenceEquals(fixedA, fixedB)).IsTrue();

      await Assert.That(provider.GetZone("Etc/UTC")).IsEqualTo(DateTimeZone.Utc);
      await Assert.That(provider.GetZone("Z")).IsEqualTo(DateTimeZone.Utc);
      await Assert.That(provider.GetZoneOrNull("No/SuchZone")).IsNull();
      await Assert.That(provider.GetZoneOrNull("")).IsNull();
      await Assert.That(provider.Ids.Count).IsGreaterThan(20);
      await Assert.That(provider.GetSystemDefault()).IsNotNull();
      await Assert.That(() => provider.GetZone("No/SuchZone")).ThrowsExactly<BeskarTimeZoneNotFoundException>();
   }

   [Test]
   public async Task RuleDateTimeZoneHandlesMultiHourDatelineJumpMidnightDstAndConstructorGuards()
   {
      var jumpInstant = Instant.FromUtc(2011, 12, 30, 10, 0, 0);
      var before = new ZoneInterval("WST", null, jumpInstant, UtcOffset.FromHours(-10), UtcOffset.Zero);
      var after = new ZoneInterval("WST", jumpInstant, null, UtcOffset.FromHours(14), UtcOffset.Zero);
      var samoaZone = new RuleDateTimeZone("Test/Samoa", [before, after]);

      var skippedDay = new LocalDateTime(2011, 12, 30, 12, 0, 0);
      var mapping = samoaZone.MapLocal(skippedDay);
      await Assert.That(mapping.Kind).IsEqualTo(LocalMappingKind.Skipped);
      await Assert.That(mapping.Resolve(TransitionResolveMode.Lenient).Date).IsEqualTo(new LocalDate(2011, 12, 31));

      var midnightGapInstant = Instant.FromUtc(2026, 3, 8, 5, 0, 0);
      var beforeMidnight = new ZoneInterval("CST", null, midnightGapInstant, UtcOffset.FromHours(-5), UtcOffset.Zero);
      var afterMidnight = new ZoneInterval("CDT", midnightGapInstant, null, UtcOffset.FromHours(-4), UtcOffset.FromHours(1));
      var havanaLike = new RuleDateTimeZone("Test/Havana", [beforeMidnight, afterMidnight]);

      var startOfDay = new LocalDate(2026, 3, 8).AtStartOfDayInZone(havanaLike);
      await Assert.That(startOfDay.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 3, 8, 1, 0, 0));
      await Assert.That(startOfDay.Offset).IsEqualTo(UtcOffset.FromHours(-4));

      await Assert.That(() => new RuleDateTimeZone("Test/Empty", [])).ThrowsExactly<ArgumentException>();
      await Assert.That(() => new RuleDateTimeZone("Test/BadStart", [new ZoneInterval("A", jumpInstant, null, UtcOffset.Zero, UtcOffset.Zero)])).ThrowsExactly<ArgumentException>();
      await Assert.That(() => new RuleDateTimeZone("Test/BadEnd", [new ZoneInterval("A", null, jumpInstant, UtcOffset.Zero, UtcOffset.Zero)])).ThrowsExactly<ArgumentException>();
      await Assert.That(() => new RuleDateTimeZone("Test/NonContiguous", [
         new ZoneInterval("A", null, jumpInstant, UtcOffset.Zero, UtcOffset.Zero),
         new ZoneInterval("B", jumpInstant.PlusSeconds(1), null, UtcOffset.Zero, UtcOffset.Zero)
      ])).ThrowsExactly<ArgumentException>();
   }

   [Test]
   public async Task ZonedDateTimeDefaultInvariantsComparerAndStringZoneExtensionsWorkCleanly()
   {
      var def = default(ZonedDateTime);
      var minUtc = Instant.MinValue.InUtc();

      await Assert.That(def.Zone).IsEqualTo(DateTimeZone.Utc);
      await Assert.That(def.ToInstant()).IsEqualTo(Instant.MinValue);
      await Assert.That(def).IsEqualTo(minUtc);
      await Assert.That(def.GetHashCode()).IsEqualTo(minUtc.GetHashCode());
      await Assert.That(def.ToString("G", CultureInfo.InvariantCulture)).IsEqualTo("0001-01-01T00:00:00+00:00[UTC]");

      var instant = Instant.FromUtc(2026, 6, 15, 12, 0, 0);
      var berlin = instant.InZone("Europe/Berlin");
      var newYork = berlin.WithZone("America/New_York");

      await Assert.That(berlin == newYork).IsFalse();
      await Assert.That(ZonedDateTime.InstantComparer.Equals(berlin, newYork)).IsTrue();
      await Assert.That(ZonedDateTime.InstantComparer.Compare(berlin, newYork)).IsEqualTo(0);
      await Assert.That(ZonedDateTime.InstantComparer.GetHashCode(berlin)).IsEqualTo(ZonedDateTime.InstantComparer.GetHashCode(newYork));

      var strictLocal = new LocalDateTime(2026, 6, 15, 14, 0, 0).InZoneStrictly("Europe/Berlin");
      await Assert.That(strictLocal).IsEqualTo(berlin);

      var lenientGap = new LocalDateTime(2026, 3, 29, 2, 30, 0).InZoneLeniently("Europe/Berlin");
      await Assert.That(lenientGap.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 3, 29, 3, 0, 0));

      var periodAdded = berlin.Plus(new Period(months: 6, hours: 2));
      await Assert.That(periodAdded.Date).IsEqualTo(new LocalDate(2026, 12, 15));
      await Assert.That(periodAdded.Hour).IsEqualTo(16);
      await Assert.That(periodAdded.Offset).IsEqualTo(UtcOffset.FromHours(1));

      await Assert.That(ZonedDateTimeFormat.TryParse("bad".AsSpan(), out _)).IsFalse();
      await Assert.That(ZonedDateTimeFormat.TryParse("2026-06-15T12:00:00+00:00[]".AsSpan(), out _)).IsFalse();
      await Assert.That(() => ZonedDateTimeFormat.Parse("bad")).ThrowsExactly<FormatException>();
   }
}
