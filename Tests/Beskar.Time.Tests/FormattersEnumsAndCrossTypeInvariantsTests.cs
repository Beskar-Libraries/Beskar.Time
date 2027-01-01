using System.Globalization;
using System.Text;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Tests;

public sealed class FormattersEnumsAndCrossTypeInvariantsTests
{
   [Test]
   [Arguments("Z", 0, true)]
   [Arguments("+00:00", 0, true)]
   [Arguments("-00:00", 0, true)]
   [Arguments("+01:00", 3600, true)]
   [Arguments("-05:00", -18000, true)]
   [Arguments("+05:30", 19800, true)]
   [Arguments("+05:30:15", 19815, true)]
   [Arguments("-09:30:45", -34245, true)]
   [Arguments("+18:00", 64800, true)]
   [Arguments("-18:00", -64800, true)]
   [Arguments("+18:00:00", 64800, true)]
   [Arguments("-18:00:00", -64800, true)]
   [Arguments("+18:00:01", 0, false)]
   [Arguments("-18:00:01", 0, false)]
   [Arguments("+19:00", 0, false)]
   [Arguments("+01:60", 0, false)]
   [Arguments("+01:00:60", 0, false)]
   [Arguments("01:00", 0, false)]
   [Arguments("+1:00", 0, false)]
   [Arguments("", 0, false)]
   public async Task UtcOffsetCharAndUtf8ParsingMatrixValidatesExactGrammar(
      string input,
      int expectedSeconds,
      bool shouldSucceed)
   {
      var charOk = UtcOffset.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var parsedChar);
      var utf8Ok = UtcOffset.TryParse(Encoding.UTF8.GetBytes(input), CultureInfo.InvariantCulture, out var parsedUtf8);

      await Assert.That(charOk).IsEqualTo(shouldSucceed);
      await Assert.That(utf8Ok).IsEqualTo(shouldSucceed);

      if (shouldSucceed)
      {
         await Assert.That(parsedChar.TotalSeconds).IsEqualTo(expectedSeconds);
         await Assert.That(parsedUtf8).IsEqualTo(parsedChar);
      }
   }

   [Test]
   [Arguments(0, "G", "+00:00")]
   [Arguments(0, "Z", "Z")]
   [Arguments(0, "L", "+00:00:00")]
   [Arguments(0, "M", "+00:00")]
   [Arguments(3665, "G", "+01:01:05")]
   [Arguments(3665, "L", "+01:01:05")]
   [Arguments(3665, "M", "+01:01")]
   [Arguments(-19800, "G", "-05:30")]
   [Arguments(-19800, "Z", "-05:30")]
   [Arguments(-19800, "L", "-05:30:00")]
   public async Task UtcOffsetFormatSpecifiersProduceExactCharAndUtf8Output(
      int totalSeconds,
      string format,
      string expected)
   {
      var offset = UtcOffset.FromSeconds(totalSeconds);

      await Assert.That(offset.ToString(format, CultureInfo.InvariantCulture)).IsEqualTo(expected);

      var (utf8Ok, utf8Text, charTooSmallOk) = FormatUtcOffsetSync(offset, format, expected.Length);
      await Assert.That(utf8Ok).IsTrue();
      await Assert.That(utf8Text).IsEqualTo(expected);
      await Assert.That(charTooSmallOk).IsFalse();
   }

   private static (bool Utf8Ok, string Utf8Text, bool TooSmallOk) FormatUtcOffsetSync(UtcOffset offset, string format, int expectedLength)
   {
      Span<byte> utf8Buf = stackalloc byte[16];
      var utf8Ok = offset.TryFormat(utf8Buf, out var written, format.AsSpan(), CultureInfo.InvariantCulture);
      var utf8Text = utf8Ok ? Encoding.ASCII.GetString(utf8Buf[..written]) : string.Empty;

      Span<char> tooSmall = stackalloc char[Math.Max(0, expectedLength - 1)];
      var tooSmallOk = offset.TryFormat(tooSmall, out _, format.AsSpan(), CultureInfo.InvariantCulture);

      return (utf8Ok, utf8Text, tooSmallOk);
   }

   [Test]
   [Arguments("2026-06-15T14:30:00", true)]
   [Arguments("2026-06-15T14:30:00.123", true)]
   [Arguments("2026-06-15T14:30:00.123456789", true)]
   [Arguments("2024-02-29T23:59:59.999999999", true)]
   [Arguments("0001-01-01T00:00:00", true)]
   [Arguments("9999-12-31T23:59:59.999999999", true)]
   [Arguments("2025-02-29T12:00:00", false)]
   [Arguments("2026-06-15T14:30:00Z", false)]
   [Arguments("2026-06-15T14:30:00+02:00", false)]
   [Arguments("2026-06-15 14:30:00", true)]
   [Arguments("2026-06-15_14:30:00", false)]
   [Arguments("2026-06-15T24:00:00", false)]
   [Arguments("", false)]
   public async Task LocalDateTimeCharAndUtf8ParsingMatrixValidatesCanonicalIsoFormat(string input, bool shouldSucceed)
   {
      var charOk = LocalDateTime.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var parsedChar);
      var utf8Ok = LocalDateTime.TryParse(Encoding.UTF8.GetBytes(input), CultureInfo.InvariantCulture, out var parsedUtf8);

      await Assert.That(charOk).IsEqualTo(shouldSucceed);
      await Assert.That(utf8Ok).IsEqualTo(shouldSucceed);

      if (shouldSucceed)
      {
         await Assert.That(parsedUtf8).IsEqualTo(parsedChar);
         await Assert.That(LocalDateTime.Parse(parsedChar.ToString("G", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture))
            .IsEqualTo(parsedChar);
      }
   }

   [Test]
   [Arguments("2026-06-15+02:00", true)]
   [Arguments("2026-06-15-05:30", true)]
   [Arguments("2026-06-15Z", true)]
   [Arguments("2024-02-29+14:00", true)]
   [Arguments("2025-02-29+00:00", false)]
   [Arguments("2026-06-15", false)]
   [Arguments("2026-06-15+19:00", false)]
   [Arguments("", false)]
   public async Task OffsetDateCharAndUtf8ParsingMatrixValidatesFormat(string input, bool shouldSucceed)
   {
      var charOk = OffsetDate.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var parsedChar);
      var utf8Ok = OffsetDate.TryParse(Encoding.UTF8.GetBytes(input), CultureInfo.InvariantCulture, out var parsedUtf8);

      await Assert.That(charOk).IsEqualTo(shouldSucceed);
      await Assert.That(utf8Ok).IsEqualTo(shouldSucceed);

      if (shouldSucceed)
      {
         await Assert.That(parsedUtf8).IsEqualTo(parsedChar);
         await Assert.That(OffsetDate.Parse(parsedChar.ToString("G", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture))
            .IsEqualTo(parsedChar);
      }
   }

   [Test]
   [Arguments("14:30:00+02:00", true)]
   [Arguments("14:30:00.123456789-04:00", true)]
   [Arguments("00:00:00Z", true)]
   [Arguments("23:59:59+18:00", true)]
   [Arguments("24:00:00+00:00", false)]
   [Arguments("14:30:00", false)]
   [Arguments("14:30:00+19:00", false)]
   [Arguments("", false)]
   public async Task OffsetTimeCharAndUtf8ParsingMatrixValidatesFormat(string input, bool shouldSucceed)
   {
      var charOk = OffsetTime.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var parsedChar);
      var utf8Ok = OffsetTime.TryParse(Encoding.UTF8.GetBytes(input), CultureInfo.InvariantCulture, out var parsedUtf8);

      await Assert.That(charOk).IsEqualTo(shouldSucceed);
      await Assert.That(utf8Ok).IsEqualTo(shouldSucceed);

      if (shouldSucceed)
      {
         await Assert.That(parsedUtf8).IsEqualTo(parsedChar);
         await Assert.That(OffsetTime.Parse(parsedChar.ToString("G", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture))
            .IsEqualTo(parsedChar);
      }
   }

   [Test]
   [Arguments("2026-06-15T14:30:00+02:00", true)]
   [Arguments("2026-06-15T14:30:00.123456789-05:30", true)]
   [Arguments("2026-06-15T14:30:00Z", true)]
   [Arguments("0001-01-01T00:00:00+00:00", true)]
   [Arguments("9999-12-31T23:59:59.999999999+00:00", true)]
   [Arguments("2026-06-15T14:30:00", false)]
   [Arguments("2026-06-15T14:30:00+18:01", false)]
   [Arguments("2025-02-29T12:00:00+00:00", false)]
   [Arguments("", false)]
   public async Task OffsetDateTimeCharAndUtf8ParsingMatrixValidatesFormat(string input, bool shouldSucceed)
   {
      var charOk = OffsetDateTime.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var parsedChar);
      var utf8Ok = OffsetDateTime.TryParse(Encoding.UTF8.GetBytes(input), CultureInfo.InvariantCulture, out var parsedUtf8);

      await Assert.That(charOk).IsEqualTo(shouldSucceed);
      await Assert.That(utf8Ok).IsEqualTo(shouldSucceed);

      if (shouldSucceed)
      {
         await Assert.That(parsedUtf8).IsEqualTo(parsedChar);
         await Assert.That(OffsetDateTime.Parse(parsedChar.ToString("G", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture))
            .IsEqualTo(parsedChar);
      }
   }

   [Test]
   [Arguments(DayOfWeek.Monday, IsoDayOfWeek.Monday, DayOfWeekMask.Monday)]
   [Arguments(DayOfWeek.Tuesday, IsoDayOfWeek.Tuesday, DayOfWeekMask.Tuesday)]
   [Arguments(DayOfWeek.Wednesday, IsoDayOfWeek.Wednesday, DayOfWeekMask.Wednesday)]
   [Arguments(DayOfWeek.Thursday, IsoDayOfWeek.Thursday, DayOfWeekMask.Thursday)]
   [Arguments(DayOfWeek.Friday, IsoDayOfWeek.Friday, DayOfWeekMask.Friday)]
   [Arguments(DayOfWeek.Saturday, IsoDayOfWeek.Saturday, DayOfWeekMask.Saturday)]
   [Arguments(DayOfWeek.Sunday, IsoDayOfWeek.Sunday, DayOfWeekMask.Sunday)]
   public async Task IsoCalendarMathDayOfWeekConversionsAreBijective(
      DayOfWeek bclDow,
      IsoDayOfWeek isoDow,
      DayOfWeekMask mask)
   {
      await Assert.That(IsoCalendarMath.ToIsoDayOfWeek(bclDow)).IsEqualTo(isoDow);
      await Assert.That(IsoCalendarMath.ToBclDayOfWeek(isoDow)).IsEqualTo(bclDow);
      await Assert.That(IsoCalendarMath.ToDayOfWeekMask(isoDow)).IsEqualTo(mask);
   }

   [Test]
   [Arguments(1, 1, 1)]
   [Arguments(1, 12, 31)]
   [Arguments(400, 2, 29)]
   [Arguments(1582, 10, 15)]
   [Arguments(1900, 3, 1)]
   [Arguments(1969, 12, 31)]
   [Arguments(1970, 1, 1)]
   [Arguments(1999, 12, 31)]
   [Arguments(2000, 2, 29)]
   [Arguments(2024, 2, 29)]
   [Arguments(2026, 6, 15)]
   [Arguments(2100, 2, 28)]
   [Arguments(2400, 2, 29)]
   [Arguments(9999, 12, 31)]
   public async Task IsoCalendarMathCivilFromDaysAndDaysFromCivilMatchBclDateOnly(int year, int month, int day)
   {
      var dayNumber = IsoCalendarMath.DaysFromCivil(year, month, day);
      var bcl = new DateOnly(year, month, day);

      await Assert.That(dayNumber).IsEqualTo(bcl.DayNumber);
      IsoCalendarMath.CivilFromDays(dayNumber, out var y, out var m, out var d);
      await Assert.That(y).IsEqualTo(year);
      await Assert.That(m).IsEqualTo(month);
      await Assert.That(d).IsEqualTo(day);
      await Assert.That(IsoCalendarMath.GetDayOfYear(year, month, day)).IsEqualTo(bcl.DayOfYear);
      await Assert.That(IsoCalendarMath.ToBclDayOfWeek(IsoCalendarMath.GetDayOfWeek(dayNumber))).IsEqualTo(bcl.DayOfWeek);
   }

   [Test]
   [Arguments(2020, 53)]
   [Arguments(2021, 52)]
   [Arguments(2022, 52)]
   [Arguments(2023, 52)]
   [Arguments(2024, 52)]
   [Arguments(2025, 52)]
   [Arguments(2026, 53)]
   [Arguments(2027, 52)]
   public async Task IsoCalendarMathAllWeeksOfYearRoundTripEveryDay(int isoWeekYear, int expectedWeekCount)
   {
      await Assert.That(IsoCalendarMath.GetIsoWeeksInYear(isoWeekYear)).IsEqualTo(expectedWeekCount);

      for (var week = 1; week <= expectedWeekCount; week++)
      {
         for (var dow = IsoDayOfWeek.Monday; dow <= IsoDayOfWeek.Sunday; dow++)
         {
            await Assert.That(IsoCalendarMath.TryGetDayNumberFromIsoWeek(isoWeekYear, week, dow, out var dn)).IsTrue();
            IsoCalendarMath.GetIsoWeek(dn, out var roundYear, out var roundWeek);
            await Assert.That(roundYear).IsEqualTo(isoWeekYear);
            await Assert.That(roundWeek).IsEqualTo(week);
            await Assert.That(IsoCalendarMath.GetDayOfWeek(dn)).IsEqualTo(dow);
         }
      }

      await Assert.That(IsoCalendarMath.TryGetDayNumberFromIsoWeek(isoWeekYear, expectedWeekCount + 1, IsoDayOfWeek.Monday, out _)).IsFalse();
      await Assert.That(IsoCalendarMath.TryGetDayNumberFromIsoWeek(isoWeekYear, 0, IsoDayOfWeek.Monday, out _)).IsFalse();
   }

   [Test]
   [Arguments(IsoDayOfWeek.Monday)]
   [Arguments(IsoDayOfWeek.Tuesday)]
   [Arguments(IsoDayOfWeek.Wednesday)]
   [Arguments(IsoDayOfWeek.Thursday)]
   [Arguments(IsoDayOfWeek.Friday)]
   [Arguments(IsoDayOfWeek.Saturday)]
   [Arguments(IsoDayOfWeek.Sunday)]
   public async Task FastEnumIsoDayOfWeekRoundTripsFastStringAndParsing(IsoDayOfWeek value)
   {
      var text = value.ToFastString();
      await Assert.That(text).IsEqualTo(value.ToString());
      await Assert.That(Enum.IsDefined(value)).IsTrue();
      await Assert.That(Enum.TryParse<IsoDayOfWeek>(text.AsSpan(), out var parsed)).IsTrue();
      await Assert.That(parsed).IsEqualTo(value);
   }

   [Test]
   [Arguments(IsoMonth.January)]
   [Arguments(IsoMonth.February)]
   [Arguments(IsoMonth.March)]
   [Arguments(IsoMonth.April)]
   [Arguments(IsoMonth.May)]
   [Arguments(IsoMonth.June)]
   [Arguments(IsoMonth.July)]
   [Arguments(IsoMonth.August)]
   [Arguments(IsoMonth.September)]
   [Arguments(IsoMonth.October)]
   [Arguments(IsoMonth.November)]
   [Arguments(IsoMonth.December)]
   public async Task FastEnumIsoMonthRoundTripsFastStringAndParsing(IsoMonth value)
   {
      var text = value.ToFastString();
      await Assert.That(text).IsEqualTo(value.ToString());
      await Assert.That(Enum.IsDefined(value)).IsTrue();
      await Assert.That(Enum.TryParse<IsoMonth>(text.AsSpan(), out var parsed)).IsTrue();
      await Assert.That(parsed).IsEqualTo(value);
   }

   [Test]
   [Arguments(TimeErrorCode.None)]
   [Arguments(TimeErrorCode.OutOfRange)]
   [Arguments(TimeErrorCode.Overflow)]
   [Arguments(TimeErrorCode.DivisionByZero)]
   [Arguments(TimeErrorCode.InvalidFormat)]
   [Arguments(TimeErrorCode.InvalidDate)]
   [Arguments(TimeErrorCode.InvalidTime)]
   [Arguments(TimeErrorCode.InvalidOffset)]
   [Arguments(TimeErrorCode.InvalidTimeZone)]
   [Arguments(TimeErrorCode.SkippedTime)]
   [Arguments(TimeErrorCode.AmbiguousTime)]
   [Arguments(TimeErrorCode.InvalidInterval)]
   [Arguments(TimeErrorCode.InvalidPeriod)]
   [Arguments(TimeErrorCode.InvalidRecurrence)]
   [Arguments(TimeErrorCode.InvalidCronExpression)]
   [Arguments(TimeErrorCode.ZoneMismatch)]
   [Arguments(TimeErrorCode.InvalidArgument)]
   [Arguments(TimeErrorCode.ClockDriftExceeded)]
   public async Task FastEnumTimeErrorCodeRoundTripsFastStringAndParsing(TimeErrorCode value)
   {
      var text = value.ToFastString();
      await Assert.That(text).IsEqualTo(value.ToString());
      await Assert.That(Enum.IsDefined(value)).IsTrue();
      await Assert.That(Enum.TryParse<TimeErrorCode>(text.AsSpan(), out var parsed)).IsTrue();
      await Assert.That(parsed).IsEqualTo(value);
   }

   [Test]
   [Arguments(TransitionResolveMode.Strict)]
   [Arguments(TransitionResolveMode.Lenient)]
   [Arguments(TransitionResolveMode.ReturnEarlier)]
   [Arguments(TransitionResolveMode.ReturnLater)]
   [Arguments(TransitionResolveMode.ShiftForward)]
   [Arguments(TransitionResolveMode.ReturnEndOfIntervalBefore)]
   public async Task FastEnumTransitionResolveModeRoundTripsFastStringAndParsing(TransitionResolveMode value)
   {
      var text = value.ToFastString();
      await Assert.That(text).IsEqualTo(value.ToString());
      await Assert.That(Enum.IsDefined(value)).IsTrue();
      await Assert.That(Enum.TryParse<TransitionResolveMode>(text.AsSpan(), out var parsed)).IsTrue();
      await Assert.That(parsed).IsEqualTo(value);
   }

   [Test]
   [Arguments(ObservedRule.None)]
   [Arguments(ObservedRule.NearestWeekday)]
   [Arguments(ObservedRule.NextMonday)]
   [Arguments(ObservedRule.PreviousFriday)]
   public async Task FastEnumObservedRuleRoundTripsFastStringAndParsing(ObservedRule value)
   {
      var text = value.ToFastString();
      await Assert.That(text).IsEqualTo(value.ToString());
      await Assert.That(Enum.IsDefined(value)).IsTrue();
      await Assert.That(Enum.TryParse<ObservedRule>(text.AsSpan(), out var parsed)).IsTrue();
      await Assert.That(parsed).IsEqualTo(value);
   }

   [Test]
   [Arguments(RecurrenceFrequency.Minutely)]
   [Arguments(RecurrenceFrequency.Hourly)]
   [Arguments(RecurrenceFrequency.Daily)]
   [Arguments(RecurrenceFrequency.Weekly)]
   [Arguments(RecurrenceFrequency.Monthly)]
   [Arguments(RecurrenceFrequency.Yearly)]
   public async Task FastEnumRecurrenceFrequencyRoundTripsFastStringAndParsing(RecurrenceFrequency value)
   {
      var text = value.ToFastString();
      await Assert.That(text).IsEqualTo(value.ToString());
      await Assert.That(Enum.IsDefined(value)).IsTrue();
      await Assert.That(Enum.TryParse<RecurrenceFrequency>(text.AsSpan(), out var parsed)).IsTrue();
      await Assert.That(parsed).IsEqualTo(value);
   }

   [Test]
   [Arguments(LocalMappingKind.Skipped)]
   [Arguments(LocalMappingKind.Unambiguous)]
   [Arguments(LocalMappingKind.Ambiguous)]
   public async Task FastEnumLocalMappingKindRoundTripsFastStringAndParsing(LocalMappingKind value)
   {
      var text = value.ToFastString();
      await Assert.That(text).IsEqualTo(value.ToString());
      await Assert.That(Enum.IsDefined(value)).IsTrue();
      await Assert.That(Enum.TryParse<LocalMappingKind>(text.AsSpan(), out var parsed)).IsTrue();
      await Assert.That(parsed).IsEqualTo(value);
   }

   [Test]
   [Arguments(TimeOperationKind.ZoneLookup)]
   [Arguments(TimeOperationKind.LocalMappingResolution)]
   [Arguments(TimeOperationKind.CronEvaluation)]
   [Arguments(TimeOperationKind.RecurrenceEvaluation)]
   [Arguments(TimeOperationKind.BusinessDayCalculation)]
   [Arguments(TimeOperationKind.ClockDriftCheck)]
   [Arguments(TimeOperationKind.RequestTimeZoneResolution)]
   public async Task FastEnumTimeOperationKindRoundTripsFastStringAndParsing(TimeOperationKind value)
   {
      var text = value.ToFastString();
      await Assert.That(text).IsEqualTo(value.ToString());
      await Assert.That(Enum.IsDefined(value)).IsTrue();
      await Assert.That(Enum.TryParse<TimeOperationKind>(text.AsSpan(), out var parsed)).IsTrue();
      await Assert.That(parsed).IsEqualTo(value);
   }

   [Test]
   public async Task TimeErrorFactoriesPopulateAllExpectedCodesAndDetails()
   {
      await Assert.That(TimeError.OutOfRange("m", "d").Code).IsEqualTo(TimeErrorCode.OutOfRange);
      await Assert.That(TimeError.Overflow("m", "d").Code).IsEqualTo(TimeErrorCode.Overflow);
      await Assert.That(TimeError.DivisionByZero("m", "d").Code).IsEqualTo(TimeErrorCode.DivisionByZero);
      await Assert.That(TimeError.InvalidFormat("m", "d").Code).IsEqualTo(TimeErrorCode.InvalidFormat);
      await Assert.That(TimeError.InvalidDate("m", "d").Code).IsEqualTo(TimeErrorCode.InvalidDate);
      await Assert.That(TimeError.InvalidTime("m", "d").Code).IsEqualTo(TimeErrorCode.InvalidTime);
      await Assert.That(TimeError.InvalidOffset("m", "d").Code).IsEqualTo(TimeErrorCode.InvalidOffset);
      await Assert.That(TimeError.InvalidTimeZone("m", "d").Code).IsEqualTo(TimeErrorCode.InvalidTimeZone);
      await Assert.That(TimeError.SkippedTime("m", "d").Code).IsEqualTo(TimeErrorCode.SkippedTime);
      await Assert.That(TimeError.AmbiguousTime("m", "d").Code).IsEqualTo(TimeErrorCode.AmbiguousTime);
      await Assert.That(TimeError.InvalidInterval("m", "d").Code).IsEqualTo(TimeErrorCode.InvalidInterval);
      await Assert.That(TimeError.InvalidPeriod("m", "d").Code).IsEqualTo(TimeErrorCode.InvalidPeriod);
      await Assert.That(TimeError.InvalidRecurrence("m", "d").Code).IsEqualTo(TimeErrorCode.InvalidRecurrence);
      await Assert.That(TimeError.InvalidCronExpression("m", "d").Code).IsEqualTo(TimeErrorCode.InvalidCronExpression);
      await Assert.That(TimeError.ZoneMismatch("m", "d").Code).IsEqualTo(TimeErrorCode.ZoneMismatch);
      await Assert.That(TimeError.InvalidArgument("m", "d").Code).IsEqualTo(TimeErrorCode.InvalidArgument);
      await Assert.That(TimeError.ClockDriftExceeded("m", "d").Code).IsEqualTo(TimeErrorCode.ClockDriftExceeded);
   }

   [Test]
   public async Task TimeZoneIdDefaultsComparisonHashCodeAndUtf8RoundTripHold()
   {
      var def = default(TimeZoneId);
      await Assert.That(def.Value).IsEqualTo("UTC");
      await Assert.That(def.HasExplicitValue).IsFalse();
      await Assert.That(def).IsEqualTo(TimeZoneId.Utc);
      await Assert.That(def.GetHashCode()).IsEqualTo(TimeZoneId.Utc.GetHashCode());
      await Assert.That(def.CompareTo(TimeZoneId.Utc)).IsEqualTo(0);

      var berlin = new TimeZoneId("Europe/Berlin");
      await Assert.That(berlin.HasExplicitValue).IsTrue();
      await Assert.That(berlin.CompareTo(TimeZoneId.Utc) < 0).IsTrue();
      await Assert.That(TimeZoneId.Parse(Encoding.UTF8.GetBytes("Europe/Berlin"), CultureInfo.InvariantCulture)).IsEqualTo(berlin);
      await Assert.That(TimeZoneId.TryParse(Encoding.UTF8.GetBytes("../bad"), CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(TimeZoneId.TryCreate(new string('A', TimeZoneId.MaxLength + 1).AsSpan()).Failed).IsTrue();
      await Assert.That(TimeZoneId.TryCreate(new string('A', TimeZoneId.MaxLength).AsSpan()).HasValue).IsTrue();
   }
}
