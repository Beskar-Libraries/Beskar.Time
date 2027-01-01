using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Exceptions;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.Observers;
using Beskar.Time.Tests.Support;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Tests;

public sealed class TimeZonesAndDstMatrixTests
{
   [Test]
   [Arguments("UTC")]
   [Arguments("Etc/UTC")]
   [Arguments("Etc/GMT")]
   [Arguments("Etc/GMT+5")]
   [Arguments("Etc/GMT-5")]
   [Arguments("Etc/GMT+12")]
   [Arguments("Etc/GMT-14")]
   [Arguments("America/New_York")]
   [Arguments("America/Chicago")]
   [Arguments("America/Denver")]
   [Arguments("America/Los_Angeles")]
   [Arguments("America/Anchorage")]
   [Arguments("America/Phoenix")]
   [Arguments("America/Toronto")]
   [Arguments("America/Halifax")]
   [Arguments("America/St_Johns")]
   [Arguments("America/Mexico_City")]
   [Arguments("America/Bogota")]
   [Arguments("America/Lima")]
   [Arguments("America/Santiago")]
   [Arguments("America/Sao_Paulo")]
   [Arguments("America/Argentina/Buenos_Aires")]
   [Arguments("America/Asuncion")]
   [Arguments("Europe/London")]
   [Arguments("Europe/Dublin")]
   [Arguments("Europe/Lisbon")]
   [Arguments("Europe/Paris")]
   [Arguments("Europe/Berlin")]
   [Arguments("Europe/Madrid")]
   [Arguments("Europe/Rome")]
   [Arguments("Europe/Zurich")]
   [Arguments("Europe/Warsaw")]
   [Arguments("Europe/Athens")]
   [Arguments("Europe/Helsinki")]
   [Arguments("Europe/Istanbul")]
   [Arguments("Africa/Cairo")]
   [Arguments("Africa/Johannesburg")]
   [Arguments("Africa/Lagos")]
   [Arguments("Africa/Nairobi")]
   [Arguments("Asia/Dubai")]
   [Arguments("Asia/Jerusalem")]
   [Arguments("Asia/Beirut")]
   [Arguments("Asia/Tehran")]
   [Arguments("Asia/Kolkata")]
   [Arguments("Asia/Kathmandu")]
   [Arguments("Asia/Yangon")]
   [Arguments("Asia/Bangkok")]
   [Arguments("Asia/Singapore")]
   [Arguments("Asia/Shanghai")]
   [Arguments("Asia/Tokyo")]
   [Arguments("Asia/Seoul")]
   [Arguments("Australia/Perth")]
   [Arguments("Australia/Eucla")]
   [Arguments("Australia/Darwin")]
   [Arguments("Australia/Adelaide")]
   [Arguments("Australia/Brisbane")]
   [Arguments("Australia/Sydney")]
   [Arguments("Australia/Melbourne")]
   [Arguments("Australia/Lord_Howe")]
   [Arguments("Pacific/Auckland")]
   [Arguments("Pacific/Chatham")]
   [Arguments("Pacific/Honolulu")]
   [Arguments("Pacific/Kiritimati")]
   public async Task SystemTimeZoneProviderResolvesGlobalIanaZoneAndRoundTripsWinterAndSummer(string ianaId)
   {
      var provider = DateTimeZoneProviders.System;

      await Assert.That(provider.Contains(ianaId.AsSpan())).IsTrue();
      var zone = provider.GetZone(ianaId);

      var winter = Instant.FromUtc(2026, 1, 15, 12, 0, 0);
      var summer = Instant.FromUtc(2026, 7, 15, 12, 0, 0);

      var winterZdt = winter.InZone(zone);
      var summerZdt = summer.InZone(zone);

      await Assert.That(winterZdt.ToInstant()).IsEqualTo(winter);
      await Assert.That(summerZdt.ToInstant()).IsEqualTo(summer);
      await Assert.That(winterZdt.Offset >= zone.MinOffset && winterZdt.Offset <= zone.MaxOffset).IsTrue();
      await Assert.That(summerZdt.Offset >= zone.MinOffset && summerZdt.Offset <= zone.MaxOffset).IsTrue();
      await Assert.That(zone.GetZoneInterval(winter).Contains(winter)).IsTrue();
      await Assert.That(zone.GetZoneInterval(summer).Contains(summer)).IsTrue();
   }

   [Test]
   [Arguments("UTC", 0)]
   [Arguments("Eastern Standard Time", -5)]
   [Arguments("Central Standard Time", -6)]
   [Arguments("Mountain Standard Time", -7)]
   [Arguments("Pacific Standard Time", -8)]
   [Arguments("GMT Standard Time", 0)]
   [Arguments("W. Europe Standard Time", 1)]
   [Arguments("Central European Standard Time", 1)]
   [Arguments("Tokyo Standard Time", 9)]
   [Arguments("AUS Eastern Standard Time", 11)]
   [Arguments("New Zealand Standard Time", 13)]
   public async Task SystemTimeZoneProviderResolvesWindowsTimeZoneIdsWithAccurateJanuaryOffsets(
      string windowsId,
      int expectedJanuaryOffsetHours)
   {
      var provider = DateTimeZoneProviders.System;
      var result = provider.TryGetZone(windowsId.AsSpan());

      await Assert.That(result.HasValue).IsTrue();

      if (result.HasValue)
      {
         var jan15 = Instant.FromUtc(2026, 1, 15, 12, 0, 0);
         await Assert.That(result.Success.GetUtcOffset(jan15)).IsEqualTo(UtcOffset.FromHours(expectedJanuaryOffsetHours));
      }
   }

   [Test]
   [Arguments("Asia/Kolkata", 5, 30)]
   [Arguments("Asia/Kathmandu", 5, 45)]
   [Arguments("Australia/Eucla", 8, 45)]
   [Arguments("Australia/Darwin", 9, 30)]
   [Arguments("Asia/Yangon", 6, 30)]
   [Arguments("Etc/GMT+5", -5, 0)]
   [Arguments("Etc/GMT-5", 5, 0)]
   [Arguments("Etc/GMT+12", -12, 0)]
   [Arguments("Etc/GMT-14", 14, 0)]
   public async Task NonWholeHourAndEtcGmtZonesReturnExactUtcOffsets(string zoneId, int hours, int minutes)
   {
      var zone = DateTimeZoneProviders.System.GetZone(zoneId);
      var instant = Instant.FromUtc(2026, 6, 15, 12, 0, 0);

      await Assert.That(zone.GetUtcOffset(instant)).IsEqualTo(UtcOffset.FromHoursAndMinutes(hours, minutes));
   }

   [Test]
   [Arguments("America/New_York", 2026, 3, 8, 2, 30, 2026, 11, 1, 1, 30)]
   [Arguments("Europe/Berlin", 2026, 3, 29, 2, 30, 2026, 10, 25, 2, 30)]
   [Arguments("Europe/London", 2026, 3, 29, 1, 30, 2026, 10, 25, 1, 30)]
   [Arguments("Australia/Sydney", 2026, 10, 4, 2, 30, 2026, 4, 5, 2, 30)]
   [Arguments("Pacific/Auckland", 2026, 9, 27, 2, 30, 2026, 4, 5, 2, 30)]
   public async Task RealIanaNorthernAndSouthernHemisphereZonesDetectGapsAndOverlaps(
      string zoneId,
      int gapYear,
      int gapMonth,
      int gapDay,
      int gapHour,
      int gapMinute,
      int overlapYear,
      int overlapMonth,
      int overlapDay,
      int overlapHour,
      int overlapMinute)
   {
      var zone = DateTimeZoneProviders.System.GetZone(zoneId);
      var gapMapping = zone.MapLocal(new LocalDateTime(gapYear, gapMonth, gapDay, gapHour, gapMinute, 0));
      var overlapMapping = zone.MapLocal(new LocalDateTime(overlapYear, overlapMonth, overlapDay, overlapHour, overlapMinute, 0));

      await Assert.That(gapMapping.Kind).IsEqualTo(LocalMappingKind.Skipped);
      await Assert.That(gapMapping.Count).IsEqualTo(0);
      await Assert.That(gapMapping.LaterInterval.Start.HasValue).IsTrue();

      if (gapMapping.LaterInterval.Start is { } gapEnd)
      {
         await Assert.That(gapMapping.Resolve(TransitionResolveMode.Lenient).ToInstant()).IsEqualTo(gapEnd);
      }

      await Assert.That(overlapMapping.Kind).IsEqualTo(LocalMappingKind.Ambiguous);
      await Assert.That(overlapMapping.Count).IsEqualTo(2);
      await Assert.That(overlapMapping.First().ToInstant() < overlapMapping.Last().ToInstant()).IsTrue();
   }

   [Test]
   [Arguments("")]
   [Arguments("   ")]
   [Arguments(".")]
   [Arguments("..")]
   [Arguments("./UTC")]
   [Arguments("../UTC")]
   [Arguments("Europe/./Berlin")]
   [Arguments("Europe/../Berlin")]
   [Arguments("Europe//Berlin")]
   [Arguments("/Europe/Berlin")]
   [Arguments("Europe/Berlin/")]
   [Arguments("Europe\\Berlin")]
   [Arguments("UTC\r\n")]
   [Arguments("UTC\0")]
   [Arguments("Europe/Berlin\u202E")]
   [Arguments("Mars/Olympus_Mons")]
   public async Task HostileAndInvalidTimeZoneIdsFailClosedAndSanitizeTelemetry(string hostile)
   {
      var observer = new RecordingTimeObserver();
      var dispatcher = new TimeObserverDispatcher([observer]);
      var clock = new FakeClock(Instant.FromUtc(2026, 6, 15, 12, 0, 0));
      var provider = new SystemTimeZoneProvider(dispatcher, clock);

      var result = provider.TryGetZone(hostile.AsSpan());

      await Assert.That(result.Failed).IsTrue();
      await Assert.That(result.Error.Code).IsEqualTo(TimeErrorCode.InvalidTimeZone);
      await Assert.That(provider.Contains(hostile.AsSpan())).IsFalse();
      await Assert.That(provider.GetZoneOrNull(hostile)).IsNull();
      await Assert.That(() => provider.GetZone(hostile)).ThrowsExactly<BeskarTimeZoneNotFoundException>();

      var events = observer.Events;
      await Assert.That(events.Length >= 1).IsTrue();

      foreach (var ev in events)
      {
         await Assert.That(ev.TimeZoneId ?? string.Empty).DoesNotContain("\r");
         await Assert.That(ev.TimeZoneId ?? string.Empty).DoesNotContain("\n");
         await Assert.That(ev.TimeZoneId ?? string.Empty).DoesNotContain("\0");
         await Assert.That(ev.TimeZoneId ?? string.Empty).DoesNotContain("\u202E");
      }
   }

   [Test]
   public async Task ExtendedYearCacheHandlesMoreThanThreeHundredOutOfWindowYearsAndStringExtensionsWork()
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");

      for (var year = 2101; year <= 2420; year++)
      {
         var jan = Instant.FromUtc(year, 1, 15, 12, 0, 0);
         var jul = Instant.FromUtc(year, 7, 15, 12, 0, 0);
         var janInterval = berlin.GetZoneInterval(jan);
         var julInterval = berlin.GetZoneInterval(jul);

         await Assert.That(janInterval.Contains(jan)).IsTrue();
         await Assert.That(julInterval.Contains(jul)).IsTrue();
      }

      var minZoneInterval = berlin.GetZoneInterval(Instant.MinValue);
      var maxZoneInterval = berlin.GetZoneInterval(Instant.MaxValue);
      await Assert.That(minZoneInterval.Contains(Instant.MinValue)).IsTrue();
      await Assert.That(maxZoneInterval.Contains(Instant.MaxValue)).IsTrue();

      var instant = Instant.FromUtc(2026, 6, 15, 12, 0, 0);
      var inBerlin = instant.InZone("Europe/Berlin");
      var inTokyo = inBerlin.WithZone("Asia/Tokyo");
      await Assert.That(inBerlin.Hour).IsEqualTo(14);
      await Assert.That(inTokyo.Hour).IsEqualTo(21);
      await Assert.That(inTokyo.ToInstant()).IsEqualTo(instant);

      var strict = new LocalDateTime(2026, 6, 15, 14, 0, 0).InZoneStrictly("Europe/Berlin");
      var lenient = new LocalDateTime(2026, 3, 29, 2, 30, 0).InZoneLeniently("Europe/Berlin");
      var shifted = new LocalDateTime(2026, 3, 29, 2, 30, 0).InZone("Europe/Berlin", TransitionResolveMode.ShiftForward);
      await Assert.That(strict.ToInstant()).IsEqualTo(instant);
      await Assert.That(lenient.Hour).IsEqualTo(3);
      await Assert.That(lenient.Minute).IsEqualTo(0);
      await Assert.That(shifted.Hour).IsEqualTo(3);
      await Assert.That(shifted.Minute).IsEqualTo(30);

      var startOfDstDay = new LocalDate(2026, 3, 29).AtStartOfDayInZone(berlin);
      await Assert.That(startOfDstDay.TimeOfDay).IsEqualTo(LocalTime.Midnight);
   }
}
