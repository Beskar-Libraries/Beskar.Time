using System.Globalization;
using System.Text;
using System.Text.Json;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Formatting;
using Beskar.Time.Serialization;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Tests;

public sealed class FormattingAndSerializationTests
{
   [Test]
   public async Task SpanAndUtf8FormattingAndParsingRoundtripAllCorePrimitives()
   {
      var instant = Instant.FromUtc(2026, 12, 31, 18, 41, 34, 123, 456, 789);
      var duration = Duration.FromDays(2) + Duration.FromHours(3) + Duration.FromSeconds(4) + Duration.FromNanoseconds(500_000_000L);
      var localDate = new LocalDate(2026, 12, 31);
      var localTime = new LocalTime(18, 41, 34, 123, 456, 789);
      var localDateTime = new LocalDateTime(localDate, localTime);
      var offset = UtcOffset.FromHoursAndMinutes(5, 30);
      var offsetDateTime = localDateTime.WithOffset(offset);
      var offsetDate = localDate.WithOffset(offset);
      var offsetTime = localTime.WithOffset(offset);
      var yearMonth = new YearMonth(2026, 12);
      var annualDate = new AnnualDate(12, 25);
      var period = new Period(years: 1, months: 2, days: 3, hours: 4, minutes: 5, seconds: 6);
      var dateInterval = new DateInterval(new LocalDate(2026, 1, 1), new LocalDate(2026, 1, 31));
      var zoneId = new TimeZoneId("Europe/Berlin");

      await Assert.That(RoundtripUtf8(instant)).IsEqualTo(instant);
      await Assert.That(RoundtripUtf8(duration)).IsEqualTo(duration);
      await Assert.That(RoundtripUtf8(localDate)).IsEqualTo(localDate);
      await Assert.That(RoundtripUtf8(localTime)).IsEqualTo(localTime);
      await Assert.That(RoundtripUtf8(localDateTime)).IsEqualTo(localDateTime);
      await Assert.That(RoundtripUtf8(offset)).IsEqualTo(offset);
      await Assert.That(RoundtripUtf8(offsetDateTime)).IsEqualTo(offsetDateTime);
      await Assert.That(RoundtripUtf8(offsetDate)).IsEqualTo(offsetDate);
      await Assert.That(RoundtripUtf8(offsetTime)).IsEqualTo(offsetTime);
      await Assert.That(RoundtripUtf8(yearMonth)).IsEqualTo(yearMonth);
      await Assert.That(RoundtripUtf8(annualDate)).IsEqualTo(annualDate);
      await Assert.That(RoundtripUtf8(period)).IsEqualTo(period);
      await Assert.That(RoundtripUtf8(dateInterval)).IsEqualTo(dateInterval);
      await Assert.That(RoundtripUtf8(zoneId)).IsEqualTo(zoneId);
   }

   [Test]
   public async Task InstantParsingRejectsOffsetlessStrings()
   {
      var failed = Instant.TryParse("2026-12-31T18:41:34", CultureInfo.InvariantCulture, out _);
      await Assert.That(failed).IsFalse();

      var withOffset = Instant.Parse("2026-12-31T18:41:34+01:00", CultureInfo.InvariantCulture);
      await Assert.That(withOffset).IsEqualTo(Instant.FromUtc(2026, 12, 31, 17, 41, 34));
   }

   [Test]
   public async Task Rfc9557ZonedDateTimeParsingFailsClosedOnOffsetMismatch()
   {
      var valid = ZonedDateTimeFormat.TryParseResult("2026-12-31T18:41:34+01:00[Europe/Berlin]".AsSpan());
      await Assert.That(valid.HasValue).IsTrue();
      await Assert.That(valid.Success.Zone.Id).IsEqualTo("Europe/Berlin");
      await Assert.That(valid.Success.ToInstant()).IsEqualTo(Instant.FromUtc(2026, 12, 31, 17, 41, 34));

      var summerOffsetInWinter = ZonedDateTimeFormat.TryParseResult("2026-12-31T18:41:34+02:00[Europe/Berlin]".AsSpan());
      await Assert.That(summerOffsetInWinter.Failed).IsTrue();
      await Assert.That(summerOffsetInWinter.Error.Code).IsEqualTo(TimeErrorCode.ZoneMismatch);

      var unknownZone = ZonedDateTimeFormat.TryParseResult("2026-12-31T18:41:34+00:00[Mars/Phobos]".AsSpan());
      await Assert.That(unknownZone.Failed).IsTrue();
      await Assert.That(unknownZone.Error.Code).IsEqualTo(TimeErrorCode.InvalidTimeZone);
   }

   [Test]
   public async Task HttpDateFormatRoundtripsAndRejectsWeekdayMismatch()
   {
      var instant = Instant.FromUtc(2026, 12, 31, 18, 41, 34);
      var formatted = HttpDateFormat.Format(instant);

      await Assert.That(formatted).IsEqualTo("Thu, 31 Dec 2026 18:41:34 GMT");
      await Assert.That(HttpDateFormat.TryParse(formatted.AsSpan(), out var parsed)).IsTrue();
      await Assert.That(parsed).IsEqualTo(instant);

      var utf8 = Encoding.ASCII.GetBytes(formatted);
      await Assert.That(HttpDateFormat.TryParse(utf8, out var parsedUtf8)).IsTrue();
      await Assert.That(parsedUtf8).IsEqualTo(instant);

      await Assert.That(HttpDateFormat.TryParse("Fri, 31 Dec 2026 18:41:34 GMT".AsSpan(), out _)).IsFalse();
   }

   [Test]
   public async Task NativeAotJsonContextRoundtripsAllTypes()
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var instant = Instant.FromUtc(2026, 12, 31, 17, 41, 34, 123, 456, 789);
      var zoned = instant.InZone(berlin);
      var bounded = new Interval(instant, instant.PlusHours(2));
      var unboundedEnd = new Interval(instant, null);
      var duration = Duration.FromHours(1) + Duration.FromMinutes(30);
      var period = new Period(years: 1, months: 6, days: 15);

      var instantJson = JsonSerializer.Serialize(instant, TimeJsonSerializerContext.Default.Instant);
      var zonedJson = JsonSerializer.Serialize(zoned, TimeJsonSerializerContext.Default.ZonedDateTime);
      var boundedJson = JsonSerializer.Serialize(bounded, TimeJsonSerializerContext.Default.Interval);
      var unboundedJson = JsonSerializer.Serialize(unboundedEnd, TimeJsonSerializerContext.Default.Interval);
      var durationJson = JsonSerializer.Serialize(duration, TimeJsonSerializerContext.Default.Duration);
      var periodJson = JsonSerializer.Serialize(period, TimeJsonSerializerContext.Default.Period);

      await Assert.That(JsonSerializer.Deserialize(instantJson, TimeJsonSerializerContext.Default.Instant)).IsEqualTo(instant);
      await Assert.That(JsonSerializer.Deserialize(zonedJson, TimeJsonSerializerContext.Default.ZonedDateTime)).IsEqualTo(zoned);
      await Assert.That(JsonSerializer.Deserialize(boundedJson, TimeJsonSerializerContext.Default.Interval)).IsEqualTo(bounded);
      await Assert.That(JsonSerializer.Deserialize(unboundedJson, TimeJsonSerializerContext.Default.Interval)).IsEqualTo(unboundedEnd);
      await Assert.That(JsonSerializer.Deserialize(durationJson, TimeJsonSerializerContext.Default.Duration)).IsEqualTo(duration);
      await Assert.That(JsonSerializer.Deserialize(periodJson, TimeJsonSerializerContext.Default.Period)).IsEqualTo(period);
   }

   private static T RoundtripUtf8<T>(T value)
      where T : IUtf8SpanFormattable, IUtf8SpanParsable<T>
   {
      Span<byte> buffer = stackalloc byte[128];

      if (!value.TryFormat(buffer, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new FormatException("UTF-8 TryFormat failed.");
      }

      if (!T.TryParse(buffer[..written], CultureInfo.InvariantCulture, out var parsed))
      {
         throw new FormatException("UTF-8 TryParse failed.");
      }

      return parsed;
   }
}
