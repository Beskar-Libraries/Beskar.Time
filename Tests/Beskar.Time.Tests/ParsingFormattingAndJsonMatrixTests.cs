using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Formatting;
using Beskar.Time.Serialization;
using Beskar.Time.Tests.Support;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Tests;

public sealed class ParsingFormattingAndJsonMatrixTests
{
   [Test]
   [Arguments("1970-01-01T00:00:00Z", 1970, 1, 1, 0, 0, 0, 0)]
   [Arguments("0001-01-01T00:00:00Z", 1, 1, 1, 0, 0, 0, 0)]
   [Arguments("9999-12-31T23:59:59.999999999Z", 9999, 12, 31, 23, 59, 59, 999_999_999)]
   [Arguments("2024-02-29T12:34:56.1Z", 2024, 2, 29, 12, 34, 56, 100_000_000)]
   [Arguments("2024-02-29T12:34:56.12Z", 2024, 2, 29, 12, 34, 56, 120_000_000)]
   [Arguments("2024-02-29T12:34:56.123Z", 2024, 2, 29, 12, 34, 56, 123_000_000)]
   [Arguments("2024-02-29T12:34:56.1234Z", 2024, 2, 29, 12, 34, 56, 123_400_000)]
   [Arguments("2024-02-29T12:34:56.12345Z", 2024, 2, 29, 12, 34, 56, 123_450_000)]
   [Arguments("2024-02-29T12:34:56.123456Z", 2024, 2, 29, 12, 34, 56, 123_456_000)]
   [Arguments("2024-02-29T12:34:56.1234567Z", 2024, 2, 29, 12, 34, 56, 123_456_700)]
   [Arguments("2024-02-29T12:34:56.12345678Z", 2024, 2, 29, 12, 34, 56, 123_456_780)]
   [Arguments("2024-02-29T12:34:56.123456789Z", 2024, 2, 29, 12, 34, 56, 123_456_789)]
   [Arguments("2026-06-15T14:00:00+02:00", 2026, 6, 15, 12, 0, 0, 0)]
   [Arguments("2026-06-15T08:30:00-03:30", 2026, 6, 15, 12, 0, 0, 0)]
   [Arguments("2026-01-01T01:00:00+02:00", 2025, 12, 31, 23, 0, 0, 0)]
   [Arguments("2025-12-31T23:00:00-02:00", 2026, 1, 1, 1, 0, 0, 0)]
   public async Task InstantValidCharAndUtf8InputsParseAndFormatRoundTrip(
      string input,
      int year,
      int month,
      int day,
      int hour,
      int minute,
      int second,
      int nanoOfSecond)
   {
      var expected = Instant.FromUtc(
         year,
         month,
         day,
         hour,
         minute,
         second,
         nanoOfSecond / 1_000_000,
         (nanoOfSecond / 1_000) % 1_000,
         nanoOfSecond % 1_000);

      await Assert.That(Instant.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var parsedChar)).IsTrue();
      await Assert.That(parsedChar).IsEqualTo(expected);

      var utf8 = Encoding.UTF8.GetBytes(input);
      await Assert.That(Instant.TryParse(utf8, CultureInfo.InvariantCulture, out var parsedUtf8)).IsTrue();
      await Assert.That(parsedUtf8).IsEqualTo(expected);

      var formatResults = FormatInstantAllWaysSync(parsedChar);
      await Assert.That(formatResults.CharOk).IsTrue();
      await Assert.That(formatResults.ReparsedChar).IsEqualTo(expected);
      await Assert.That(formatResults.Utf8Ok).IsTrue();
      await Assert.That(formatResults.ReparsedUtf8).IsEqualTo(expected);
      await Assert.That(formatResults.TinyCharOk).IsFalse();
      await Assert.That(formatResults.TinyUtf8Ok).IsFalse();
   }

   private static (bool CharOk, Instant ReparsedChar, bool Utf8Ok, Instant ReparsedUtf8, bool TinyCharOk, bool TinyUtf8Ok) FormatInstantAllWaysSync(Instant value)
   {
      Span<char> charBuf = stackalloc char[40];
      var charOk = value.TryFormat(charBuf, out var charLen, "G".AsSpan(), CultureInfo.InvariantCulture);
      var reparsedChar = charOk ? Instant.Parse(charBuf[..charLen], CultureInfo.InvariantCulture) : default;

      Span<byte> utf8Buf = stackalloc byte[40];
      var utf8Ok = value.TryFormat(utf8Buf, out var byteLen, "G".AsSpan(), CultureInfo.InvariantCulture);
      var reparsedUtf8 = utf8Ok ? Instant.Parse(utf8Buf[..byteLen], CultureInfo.InvariantCulture) : default;

      Span<char> tinyChars = stackalloc char[4];
      var tinyCharOk = value.TryFormat(tinyChars, out _, "G".AsSpan(), CultureInfo.InvariantCulture);

      Span<byte> tinyBytes = stackalloc byte[4];
      var tinyUtf8Ok = value.TryFormat(tinyBytes, out _, "G".AsSpan(), CultureInfo.InvariantCulture);

      return (charOk, reparsedChar, utf8Ok, reparsedUtf8, tinyCharOk, tinyUtf8Ok);
   }

   [Test]
   [Arguments("")]
   [Arguments("   ")]
   [Arguments("2026-06-15")]
   [Arguments("2026-06-15T12:00:00")]
   [Arguments("2026-06-15_12:00:00Z")]
   [Arguments("2026-02-29T12:00:00Z")]
   [Arguments("1900-02-29T12:00:00Z")]
   [Arguments("2026-00-01T00:00:00Z")]
   [Arguments("2026-13-01T00:00:00Z")]
   [Arguments("2026-01-00T00:00:00Z")]
   [Arguments("2026-04-31T00:00:00Z")]
   [Arguments("2026-01-01T24:00:00Z")]
   [Arguments("2026-01-01T00:60:00Z")]
   [Arguments("2026-01-01T00:00:60Z")]
   [Arguments("2026-01-01T00:00:00.Z")]
   [Arguments("2026-01-01T00:00:00.1234567890Z")]
   [Arguments("2026-01-01T00:00:00+19:00")]
   [Arguments("2026-01-01T00:00:00-18:01")]
   [Arguments("2026-01-01T00:00:00Z ")]
   [Arguments(" 2026-01-01T00:00:00Z")]
   [Arguments("2026-01-01T00:00:00Z\r\n")]
   [Arguments("2026-01-01T00:00:00Z\0")]
   [Arguments("0000-01-01T00:00:00Z")]
   [Arguments("0001-01-01T00:00:00+02:00")]
   [Arguments("9999-12-31T23:59:59-02:00")]
   [Arguments("2026-01-01T00:00:00Zextra")]
   public async Task InstantRejectsMalformedOutOfRangeAndTrailingCharAndUtf8Inputs(string invalid)
   {
      await Assert.That(Instant.TryParse(invalid.AsSpan(), CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(Instant.TryParse(Encoding.UTF8.GetBytes(invalid), CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(Instant.TryParseResult(invalid.AsSpan()).Failed).IsTrue();
   }

   [Test]
   [Arguments("PT0S", 0L)]
   [Arguments("PT1S", 1_000_000_000L)]
   [Arguments("-PT1S", -1_000_000_000L)]
   [Arguments("PT1.5S", 1_500_000_000L)]
   [Arguments("PT0.000000001S", 1L)]
   [Arguments("-PT0.000000001S", -1L)]
   [Arguments("PT1M", 60_000_000_000L)]
   [Arguments("PT1H", 3_600_000_000_000L)]
   [Arguments("P1D", 86_400_000_000_000L)]
   [Arguments("P1DT2H3M4.5S", 93_784_500_000_000L)]
   [Arguments("-P1DT2H3M4.5S", -93_784_500_000_000L)]
   public async Task DurationIsoStringsParseAndFormatInBothCharAndUtf8(string input, long expectedNanos)
   {
      await Assert.That(Duration.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var parsed)).IsTrue();
      await Assert.That(parsed.TotalNanoseconds).IsEqualTo((Int128)expectedNanos);

      var utf8 = Encoding.UTF8.GetBytes(input);
      await Assert.That(Duration.TryParse(utf8, CultureInfo.InvariantCulture, out var parsedUtf8)).IsTrue();
      await Assert.That(parsedUtf8).IsEqualTo(parsed);

      var formatted = parsed.ToString("G", CultureInfo.InvariantCulture);
      await Assert.That(Duration.Parse(formatted, CultureInfo.InvariantCulture)).IsEqualTo(parsed);
   }

   [Test]
   [Arguments("")]
   [Arguments("P")]
   [Arguments("PT")]
   [Arguments("P1Y")]
   [Arguments("P1M")]
   [Arguments("PT1Sextra")]
   [Arguments("PT-1S")]
   [Arguments("PT1.S")]
   [Arguments("10s")]
   [Arguments("PT9999999999999999999999999S")]
   public async Task DurationRejectsInvalidIsoStrings(string invalid)
   {
      await Assert.That(Duration.TryParse(invalid.AsSpan(), CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(Duration.TryParse(Encoding.UTF8.GetBytes(invalid), CultureInfo.InvariantCulture, out _)).IsFalse();
   }

   [Test]
   [Arguments("Thu, 01 Jan 1970 00:00:00 GMT", 1970, 1, 1, 0, 0, 0)]
   [Arguments("Mon, 01 Jan 0001 00:00:00 GMT", 1, 1, 1, 0, 0, 0)]
   [Arguments("Fri, 31 Dec 9999 23:59:59 GMT", 9999, 12, 31, 23, 59, 59)]
   [Arguments("Tue, 29 Feb 2000 12:30:45 GMT", 2000, 2, 29, 12, 30, 45)]
   [Arguments("Thu, 29 Feb 2024 08:15:00 GMT", 2024, 2, 29, 8, 15, 0)]
   [Arguments("Wed, 01 Apr 2026 09:00:00 GMT", 2026, 4, 1, 9, 0, 0)]
   [Arguments("Sat, 04 Jul 2026 18:45:59 GMT", 2026, 7, 4, 18, 45, 59)]
   [Arguments("Sun, 25 Oct 2026 01:59:59 GMT", 2026, 10, 25, 1, 59, 59)]
   [Arguments("Thu, 31 Dec 2026 23:59:59 GMT", 2026, 12, 31, 23, 59, 59)]
   public async Task HttpDateFormatRoundTripsValidImfFixdatesInCharAndUtf8(
      string header,
      int year,
      int month,
      int day,
      int hour,
      int minute,
      int second)
   {
      var expected = Instant.FromUtc(year, month, day, hour, minute, second);

      await Assert.That(HttpDateFormat.TryParse(header.AsSpan(), out var parsedChar)).IsTrue();
      await Assert.That(parsedChar).IsEqualTo(expected);

      var utf8 = Encoding.UTF8.GetBytes(header);
      await Assert.That(HttpDateFormat.TryParse(utf8, out var parsedUtf8)).IsTrue();
      await Assert.That(parsedUtf8).IsEqualTo(expected);

      await Assert.That(HttpDateFormat.Format(expected)).IsEqualTo(header);

      var httpFormat = FormatHttpDateAllWaysSync(expected);
      await Assert.That(httpFormat.Utf8Ok).IsTrue();
      await Assert.That(httpFormat.BytesWritten).IsEqualTo(HttpDateFormat.ImfFixdateLength);
      await Assert.That(httpFormat.Utf8Text).IsEqualTo(header);
      await Assert.That(httpFormat.TooSmallCharOk).IsFalse();
      await Assert.That(httpFormat.TooSmallUtf8Ok).IsFalse();
   }

   private static (bool Utf8Ok, int BytesWritten, string Utf8Text, bool TooSmallCharOk, bool TooSmallUtf8Ok) FormatHttpDateAllWaysSync(Instant expected)
   {
      Span<byte> outUtf8 = stackalloc byte[HttpDateFormat.ImfFixdateLength];
      var utf8Ok = HttpDateFormat.TryFormat(expected, outUtf8, out var bytesWritten);
      var utf8Text = utf8Ok ? Encoding.ASCII.GetString(outUtf8[..bytesWritten]) : string.Empty;

      Span<char> tooSmallChars = stackalloc char[10];
      var tooSmallCharOk = HttpDateFormat.TryFormat(expected, tooSmallChars, out _);

      Span<byte> tooSmallBytes = stackalloc byte[10];
      var tooSmallUtf8Ok = HttpDateFormat.TryFormat(expected, tooSmallBytes, out _);

      return (utf8Ok, bytesWritten, utf8Text, tooSmallCharOk, tooSmallUtf8Ok);
   }

   [Test]
   [Arguments("")]
   [Arguments("Fri, 01 Jan 1970 00:00:00 GMT")]
   [Arguments("Thu, 01 Jan 1970 00:00:00 UTC")]
   [Arguments("Thu, 01 Jan 1970 00:00:60 GMT")]
   [Arguments("Thu, 01 Jan 1970 24:00:00 GMT")]
   [Arguments("Sun, 29 Feb 2026 12:00:00 GMT")]
   [Arguments("Thu, 01 Foo 1970 00:00:00 GMT")]
   [Arguments("Foo, 01 Jan 1970 00:00:00 GMT")]
   [Arguments("Thu, 01 Jan 1970 00:00:00 GMT ")]
   [Arguments("Thu, 01 Jan 1970 00:00:00 GMT\r\n")]
   [Arguments("Sunday, 06-Nov-94 08:49:37 GMT")]
   [Arguments("Sun Nov  6 08:49:37 1994")]
   public async Task HttpDateFormatRejectsInvalidOrNonImfFixdateHeaders(string invalid)
   {
      await Assert.That(HttpDateFormat.TryParse(invalid.AsSpan(), out _)).IsFalse();
      await Assert.That(HttpDateFormat.TryParse(Encoding.UTF8.GetBytes(invalid), out _)).IsFalse();
   }

   [Test]
   [Arguments("2026-01-15T12:00:00+00:00[UTC]")]
   [Arguments("2026-01-15T13:00:00+01:00[Europe/Berlin]")]
   [Arguments("2026-07-15T14:00:00+02:00[Europe/Berlin]")]
   [Arguments("2026-07-15T17:30:00+05:30[Asia/Kolkata]")]
   [Arguments("2026-01-15T21:00:00+09:00[Asia/Tokyo]")]
   [Arguments("2026-07-15T08:00:00-04:00[America/New_York]")]
   [Arguments("2026-01-15T07:00:00-05:00[America/New_York]")]
   [Arguments("2026-01-15T23:00:00+11:00[Australia/Sydney]")]
   [Arguments("2026-07-15T22:00:00+10:00[Australia/Sydney]")]
   public async Task ZonedDateTimeFormatRoundTripsValidRfc9557Strings(string input)
   {
      await Assert.That(ZonedDateTimeFormat.TryParse(input.AsSpan(), out var parsed)).IsTrue();
      await Assert.That(ZonedDateTimeFormat.TryParse(Encoding.UTF8.GetBytes(input), out var parsedUtf8)).IsTrue();
      await Assert.That(parsedUtf8).IsEqualTo(parsed);

      var formatted = ZonedDateTimeFormat.Format(parsed);
      await Assert.That(ZonedDateTimeFormat.Parse(formatted)).IsEqualTo(parsed);
   }

   [Test]
   [Arguments("2026-01-15T13:00:00+02:00[Europe/Berlin]", TimeErrorCode.ZoneMismatch)]
   [Arguments("2026-07-15T14:00:00+01:00[Europe/Berlin]", TimeErrorCode.ZoneMismatch)]
   [Arguments("2026-01-15T12:00:00+01:00[UTC]", TimeErrorCode.ZoneMismatch)]
   [Arguments("2026-01-15T12:00:00+00:00[Mars/Olympus]", TimeErrorCode.InvalidTimeZone)]
   [Arguments("2026-01-15T12:00:00+00:00[]", TimeErrorCode.InvalidTimeZone)]
   [Arguments("2026-01-15T12:00:00+00:00", TimeErrorCode.InvalidFormat)]
   [Arguments("", TimeErrorCode.InvalidFormat)]
   [Arguments("2026-01-15T12:00:00+00:00[UTC]trailing", TimeErrorCode.InvalidFormat)]
   public async Task ZonedDateTimeFormatFailsClosedWithExpectedErrorCode(string input, TimeErrorCode expectedCode)
   {
      var result = ZonedDateTimeFormat.TryParseResult(input.AsSpan());

      await Assert.That(result.Failed).IsTrue();
      await Assert.That(result.Error.Code).IsEqualTo(expectedCode);
      await Assert.That(ZonedDateTimeFormat.TryParse(input.AsSpan(), out _)).IsFalse();
      await Assert.That(ZonedDateTimeFormat.TryParse(Encoding.UTF8.GetBytes(input), out _)).IsFalse();
      await Assert.That(() => ZonedDateTimeFormat.Parse(input)).ThrowsExactly<FormatException>();
   }

   [Test]
   [Arguments("2026-06-15", true)]
   [Arguments("2024-02-29", true)]
   [Arguments("2025-02-29", false)]
   [Arguments("2026-6-15", false)]
   [Arguments("2026-13-01", false)]
   [Arguments("2026-01-32", false)]
   [Arguments("", false)]
   public async Task LocalDateParsingValidatesCanonicalIsoFormat(string input, bool shouldSucceed)
   {
      var charOk = LocalDate.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var parsedChar);
      var utf8Ok = LocalDate.TryParse(Encoding.UTF8.GetBytes(input), CultureInfo.InvariantCulture, out var parsedUtf8);

      await Assert.That(charOk).IsEqualTo(shouldSucceed);
      await Assert.That(utf8Ok).IsEqualTo(shouldSucceed);

      if (shouldSucceed)
      {
         await Assert.That(parsedChar).IsEqualTo(parsedUtf8);
         await Assert.That(parsedChar.ToString("G", CultureInfo.InvariantCulture)).IsEqualTo(input);
      }
   }

   [Test]
   [Arguments("00:00:00", true)]
   [Arguments("23:59:59.999999999", true)]
   [Arguments("12:34:56.789", true)]
   [Arguments("24:00:00", false)]
   [Arguments("12:60:00", false)]
   [Arguments("12:00:60", false)]
   [Arguments("12:00:00.", false)]
   [Arguments("12:00:00Z", false)]
   [Arguments("", false)]
   public async Task LocalTimeParsingValidatesCanonicalIsoFormat(string input, bool shouldSucceed)
   {
      var charOk = LocalTime.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var parsedChar);
      var utf8Ok = LocalTime.TryParse(Encoding.UTF8.GetBytes(input), CultureInfo.InvariantCulture, out var parsedUtf8);

      await Assert.That(charOk).IsEqualTo(shouldSucceed);
      await Assert.That(utf8Ok).IsEqualTo(shouldSucceed);

      if (shouldSucceed)
      {
         await Assert.That(parsedChar).IsEqualTo(parsedUtf8);
         await Assert.That(LocalTime.Parse(parsedChar.ToString("G", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture))
            .IsEqualTo(parsedChar);
      }
   }

   [Test]
   [Arguments("2026-06", true)]
   [Arguments("0001-01", true)]
   [Arguments("9999-12", true)]
   [Arguments("2026-00", false)]
   [Arguments("2026-13", false)]
   [Arguments("2026-6", false)]
   [Arguments("", false)]
   public async Task YearMonthParsingValidatesCanonicalFormat(string input, bool shouldSucceed)
   {
      await Assert.That(YearMonth.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var parsed)).IsEqualTo(shouldSucceed);
      await Assert.That(YearMonth.TryParse(Encoding.UTF8.GetBytes(input), CultureInfo.InvariantCulture, out _)).IsEqualTo(shouldSucceed);

      if (shouldSucceed)
      {
         await Assert.That(parsed.ToString("G", CultureInfo.InvariantCulture)).IsEqualTo(input);
      }
   }

   [Test]
   [Arguments("--01-01", true)]
   [Arguments("--02-29", true)]
   [Arguments("--12-31", true)]
   [Arguments("02-29", true)]
   [Arguments("--02-30", false)]
   [Arguments("--04-31", false)]
   [Arguments("2-29", false)]
   [Arguments("--13-01", false)]
   public async Task AnnualDateParsingValidatesCanonicalFormat(string input, bool shouldSucceed)
   {
      await Assert.That(AnnualDate.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var parsed)).IsEqualTo(shouldSucceed);
      await Assert.That(AnnualDate.TryParse(Encoding.UTF8.GetBytes(input), CultureInfo.InvariantCulture, out _)).IsEqualTo(shouldSucceed);

      if (shouldSucceed)
      {
         await Assert.That(AnnualDate.Parse(parsed.ToString("G", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture))
            .IsEqualTo(parsed);
      }
   }

   [Test]
   [Arguments("2026-01-01T00:00:00Z/2026-01-02T00:00:00Z", true)]
   [Arguments("../2026-01-02T00:00:00Z", true)]
   [Arguments("2026-01-01T00:00:00Z/..", true)]
   [Arguments("../..", true)]
   [Arguments("2026-01-02T00:00:00Z/2026-01-01T00:00:00Z", false)]
   [Arguments("2026-01-01T00:00:00Z", false)]
   [Arguments("/", false)]
   [Arguments("", false)]
   public async Task IntervalParsingValidatesBoundedUnboundedAndInvertedEndpoints(string input, bool shouldSucceed)
   {
      await Assert.That(Interval.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var parsed)).IsEqualTo(shouldSucceed);
      await Assert.That(Interval.TryParse(Encoding.UTF8.GetBytes(input), CultureInfo.InvariantCulture, out _)).IsEqualTo(shouldSucceed);

      if (shouldSucceed)
      {
         await Assert.That(Interval.Parse(parsed.ToString("G", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture))
            .IsEqualTo(parsed);
      }
   }

   [Test]
   [Arguments("2026-01-01/2026-01-31", true)]
   [Arguments("2026-01-01/2026-01-01", true)]
   [Arguments("2026-01-31/2026-01-01", false)]
   [Arguments("2026-01-01", false)]
   [Arguments("", false)]
   public async Task DateIntervalParsingValidatesCanonicalEndpoints(string input, bool shouldSucceed)
   {
      await Assert.That(DateInterval.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var parsed)).IsEqualTo(shouldSucceed);
      await Assert.That(DateInterval.TryParse(Encoding.UTF8.GetBytes(input), CultureInfo.InvariantCulture, out _)).IsEqualTo(shouldSucceed);

      if (shouldSucceed)
      {
         await Assert.That(parsed.ToString("G", CultureInfo.InvariantCulture)).IsEqualTo(input);
      }
   }

   [Test]
   public async Task AllJsonConvertersRoundTripValuesDictionaryKeysEscapedStringsAndMultiSegmentSequences()
   {
      var options = new JsonSerializerOptions().AddBeskarTimeConverters(DateTimeZoneProviders.System);
      var instant = Instant.FromUtc(2026, 6, 15, 14, 30, 45, 123, 456, 789);
      var duration = Duration.FromSeconds(3723) + Duration.FromNanoseconds(456);
      var localDate = new LocalDate(2026, 6, 15);
      var localTime = new LocalTime(14, 30, 45, 123, 456, 789);
      var localDateTime = new LocalDateTime(localDate, localTime);
      var offset = UtcOffset.FromHoursAndMinutes(5, 30);
      var offsetDateTime = new OffsetDateTime(localDateTime, offset);
      var offsetDate = new OffsetDate(localDate, offset);
      var offsetTime = new OffsetTime(localTime, offset);
      var zonedDateTime = instant.InZone(DateTimeZoneProviders.System.GetZone("Europe/Berlin"));
      var yearMonth = new YearMonth(2026, 6);
      var annualDate = new AnnualDate(6, 15);
      var zoneId = new TimeZoneId("Europe/Berlin");
      var period = new Period(years: 1, months: 2, days: 3, hours: 4, minutes: 5, seconds: 6);
      var interval = new Interval(instant, instant + Duration.FromHours(2));
      var dateInterval = new DateInterval(localDate, localDate.PlusDays(7));

      await AssertJsonRoundTrip(instant, options);
      await AssertJsonRoundTrip(duration, options);
      await AssertJsonRoundTrip(localDate, options);
      await AssertJsonRoundTrip(localTime, options);
      await AssertJsonRoundTrip(localDateTime, options);
      await AssertJsonRoundTrip(offset, options);
      await AssertJsonRoundTrip(offsetDateTime, options);
      await AssertJsonRoundTrip(offsetDate, options);
      await AssertJsonRoundTrip(offsetTime, options);
      await AssertJsonRoundTrip(zonedDateTime, options);
      await AssertJsonRoundTrip(yearMonth, options);
      await AssertJsonRoundTrip(annualDate, options);
      await AssertJsonRoundTrip(zoneId, options);
      await AssertJsonRoundTrip(period, options);
      await AssertJsonRoundTrip(interval, options);
      await AssertJsonRoundTrip(dateInterval, options);

      await AssertDictionaryKeyRoundTrip(instant, options);
      await AssertDictionaryKeyRoundTrip(duration, options);
      await AssertDictionaryKeyRoundTrip(localDate, options);
      await AssertDictionaryKeyRoundTrip(localTime, options);
      await AssertDictionaryKeyRoundTrip(localDateTime, options);
      await AssertDictionaryKeyRoundTrip(offset, options);
      await AssertDictionaryKeyRoundTrip(offsetDateTime, options);
      await AssertDictionaryKeyRoundTrip(offsetDate, options);
      await AssertDictionaryKeyRoundTrip(offsetTime, options);
      await AssertDictionaryKeyRoundTrip(zonedDateTime, options);
      await AssertDictionaryKeyRoundTrip(yearMonth, options);
      await AssertDictionaryKeyRoundTrip(annualDate, options);
      await AssertDictionaryKeyRoundTrip(zoneId, options);
      await AssertDictionaryKeyRoundTrip(period, options);
      await AssertDictionaryKeyRoundTrip(interval, options);
      await AssertDictionaryKeyRoundTrip(dateInterval, options);

      var escapedInstant = JsonSerializer.Deserialize<Instant>("\"2026-06-15T14:30:45\\u005A\"", options);
      await Assert.That(escapedInstant).IsEqualTo(Instant.FromUtc(2026, 6, 15, 14, 30, 45));

      var escapedZoned = JsonSerializer.Deserialize<ZonedDateTime>("\"2026-06-15T16:30:45\\u002B02:00[Europe\\/Berlin]\"", options);
      await Assert.That(escapedZoned.Zone.Id).IsEqualTo("Europe/Berlin");

      var rawUtf8 = Encoding.UTF8.GetBytes("\"2026-06-15T16:30:45+02:00[Europe/Berlin]\"");
      var first = new TestSequenceSegment(rawUtf8.AsMemory(0, 1));
      var current = first;

      for (var i = 1; i < rawUtf8.Length; i++)
      {
         current = current.Append(rawUtf8.AsMemory(i, 1));
      }

      var sequence = new ReadOnlySequence<byte>(first, 0, current, current.Memory.Length);
      var (readOk, fromSequence) = ReadZonedFromSingleByteSegmentsSync(sequence, options);
      await Assert.That(readOk).IsTrue();
      await Assert.That(fromSequence.Zone.Id).IsEqualTo("Europe/Berlin");
      await Assert.That(fromSequence.ToInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 15, 14, 30, 45));

      var sourceGenJson = JsonSerializer.Serialize(instant, TimeJsonSerializerContext.Default.Instant);
      var sourceGenParsed = JsonSerializer.Deserialize(sourceGenJson, TimeJsonSerializerContext.Default.Instant);
      await Assert.That(sourceGenParsed).IsEqualTo(instant);
   }

   private static (bool ReadOk, ZonedDateTime Value) ReadZonedFromSingleByteSegmentsSync(
      ReadOnlySequence<byte> sequence,
      JsonSerializerOptions options)
   {
      var reader = new Utf8JsonReader(sequence);

      if (!reader.Read())
      {
         return (false, default);
      }

      var converter = new ZonedDateTimeJsonConverter(DateTimeZoneProviders.System);
      return (true, converter.Read(ref reader, typeof(ZonedDateTime), options));
   }

   [Test]
   [Arguments("123")]
   [Arguments("true")]
   [Arguments("{}")]
   [Arguments("[]")]
   [Arguments("\"not-a-timestamp\"")]
   public async Task JsonConvertersRejectWrongTokenTypesAndInvalidPayloads(string json)
   {
      var options = new JsonSerializerOptions().AddBeskarTimeConverters(DateTimeZoneProviders.System);

      await Assert.That(() => JsonSerializer.Deserialize<Instant>(json, options)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<Duration>(json, options)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<LocalDate>(json, options)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<LocalTime>(json, options)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<LocalDateTime>(json, options)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<UtcOffset>(json, options)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<OffsetDateTime>(json, options)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<OffsetDate>(json, options)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<OffsetTime>(json, options)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<ZonedDateTime>(json, options)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<YearMonth>(json, options)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<AnnualDate>(json, options)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<Period>(json, options)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<DateInterval>(json, options)).ThrowsExactly<JsonException>();

      if (json == "{}")
      {
         await Assert.That(JsonSerializer.Deserialize<Interval>(json, options)).IsEqualTo(Interval.Unbounded);
         await Assert.That(() => JsonSerializer.Deserialize<Interval>("{\"start\":\"2026-01-02T00:00:00Z\",\"end\":\"2026-01-01T00:00:00Z\"}", options))
            .ThrowsExactly<JsonException>();
      }
      else
      {
         await Assert.That(() => JsonSerializer.Deserialize<Interval>(json, options)).ThrowsExactly<JsonException>();
      }
   }

   private static async Task AssertJsonRoundTrip<T>(T value, JsonSerializerOptions options)
   {
      var json = JsonSerializer.Serialize(value, options);
      var parsed = JsonSerializer.Deserialize<T>(json, options);
      await Assert.That(parsed).IsEqualTo(value);
   }

   private static async Task AssertDictionaryKeyRoundTrip<T>(T key, JsonSerializerOptions options)
      where T : notnull
   {
      var map = new Dictionary<T, int> { [key] = 42 };
      var json = JsonSerializer.Serialize(map, options);
      var parsed = JsonSerializer.Deserialize<Dictionary<T, int>>(json, options);

      await Assert.That(parsed).IsNotNull();

      if (parsed is not null)
      {
         await Assert.That(parsed.Count).IsEqualTo(1);
         await Assert.That(parsed[key]).IsEqualTo(42);
      }
   }
}
