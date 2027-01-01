using System.Globalization;
using System.Text;
using System.Text.Json;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Exceptions;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Serialization;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Tests;

public sealed class FullCoverageContractsTests
{
   [Test]
   public async Task AllSixteenNativeAotJsonConvertersRoundtripAndRejectInvalidInput()
   {
      var instant = Instant.FromUtc(2026, 12, 31, 17, 41, 34, 123, 456, 789);
      var duration = Duration.FromHours(2) + Duration.FromSeconds(5);
      var localDate = new LocalDate(2026, 12, 31);
      var localTime = new LocalTime(18, 41, 34, 123, 456, 789);
      var localDateTime = new LocalDateTime(localDate, localTime);
      var utcOffset = UtcOffset.FromHoursAndMinutes(5, 30);
      var offsetDateTime = localDateTime.WithOffset(utcOffset);
      var offsetDate = localDate.WithOffset(utcOffset);
      var offsetTime = localTime.WithOffset(utcOffset);
      var yearMonth = new YearMonth(2026, 12);
      var annualDate = new AnnualDate(12, 25);
      var period = new Period(years: 1, months: 2, days: 3);
      var interval = new Interval(instant, instant.PlusHours(1));
      var dateInterval = new DateInterval(new LocalDate(2026, 1, 1), new LocalDate(2026, 1, 10));
      var zoneId = new TimeZoneId("Europe/Berlin");
      var zoned = instant.InZone(DateTimeZoneProviders.System.GetZone("Europe/Berlin"));

      await Assert.That(RoundtripJson(instant, TimeJsonSerializerContext.Default.Instant)).IsEqualTo(instant);
      await Assert.That(RoundtripJson(duration, TimeJsonSerializerContext.Default.Duration)).IsEqualTo(duration);
      await Assert.That(RoundtripJson(localDate, TimeJsonSerializerContext.Default.LocalDate)).IsEqualTo(localDate);
      await Assert.That(RoundtripJson(localTime, TimeJsonSerializerContext.Default.LocalTime)).IsEqualTo(localTime);
      await Assert.That(RoundtripJson(localDateTime, TimeJsonSerializerContext.Default.LocalDateTime)).IsEqualTo(localDateTime);
      await Assert.That(RoundtripJson(utcOffset, TimeJsonSerializerContext.Default.UtcOffset)).IsEqualTo(utcOffset);
      await Assert.That(RoundtripJson(offsetDateTime, TimeJsonSerializerContext.Default.OffsetDateTime)).IsEqualTo(offsetDateTime);
      await Assert.That(RoundtripJson(offsetDate, TimeJsonSerializerContext.Default.OffsetDate)).IsEqualTo(offsetDate);
      await Assert.That(RoundtripJson(offsetTime, TimeJsonSerializerContext.Default.OffsetTime)).IsEqualTo(offsetTime);
      await Assert.That(RoundtripJson(yearMonth, TimeJsonSerializerContext.Default.YearMonth)).IsEqualTo(yearMonth);
      await Assert.That(RoundtripJson(annualDate, TimeJsonSerializerContext.Default.AnnualDate)).IsEqualTo(annualDate);
      await Assert.That(RoundtripJson(period, TimeJsonSerializerContext.Default.Period)).IsEqualTo(period);
      await Assert.That(RoundtripJson(interval, TimeJsonSerializerContext.Default.Interval)).IsEqualTo(interval);
      await Assert.That(RoundtripJson(dateInterval, TimeJsonSerializerContext.Default.DateInterval)).IsEqualTo(dateInterval);
      await Assert.That(RoundtripJson(zoneId, TimeJsonSerializerContext.Default.TimeZoneId)).IsEqualTo(zoneId);
      await Assert.That(RoundtripJson(zoned, TimeJsonSerializerContext.Default.ZonedDateTime)).IsEqualTo(zoned);

      await Assert.That(JsonSerializer.Deserialize("\"2026-12-31\\u002B05:30\"", TimeJsonSerializerContext.Default.OffsetDate)).IsEqualTo(offsetDate);
      await Assert.That(JsonSerializer.Deserialize("\"18:41:34.123456789\\u002B05:30\"", TimeJsonSerializerContext.Default.OffsetTime)).IsEqualTo(offsetTime);
      await Assert.That(JsonSerializer.Deserialize("\"\\u002B05:30\"", TimeJsonSerializerContext.Default.UtcOffset)).IsEqualTo(utcOffset);
      await Assert.That(JsonSerializer.Deserialize("\"2026-12-31T18:41:34.123456789\\u002B05:30\"", TimeJsonSerializerContext.Default.OffsetDateTime)).IsEqualTo(offsetDateTime);
      await Assert.That(JsonSerializer.Deserialize("\"Europe\\u002FBerlin\"", TimeJsonSerializerContext.Default.TimeZoneId)).IsEqualTo(zoneId);
      await Assert.That(JsonSerializer.Deserialize("\"2026-01-01\\u002F2026-01-10\"", TimeJsonSerializerContext.Default.DateInterval)).IsEqualTo(dateInterval);
      await Assert.That(JsonSerializer.Deserialize("\"2026\\u002D12\"", TimeJsonSerializerContext.Default.YearMonth)).IsEqualTo(yearMonth);
      await Assert.That(JsonSerializer.Deserialize("\"\\u002D-12-25\"", TimeJsonSerializerContext.Default.AnnualDate)).IsEqualTo(annualDate);
      await Assert.That(JsonSerializer.Deserialize("\"2026-12-31\\u005418:41:34.123456789\"", TimeJsonSerializerContext.Default.LocalDateTime)).IsEqualTo(localDateTime);
      await Assert.That(JsonSerializer.Deserialize("\"18\\u003A41:34.123456789\"", TimeJsonSerializerContext.Default.LocalTime)).IsEqualTo(localTime);

      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.Duration)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.LocalDate)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.LocalTime)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.LocalDateTime)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.UtcOffset)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.OffsetDateTime)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.OffsetDate)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.OffsetTime)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.YearMonth)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.AnnualDate)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.Period)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.Interval)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.DateInterval)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.TimeZoneId)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.ZonedDateTime)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"bad\"", TimeJsonSerializerContext.Default.LocalTime)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"bad\"", TimeJsonSerializerContext.Default.LocalDateTime)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"bad\"", TimeJsonSerializerContext.Default.UtcOffset)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"bad\"", TimeJsonSerializerContext.Default.OffsetDateTime)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"bad\"", TimeJsonSerializerContext.Default.OffsetDate)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"bad\"", TimeJsonSerializerContext.Default.OffsetTime)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"bad\"", TimeJsonSerializerContext.Default.YearMonth)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"bad\"", TimeJsonSerializerContext.Default.AnnualDate)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"bad\"", TimeJsonSerializerContext.Default.DateInterval)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"\"", TimeJsonSerializerContext.Default.TimeZoneId)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("{\"start\":123}", TimeJsonSerializerContext.Default.Interval)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"bad/interval\"", TimeJsonSerializerContext.Default.Interval)).ThrowsExactly<JsonException>();
   }

   [Test]
   public async Task YearMonthAnnualDateOffsetDateOffsetTimeAndLocalDateTimeCoverAllMembersAndGuards()
   {
      var ym = new YearMonth(2026, IsoMonth.March);
      await Assert.That(ym.IsoMonth).IsEqualTo(IsoMonth.March);
      await Assert.That(ym.StartDate).IsEqualTo(new LocalDate(2026, 3, 1));
      await Assert.That(ym.EndDate).IsEqualTo(new LocalDate(2026, 3, 31));
      await Assert.That(ym.OnDayOfMonth(15)).IsEqualTo(new LocalDate(2026, 3, 15));
      await Assert.That(ym.ToDateInterval()).IsEqualTo(new DateInterval(new LocalDate(2026, 3, 1), new LocalDate(2026, 3, 31)));
      await Assert.That(ym.PlusYears(1)).IsEqualTo(new YearMonth(2027, 3));
      await Assert.That(new YearMonth(2027, 3) - ym).IsEqualTo(12);
      await Assert.That(ym < YearMonth.MaxValue).IsTrue();
      await Assert.That(ym <= YearMonth.MaxValue).IsTrue();
      await Assert.That(YearMonth.MaxValue > ym).IsTrue();
      await Assert.That(YearMonth.MaxValue >= ym).IsTrue();
      await Assert.That(ym.ToString()).IsEqualTo("2026-03");
      await Assert.That(YearMonth.Parse("2026-03", CultureInfo.InvariantCulture)).IsEqualTo(ym);
      await Assert.That(YearMonth.Parse(Encoding.ASCII.GetBytes("2026-03"), CultureInfo.InvariantCulture)).IsEqualTo(ym);
      await Assert.That(YearMonth.TryParse((string?)null, CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(YearMonth.TryParse("2026-13", CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(YearMonth.TryParse("bad", CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(YearMonth.TryParse([0xFF, 0x30, 0x30, 0x30, 0x2D, 0x30, 0x31], CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(() => YearMonth.Parse("bad", CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();
      await Assert.That(() => YearMonth.Parse(Encoding.ASCII.GetBytes("bad"), CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();
      await Assert.That(() => new YearMonth(0, 1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new YearMonth(2026, 13)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => YearMonth.MaxValue.PlusMonths(1)).ThrowsExactly<OverflowException>();

      var ad = new AnnualDate(IsoMonth.December, 25);
      await Assert.That(ad.IsoMonth).IsEqualTo(IsoMonth.December);
      await Assert.That(ad.ToMonthDayInt()).IsEqualTo(1225);
      await Assert.That(AnnualDate.FromMonthDayInt(1225)).IsEqualTo(ad);
      await Assert.That(new AnnualDate(1, 1) < ad).IsTrue();
      await Assert.That(new AnnualDate(1, 1) <= ad).IsTrue();
      await Assert.That(ad > new AnnualDate(1, 1)).IsTrue();
      await Assert.That(ad >= new AnnualDate(1, 1)).IsTrue();
      await Assert.That(ad.ToString()).IsEqualTo("--12-25");
      await Assert.That(AnnualDate.Parse("12-25", CultureInfo.InvariantCulture)).IsEqualTo(ad);
      await Assert.That(AnnualDate.Parse("--12-25", CultureInfo.InvariantCulture)).IsEqualTo(ad);
      await Assert.That(AnnualDate.Parse(Encoding.ASCII.GetBytes("--12-25"), CultureInfo.InvariantCulture)).IsEqualTo(ad);
      await Assert.That(AnnualDate.TryParse((string?)null, CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(AnnualDate.TryParse("02-30", CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(AnnualDate.TryParse("bad", CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(() => AnnualDate.Parse("bad", CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();
      await Assert.That(() => AnnualDate.Parse(Encoding.ASCII.GetBytes("bad"), CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();
      await Assert.That(() => new AnnualDate(0, 1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new AnnualDate(2, 30)).ThrowsExactly<ArgumentOutOfRangeException>();

      var off = UtcOffset.FromHours(2);
      var od = new OffsetDate(new LocalDate(2026, 6, 15), off);
      await Assert.That(od.At(new LocalTime(10, 0))).IsEqualTo(new OffsetDateTime(new LocalDate(2026, 6, 15), new LocalTime(10, 0), off));
      await Assert.That(od.ToString()).IsEqualTo("2026-06-15+02:00");
      await Assert.That(OffsetDate.Parse("2026-06-15+02:00", CultureInfo.InvariantCulture)).IsEqualTo(od);
      await Assert.That(OffsetDate.Parse(Encoding.ASCII.GetBytes("2026-06-15+02:00"), CultureInfo.InvariantCulture)).IsEqualTo(od);
      await Assert.That(OffsetDate.TryParse((string?)null, CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(() => OffsetDate.Parse("bad", CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();
      await Assert.That(() => OffsetDate.Parse(Encoding.ASCII.GetBytes("bad"), CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();

      var ot = new OffsetTime(new LocalTime(10, 30, 0), off);
      await Assert.That(ot.On(new LocalDate(2026, 6, 15))).IsEqualTo(new OffsetDateTime(new LocalDate(2026, 6, 15), new LocalTime(10, 30, 0), off));
      await Assert.That(ot.ToString()).IsEqualTo("10:30:00+02:00");
      await Assert.That(OffsetTime.Parse("10:30:00+02:00", CultureInfo.InvariantCulture)).IsEqualTo(ot);
      await Assert.That(OffsetTime.Parse(Encoding.ASCII.GetBytes("10:30:00+02:00"), CultureInfo.InvariantCulture)).IsEqualTo(ot);
      await Assert.That(OffsetTime.TryParse((string?)null, CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(() => OffsetTime.Parse("bad", CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();
      await Assert.That(() => OffsetTime.Parse(Encoding.ASCII.GetBytes("bad"), CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();

      var ldt = new LocalDateTime(2026, 6, 15, 10, 30, 45, 123, 456, 789);
      await Assert.That(ldt.DayOfWeek).IsEqualTo(IsoDayOfWeek.Monday);
      await Assert.That(ldt.DayOfYear).IsEqualTo(166);
      await Assert.That(ldt.Millisecond).IsEqualTo(123);
      await Assert.That(ldt.Microsecond).IsEqualTo(456);
      await Assert.That(ldt.Nanosecond).IsEqualTo(789);
      await Assert.That(ldt.WithDate(new LocalDate(2027, 1, 1)).Year).IsEqualTo(2027);
      await Assert.That(ldt.WithTime(LocalTime.Noon).Hour).IsEqualTo(12);
      await Assert.That(ldt.PlusWeeks(1).Day).IsEqualTo(22);
      await Assert.That(ldt.PlusHours(2).Hour).IsEqualTo(12);
      await Assert.That(ldt.PlusMinutes(30).Hour).IsEqualTo(11);
      await Assert.That(ldt.PlusNanoseconds(1).Nanosecond).IsEqualTo(790);
      await Assert.That(ldt.Minus(Duration.FromHours(1)).Hour).IsEqualTo(9);
      await Assert.That(ldt.Minus(Period.FromDays(5)).Day).IsEqualTo(10);
      await Assert.That(ldt + Duration.FromMinutes(30)).IsEqualTo(ldt.PlusMinutes(30));
      await Assert.That(ldt - Duration.FromMinutes(30)).IsEqualTo(ldt.PlusMinutes(-30));
      await Assert.That(ldt + Period.FromDays(1)).IsEqualTo(ldt.PlusDays(1));
      await Assert.That(ldt - Period.FromDays(1)).IsEqualTo(ldt.PlusDays(-1));
      await Assert.That(LocalDateTime.Min(LocalDateTime.MinValue, ldt)).IsEqualTo(LocalDateTime.MinValue);
      await Assert.That(LocalDateTime.Max(LocalDateTime.MinValue, ldt)).IsEqualTo(ldt);
      await Assert.That(ldt < LocalDateTime.MaxValue).IsTrue();
      await Assert.That(ldt <= LocalDateTime.MaxValue).IsTrue();
      await Assert.That(LocalDateTime.MaxValue > ldt).IsTrue();
      await Assert.That(LocalDateTime.MaxValue >= ldt).IsTrue();
      await Assert.That(LocalDateTime.Parse("2026-06-15 10:30:45", CultureInfo.InvariantCulture)).IsEqualTo(new LocalDateTime(2026, 6, 15, 10, 30, 45));
      await Assert.That(LocalDateTime.Parse(Encoding.ASCII.GetBytes("2026-06-15T10:30:45"), CultureInfo.InvariantCulture)).IsEqualTo(new LocalDateTime(2026, 6, 15, 10, 30, 45));
      await Assert.That(LocalDateTime.TryParse((string?)null, CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(() => LocalDateTime.Parse("bad", CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();
      await Assert.That(() => LocalDateTime.Parse(Encoding.ASCII.GetBytes("bad"), CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();
      await Assert.That(() => LocalDateTime.MaxValue.Plus(Duration.FromDays(1))).ThrowsExactly<OverflowException>();

      var odt = ldt.WithOffset(off);
      await Assert.That(odt.DayOfWeek).IsEqualTo(IsoDayOfWeek.Monday);
      await Assert.That(odt.NanosecondOfSecond).IsEqualTo(123_456_789);
      await Assert.That(odt.ToString("O", CultureInfo.InvariantCulture)).Contains(".123456789+02:00");
      await Assert.That(odt.ToString("S", CultureInfo.InvariantCulture)).IsEqualTo("2026-06-15T10:30:45+02:00");
      await Assert.That(odt.WithOffset(UtcOffset.Zero).ToString("R", CultureInfo.InvariantCulture)).EndsWith("Z");
      await Assert.That(odt.InFixedZone().Offset).IsEqualTo(off);
      await Assert.That((odt + Duration.FromHours(1)) - odt).IsEqualTo(Duration.FromHours(1));
      await Assert.That((odt - Duration.FromHours(1)).Hour).IsEqualTo(9);
      await Assert.That(OffsetDateTime.InstantComparer.Compare(odt, odt.WithOffset(UtcOffset.Zero))).IsEqualTo(0);
      await Assert.That(OffsetDateTime.InstantComparer.GetHashCode(odt)).IsEqualTo(OffsetDateTime.InstantComparer.GetHashCode(odt.WithOffset(UtcOffset.Zero)));
      await Assert.That(() => new OffsetDateTime(new LocalDate(2026, 1, 1), new LocalTime(0, 0), UtcOffset.FromSeconds(45)).ToDateTimeOffset()).ThrowsExactly<InvalidOperationException>();

      var tzId = TimeZoneId.Parse("Europe/Berlin", CultureInfo.InvariantCulture);
      await Assert.That(tzId.CompareTo(TimeZoneId.Utc)).IsLessThan(0);
      await Assert.That(tzId.ToString("G", CultureInfo.InvariantCulture)).IsEqualTo("Europe/Berlin");
      await Assert.That(TimeZoneId.Parse(Encoding.ASCII.GetBytes("UTC"), CultureInfo.InvariantCulture)).IsEqualTo(TimeZoneId.Utc);
      await Assert.That(TimeZoneId.TryParse((string?)null, CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(() => TimeZoneId.Parse("", CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();
      await Assert.That(() => TimeZoneId.Parse(Encoding.ASCII.GetBytes(""), CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();

      var m0 = MonotonicTimestamp.Now();
      var m1 = new MonotonicTimestamp(m0.RawTimestamp + 100);
      await Assert.That(m0 < m1).IsTrue();
      await Assert.That(m0 <= m1).IsTrue();
      await Assert.That(m1 > m0).IsTrue();
      await Assert.That(m1 >= m0).IsTrue();
      await Assert.That(m0.CompareTo(m1)).IsLessThan(0);
      await Assert.That(m0.GetElapsedDuration()).IsGreaterThanOrEqualTo(Duration.Zero);

      var bhw = BusinessHoursWindow.StandardNineToFive;
      await Assert.That(bhw.DailyDuration).IsEqualTo(Duration.FromHours(8));
      await Assert.That(() => new BusinessHoursWindow(new LocalTime(17, 0), new LocalTime(9, 0))).ThrowsExactly<ArgumentException>();
      await Assert.That(() => new BusinessHoursWindow(new LocalTime(9, 0), new LocalTime(17, 0), DayOfWeekMask.None)).ThrowsExactly<ArgumentException>();

      var err = TimeError.ZoneMismatch("mismatch");
      await Assert.That(err.Code).IsEqualTo(TimeErrorCode.ZoneMismatch);
      await Assert.That(TimeError.InvalidArgument("arg").Code).IsEqualTo(TimeErrorCode.InvalidArgument);
      await Assert.That(TimeError.InvalidRecurrence("rec").Code).IsEqualTo(TimeErrorCode.InvalidRecurrence);
      await Assert.That(new BeskarTimeZoneNotFoundException("X").TimeZoneId).IsEqualTo("X");
   }

   [Test]
   public async Task EverySpanFormattableTypeHandlesAllTruncatedBufferLengthsWithoutThrowing()
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var instant = Instant.FromUtc(2026, 12, 31, 17, 41, 34, 123, 456, 789);
      var duration = Duration.FromDays(2) + Duration.FromHours(3) + Duration.FromMinutes(4) + Duration.FromSeconds(5) + Duration.FromNanoseconds(500_000_000L);
      var negDuration = -duration;
      var localDate = new LocalDate(2026, 12, 31);
      var localTime = new LocalTime(18, 41, 34, 123, 456, 789);
      var localDateTime = new LocalDateTime(localDate, localTime);
      var offset = UtcOffset.FromSeconds(-((5 * 3600) + (30 * 60) + 15));
      var offsetDateTime = localDateTime.WithOffset(offset);
      var offsetDate = localDate.WithOffset(offset);
      var offsetTime = localTime.WithOffset(offset);
      var yearMonth = new YearMonth(2026, 12);
      var annualDate = new AnnualDate(12, 25);
      var period = new Period(years: 1, months: 2, weeks: 3, days: 4, hours: 5, minutes: 6, seconds: 7, milliseconds: 500);
      var negPeriod = new Period(seconds: -1, milliseconds: -500);
      var interval = new Interval(instant, instant.PlusHours(1));
      var unboundedInterval = Interval.Unbounded;
      var dateInterval = new DateInterval(new LocalDate(2026, 1, 1), new LocalDate(2026, 1, 31));
      var zoneId = new TimeZoneId("Europe/Berlin");
      var zoned = instant.InZone(berlin);

      await Assert.That(VerifyAllTruncatedBuffers(instant, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(instant, "O")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(instant, "S")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(duration, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(duration, "R")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(negDuration, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(Duration.Zero, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(localDate, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(localDate, "B")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(localTime, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(localTime, "O")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(localTime, "M")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(localDateTime, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(offset, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(UtcOffset.Zero, "Z")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(offsetDateTime, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(offsetDate, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(offsetTime, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(yearMonth, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(annualDate, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(period, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(negPeriod, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(Period.Zero, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(interval, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(unboundedInterval, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(dateInterval, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(zoneId, "G")).IsTrue();
      await Assert.That(VerifyAllTruncatedBuffers(zoned, "G")).IsTrue();
   }

   private static bool VerifyAllTruncatedBuffers<T>(T value, string format)
      where T : ISpanFormattable, IUtf8SpanFormattable
   {
      var expected = value.ToString(format, CultureInfo.InvariantCulture);
      Span<char> fullChars = stackalloc char[256];
      Span<byte> fullUtf8 = stackalloc byte[256];

      if (!value.TryFormat(fullChars, out var charLen, format.AsSpan(), CultureInfo.InvariantCulture)
          || !value.TryFormat(fullUtf8, out var byteLen, format.AsSpan(), CultureInfo.InvariantCulture))
      {
         return false;
      }

      if (charLen != expected.Length || byteLen != expected.Length)
      {
         return false;
      }

      for (var len = 0; len < charLen; len++)
      {
         if (value.TryFormat(fullChars[..len], out _, format.AsSpan(), CultureInfo.InvariantCulture))
         {
            return false;
         }

         if (value.TryFormat(fullUtf8[..len], out _, format.AsSpan(), CultureInfo.InvariantCulture))
         {
            return false;
         }
      }

      return true;
   }

   private static T RoundtripJson<T>(T value, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo)
   {
      var json = JsonSerializer.Serialize(value, typeInfo);
      var parsed = JsonSerializer.Deserialize(json, typeInfo);
      return parsed is null ? throw new InvalidOperationException("Deserialized null.") : parsed;
   }
}
