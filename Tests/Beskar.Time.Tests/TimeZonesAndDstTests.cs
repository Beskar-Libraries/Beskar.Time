using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Exceptions;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Tests;

public sealed class TimeZonesAndDstTests
{
   private static RuleDateTimeZone CreateDeterministicEuropeanDstZone()
   {
      var springTransition = Instant.FromUtc(2026, 3, 29, 1, 0, 0);
      var fallTransition = Instant.FromUtc(2026, 10, 25, 1, 0, 0);

      var winterBefore = new ZoneInterval("CET", null, springTransition, UtcOffset.FromHours(1), UtcOffset.Zero);
      var summer = new ZoneInterval("CEST", springTransition, fallTransition, UtcOffset.FromHours(2), UtcOffset.FromHours(1));
      var winterAfter = new ZoneInterval("CET", fallTransition, null, UtcOffset.FromHours(1), UtcOffset.Zero);

      return new RuleDateTimeZone("Test/Berlin", [winterBefore, summer, winterAfter]);
   }

   [Test]
   public async Task RuleDateTimeZoneHandlesSpringForwardGapAcrossAllResolveModes()
   {
      var zone = CreateDeterministicEuropeanDstZone();
      var gapLocal = new LocalDateTime(2026, 3, 29, 2, 30, 0);
      var mapping = zone.MapLocal(gapLocal);

      await Assert.That(mapping.Kind).IsEqualTo(LocalMappingKind.Skipped);
      await Assert.That(mapping.Count).IsEqualTo(0);

      var strict = mapping.TryResolve(TransitionResolveMode.Strict);
      await Assert.That(strict.Failed).IsTrue();
      await Assert.That(strict.Error.Code).IsEqualTo(TimeErrorCode.SkippedTime);

      await Assert.That(() => mapping.Single()).ThrowsExactly<SkippedTimeException>();

      var lenient = mapping.Resolve(TransitionResolveMode.Lenient);
      await Assert.That(lenient.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 3, 29, 3, 0, 0));
      await Assert.That(lenient.Offset).IsEqualTo(UtcOffset.FromHours(2));
      await Assert.That(lenient.IsDaylightSavingTime()).IsTrue();

      var shifted = mapping.Resolve(TransitionResolveMode.ShiftForward);
      await Assert.That(shifted.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 3, 29, 3, 30, 0));
      await Assert.That(shifted.Offset).IsEqualTo(UtcOffset.FromHours(2));

      var endBefore = mapping.Resolve(TransitionResolveMode.ReturnEndOfIntervalBefore);
      await Assert.That(endBefore.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 3, 29, 1, 59, 59, 999, 999, 999));
      await Assert.That(endBefore.Offset).IsEqualTo(UtcOffset.FromHours(1));
   }

   [Test]
   public async Task RuleDateTimeZoneHandlesFallBackOverlapAcrossAllResolveModes()
   {
      var zone = CreateDeterministicEuropeanDstZone();
      var overlapLocal = new LocalDateTime(2026, 10, 25, 2, 30, 0);
      var mapping = zone.MapLocal(overlapLocal);

      await Assert.That(mapping.Kind).IsEqualTo(LocalMappingKind.Ambiguous);
      await Assert.That(mapping.Count).IsEqualTo(2);

      var strict = mapping.TryResolve(TransitionResolveMode.Strict);
      await Assert.That(strict.Failed).IsTrue();
      await Assert.That(strict.Error.Code).IsEqualTo(TimeErrorCode.AmbiguousTime);

      await Assert.That(() => mapping.Single()).ThrowsExactly<AmbiguousTimeException>();

      var earlier = mapping.Resolve(TransitionResolveMode.ReturnEarlier);
      var later = mapping.Resolve(TransitionResolveMode.ReturnLater);

      await Assert.That(earlier.Offset).IsEqualTo(UtcOffset.FromHours(2));
      await Assert.That(later.Offset).IsEqualTo(UtcOffset.FromHours(1));
      await Assert.That(later - earlier).IsEqualTo(1.Hours());
   }

   [Test]
   public async Task ZonedDateTimeDistinguishesPhysicalDurationFromCalendarPeriodAcrossDst()
   {
      var zone = CreateDeterministicEuropeanDstZone();
      var beforeSpring = new LocalDateTime(2026, 3, 29, 1, 30, 0).InZoneStrictly(zone);

      var plusTwoPhysicalHours = beforeSpring.Plus(2.Hours());
      await Assert.That(plusTwoPhysicalHours.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 3, 29, 4, 30, 0));
      await Assert.That(plusTwoPhysicalHours.Offset).IsEqualTo(UtcOffset.FromHours(2));

      var beforeSpringDay = new LocalDateTime(2026, 3, 28, 9, 0, 0).InZoneStrictly(zone);
      var nextDayCalendar = beforeSpringDay.PlusDays(1);
      await Assert.That(nextDayCalendar.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 3, 29, 9, 0, 0));
      await Assert.That(nextDayCalendar - beforeSpringDay).IsEqualTo(23.Hours());
   }

   [Test]
   public async Task SystemTimeZoneProviderResolvesIanaWindowsFixedOffsetsAndRejectsInvalidIds()
   {
      var provider = DateTimeZoneProviders.System;

      var utc = provider.GetZone("UTC");
      var berlin = provider.GetZone("Europe/Berlin");
      var newYork = provider.GetZone("America/New_York");
      var tokyo = provider.GetZone("Asia/Tokyo");
      var fixedOffset = provider.GetZone("UTC+05:30");

      await Assert.That(utc).IsEqualTo(DateTimeZone.Utc);
      await Assert.That(berlin.Id).IsEqualTo("Europe/Berlin");
      await Assert.That(newYork.Id).IsEqualTo("America/New_York");
      await Assert.That(tokyo.Id).IsEqualTo("Asia/Tokyo");
      await Assert.That(fixedOffset.GetUtcOffset(Instant.UnixEpoch)).IsEqualTo(UtcOffset.FromHoursAndMinutes(5, 30));

      var winterInstant = Instant.FromUtc(2026, 1, 15, 12, 0, 0);
      var summerInstant = Instant.FromUtc(2026, 7, 15, 12, 0, 0);

      await Assert.That(berlin.GetUtcOffset(winterInstant)).IsEqualTo(UtcOffset.FromHours(1));
      await Assert.That(berlin.GetUtcOffset(summerInstant)).IsEqualTo(UtcOffset.FromHours(2));
      await Assert.That(newYork.GetUtcOffset(winterInstant)).IsEqualTo(UtcOffset.FromHours(-5));
      await Assert.That(newYork.GetUtcOffset(summerInstant)).IsEqualTo(UtcOffset.FromHours(-4));
      await Assert.That(tokyo.GetUtcOffset(summerInstant)).IsEqualTo(UtcOffset.FromHours(9));

      var berlinSummer = summerInstant.InZone(berlin);
      var nySummer = berlinSummer.WithZone(newYork);
      await Assert.That(nySummer.ToInstant()).IsEqualTo(berlinSummer.ToInstant());
      await Assert.That(nySummer.Hour).IsEqualTo(8);
      await Assert.That(berlinSummer.Hour).IsEqualTo(14);

      var missing = provider.TryGetZone("Invalid/NoSuchZone".AsSpan());
      await Assert.That(missing.Failed).IsTrue();
      await Assert.That(missing.Error.Code).IsEqualTo(TimeErrorCode.InvalidTimeZone);

      var injection = provider.TryGetZone("Europe/Berlin\r\nX-Injected: 1".AsSpan());
      await Assert.That(injection.Failed).IsTrue();
   }
}
