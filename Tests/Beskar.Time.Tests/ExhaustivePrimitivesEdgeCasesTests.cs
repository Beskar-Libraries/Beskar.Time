using System.Globalization;
using System.Text;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Tests;

public sealed class ExhaustivePrimitivesEdgeCasesTests
{
   [Test]
   public async Task LocalDateMatchesBclDateOnlyAcrossFullTwoHundredYearSweepAndBoundaryYears()
   {
      var start = new DateOnly(1900, 1, 1);
      var end = new DateOnly(2100, 12, 31);
      var current = start;
      var count = 0;

      while (current <= end)
      {
         var ld = new LocalDate(current.Year, current.Month, current.Day);
         var (y, m, d) = ld;

         if (ld.DayNumber != current.DayNumber
             || y != current.Year
             || m != current.Month
             || d != current.Day
             || ld.DayOfYear != current.DayOfYear
             || IsoCalendarMath.ToBclDayOfWeek(ld.DayOfWeek) != current.DayOfWeek)
         {
            throw new InvalidOperationException($"Calendar mismatch at {current:O}.");
         }

         current = current.AddDays(1);
         count++;
      }

      await Assert.That(count).IsEqualTo(73_414);

      LocalDate[] boundaries =
      [
         LocalDate.MinValue,
         new LocalDate(1, 12, 31),
         new LocalDate(4, 2, 29),
         new LocalDate(1969, 12, 31),
         LocalDate.UnixEpoch,
         new LocalDate(9996, 2, 29),
         LocalDate.MaxValue
      ];

      for (var i = 0; i < boundaries.Length; i++)
      {
         var b = boundaries[i];
         var dOnly = b.ToDateOnly();
         await Assert.That(LocalDate.FromDateOnly(dOnly)).IsEqualTo(b);
         await Assert.That(LocalDate.FromYearAndDayOfYear(b.Year, b.DayOfYear)).IsEqualTo(b);
         await Assert.That(LocalDate.FromIsoWeek(b.IsoWeekYear, b.IsoWeekOfYear, b.DayOfWeek)).IsEqualTo(b);
      }
   }

   [Test]
   public async Task LocalDateValidatesErrorsFormatsAndAllNavigationMethods()
   {
      var invalid = LocalDate.TryCreate(2025, 2, 29);
      await Assert.That(invalid.Failed).IsTrue();
      await Assert.That(invalid.Error.Code).IsEqualTo(TimeErrorCode.InvalidDate);

      var valid = LocalDate.TryCreate(2024, 2, 29);
      await Assert.That(valid.HasValue).IsTrue();
      await Assert.That(valid.Success.IsoMonth).IsEqualTo(IsoMonth.February);

      await Assert.That(() => new LocalDate(2025, 2, 29)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => LocalDate.FromDayNumber(-1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => LocalDate.FromDayNumber(TimeConstants.MaxDayNumber + 1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => LocalDate.FromIsoWeek(2025, 53, IsoDayOfWeek.Monday)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => LocalDate.FromYearAndDayOfYear(2025, 366)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => LocalDate.NthDayOfWeekInMonth(2026, 2, IsoDayOfWeek.Monday, 5)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => LocalDate.NthDayOfWeekInMonth(2026, 2, IsoDayOfWeek.Monday, -5)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => LocalDate.NthDayOfWeekInMonth(2026, 2, IsoDayOfWeek.None, 1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => LocalDate.MaxValue.PlusDays(1)).ThrowsExactly<OverflowException>();
      await Assert.That(() => LocalDate.MinValue.PlusDays(-1)).ThrowsExactly<OverflowException>();
      await Assert.That(() => LocalDate.MaxValue.PlusMonths(1)).ThrowsExactly<OverflowException>();
      await Assert.That(() => new LocalDate(2026, 1, 1).Plus(Period.FromHours(1))).ThrowsExactly<ArgumentException>();

      var d = new LocalDate(2026, IsoMonth.May, 14);
      await Assert.That(d.StartOfYear()).IsEqualTo(new LocalDate(2026, 1, 1));
      await Assert.That(d.EndOfYear()).IsEqualTo(new LocalDate(2026, 12, 31));
      await Assert.That(d.OnOrBefore(IsoDayOfWeek.Monday)).IsEqualTo(new LocalDate(2026, 5, 11));
      await Assert.That(d.OnOrBefore(IsoDayOfWeek.Thursday)).IsEqualTo(d);
      await Assert.That(d.AtMidnight()).IsEqualTo(new LocalDateTime(2026, 5, 14, 0, 0, 0));
      await Assert.That(d.AtNoon()).IsEqualTo(new LocalDateTime(2026, 5, 14, 12, 0, 0));
      await Assert.That(d.DaysSince(new LocalDate(2026, 5, 10))).IsEqualTo(4);
      await Assert.That(d - new LocalDate(2026, 5, 10)).IsEqualTo(4);
      await Assert.That(LocalDate.Min(d, LocalDate.MinValue)).IsEqualTo(LocalDate.MinValue);
      await Assert.That(LocalDate.Max(d, LocalDate.MinValue)).IsEqualTo(d);
      await Assert.That(d.ToString("B", CultureInfo.InvariantCulture)).IsEqualTo("20260514");
      await Assert.That(d.ToYearMonth()).IsEqualTo(new YearMonth(2026, 5));
      await Assert.That(d.ToAnnualDate()).IsEqualTo(new AnnualDate(5, 14));
      await Assert.That(d.Minus(Period.FromDays(4))).IsEqualTo(new LocalDate(2026, 5, 10));
      await Assert.That(d + Period.FromWeeks(1)).IsEqualTo(new LocalDate(2026, 5, 21));
      await Assert.That(d - Period.FromWeeks(1)).IsEqualTo(new LocalDate(2026, 5, 7));

      var smallCharOk = TryFormatLocalDateSmallBuffer(d);
      await Assert.That(smallCharOk).IsFalse();
      await Assert.That(() => d.ToString("X", CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();
      await Assert.That(LocalDate.TryParse((string?)null, CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(LocalDate.TryParse("2026-13-01", CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(LocalDate.TryParse(Encoding.UTF8.GetBytes("2026-02-29"), CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(() => LocalDate.Parse("bad", CultureInfo.InvariantCulture)).ThrowsExactly<FormatException>();
   }

   [Test]
   public async Task LocalTimeValidatesBoundsWrappingFormatsAndPrecision()
   {
      var t = new LocalTime(23, 59, 58, 123, 456, 789);
      await Assert.That(t.Hour).IsEqualTo(23);
      await Assert.That(t.Minute).IsEqualTo(59);
      await Assert.That(t.Second).IsEqualTo(58);
      await Assert.That(t.Millisecond).IsEqualTo(123);
      await Assert.That(t.Microsecond).IsEqualTo(456);
      await Assert.That(t.Nanosecond).IsEqualTo(789);
      await Assert.That(t.NanosecondOfSecond).IsEqualTo(123_456_789);

      await Assert.That(t.PlusSeconds(3)).IsEqualTo(new LocalTime(0, 0, 1, 123, 456, 789));
      await Assert.That(LocalTime.Midnight.PlusHours(-1)).IsEqualTo(new LocalTime(23, 0, 0));
      await Assert.That(LocalTime.Midnight.PlusMinutes(-30)).IsEqualTo(new LocalTime(23, 30, 0));
      await Assert.That(LocalTime.Midnight.PlusMilliseconds(-500)).IsEqualTo(new LocalTime(23, 59, 59, 500));
      await Assert.That(LocalTime.Midnight.PlusMicroseconds(-1)).IsEqualTo(new LocalTime(23, 59, 59, 999, 999));

      var carried = new LocalTime(23, 0, 0).PlusWithDayCarry(Duration.FromHours(50), out var daysCarried);
      await Assert.That(carried).IsEqualTo(new LocalTime(1, 0, 0));
      await Assert.That(daysCarried).IsEqualTo(3L);

      var backCarried = new LocalTime(1, 0, 0).PlusWithDayCarry(Duration.FromHours(-26), out var backDays);
      await Assert.That(backCarried).IsEqualTo(new LocalTime(23, 0, 0));
      await Assert.That(backDays).IsEqualTo(-2L);

      await Assert.That(t.ToString("M", CultureInfo.InvariantCulture)).IsEqualTo("23:59");
      await Assert.That(t.ToString("S", CultureInfo.InvariantCulture)).IsEqualTo("23:59:58");
      await Assert.That(new LocalTime(8, 5, 1).ToString("O", CultureInfo.InvariantCulture)).IsEqualTo("08:05:01.000000000");
      await Assert.That(LocalTime.Parse("08:05", CultureInfo.InvariantCulture)).IsEqualTo(new LocalTime(8, 5, 0));
      await Assert.That(LocalTime.Parse("08:05:01,5", CultureInfo.InvariantCulture)).IsEqualTo(new LocalTime(8, 5, 1, 500));
      await Assert.That(LocalTime.TryParse("08:05:01.1234567890", CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(LocalTime.TryParse("24:00:00", CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(LocalTime.Min(LocalTime.Midnight, LocalTime.Noon)).IsEqualTo(LocalTime.Midnight);
      await Assert.That(LocalTime.Max(LocalTime.Midnight, LocalTime.Noon)).IsEqualTo(LocalTime.Noon);
      await Assert.That(LocalTime.TryCreate(25, 0).Failed).IsTrue();
      await Assert.That(() => LocalTime.FromNanosecondsSinceMidnight(-1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new LocalTime(24, 0)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new LocalTime(0, 60)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new LocalTime(0, 0, 60)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new LocalTime(0, 0, 0, 1000)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new LocalTime(0, 0, 0, 0, 1000)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new LocalTime(0, 0, 0, 0, 0, 1000)).ThrowsExactly<ArgumentOutOfRangeException>();
   }

   [Test]
   public async Task UtcOffsetAndDurationCoverAllFormatSpecifiersAndErrorBranches()
   {
      var lmt = UtcOffset.FromSeconds(-1_521);
      await Assert.That(lmt.Hours).IsEqualTo(0);
      await Assert.That(lmt.Minutes).IsEqualTo(-25);
      await Assert.That(lmt.Seconds).IsEqualTo(-21);
      await Assert.That(lmt.ToString("G", CultureInfo.InvariantCulture)).IsEqualTo("-00:25:21");
      await Assert.That(UtcOffset.Zero.ToString("Z", CultureInfo.InvariantCulture)).IsEqualTo("Z");
      await Assert.That(UtcOffset.FromHours(2).ToString("L", CultureInfo.InvariantCulture)).IsEqualTo("+02:00:00");
      await Assert.That(lmt.ToString("M", CultureInfo.InvariantCulture)).IsEqualTo("-00:25");
      await Assert.That(UtcOffset.Parse("+0530", CultureInfo.InvariantCulture)).IsEqualTo(UtcOffset.FromHoursAndMinutes(5, 30));
      await Assert.That(UtcOffset.Parse("-043015", CultureInfo.InvariantCulture)).IsEqualTo(UtcOffset.FromSeconds(-((4 * 3600) + (30 * 60) + 15)));
      await Assert.That(UtcOffset.Parse("+09", CultureInfo.InvariantCulture)).IsEqualTo(UtcOffset.FromHours(9));
      await Assert.That(UtcOffset.Parse("z", CultureInfo.InvariantCulture)).IsEqualTo(UtcOffset.Zero);
      await Assert.That(UtcOffset.TryParse("+18:01", CultureInfo.InvariantCulture, out _)).IsFalse();
      await Assert.That(UtcOffset.TryFromSeconds(TimeConstants.MaxOffsetSeconds + 1).Failed).IsTrue();
      await Assert.That(() => UtcOffset.FromHoursAndMinutes(1, -30)).ThrowsExactly<ArgumentException>();
      await Assert.That(() => UtcOffset.FromTimeSpan(TimeSpan.FromMilliseconds(500))).ThrowsExactly<ArgumentException>();
      await Assert.That((-UtcOffset.FromHours(2))).IsEqualTo(UtcOffset.FromHours(-2));
      await Assert.That(UtcOffset.FromHours(1) + UtcOffset.FromHours(2)).IsEqualTo(UtcOffset.FromHours(3));
      await Assert.That(UtcOffset.FromHours(3) - UtcOffset.FromHours(1)).IsEqualTo(UtcOffset.FromHours(2));

      var minDurationStr = Duration.MinValue.ToString("G", CultureInfo.InvariantCulture);
      await Assert.That(Duration.Parse(minDurationStr, CultureInfo.InvariantCulture)).IsEqualTo(Duration.MinValue);

      var roundtripDur = Duration.FromDays(2) + Duration.FromHours(3) + Duration.FromMinutes(4) + Duration.FromSeconds(5) + Duration.FromMilliseconds(500);
      await Assert.That(roundtripDur.ToString("R", CultureInfo.InvariantCulture)).IsEqualTo("2.03:04:05.5");
      await Assert.That(Duration.Zero.ToString("G", CultureInfo.InvariantCulture)).IsEqualTo("PT0S");
      await Assert.That(Duration.Parse("P2W", CultureInfo.InvariantCulture)).IsEqualTo(Duration.FromWeeks(2));
      await Assert.That(Duration.FromMicroseconds(1_500_000).TotalSeconds).IsEqualTo(1.5);
      await Assert.That(Duration.Min(Duration.Epsilon, Duration.Zero)).IsEqualTo(Duration.Zero);
      await Assert.That(Duration.Max(Duration.Epsilon, Duration.Zero)).IsEqualTo(Duration.Epsilon);
      await Assert.That(Duration.FromSeconds(10) * 3).IsEqualTo(Duration.FromSeconds(30));
      await Assert.That(3 * Duration.FromSeconds(10)).IsEqualTo(Duration.FromSeconds(30));
      await Assert.That(Duration.FromSeconds(30) / 3).IsEqualTo(Duration.FromSeconds(10));

      string[] badDurations = ["", "P", "PT", "P2DT", "P1Y", "P1.5D", "PT1.5H", "PT1.5M", "PT1M2H", "PT1S1S", "PT1.1234567890S", "10S"];

      for (var i = 0; i < badDurations.Length; i++)
      {
         await Assert.That(Duration.TryParseResult(badDurations[i].AsSpan()).Failed).IsTrue();
      }
   }

   [Test]
   public async Task InstantAndTimeZoneIdValidateBoundaryConditionsAndStrictGuards()
   {
      var inst = Instant.FromUnixTimeMicroseconds(-1_500_000);
      await Assert.That(inst).IsEqualTo(Instant.FromUtc(1969, 12, 31, 23, 59, 58, 500));
      await Assert.That(inst.ToUnixTimeMicroseconds()).IsEqualTo(-1_500_000L);
      await Assert.That(inst.ToUnixTimeMilliseconds()).IsEqualTo(-1_500L);
      await Assert.That(inst.ToString("S", CultureInfo.InvariantCulture)).IsEqualTo("1969-12-31T23:59:58Z");
      await Assert.That(inst.ToString("O", CultureInfo.InvariantCulture)).IsEqualTo("1969-12-31T23:59:58.500000000Z");

      var preEpochFloored = inst.FloorTo(Duration.FromSeconds(10));
      await Assert.That(preEpochFloored).IsEqualTo(Instant.FromUtc(1969, 12, 31, 23, 59, 50));

      var preEpochCeiled = inst.CeilingTo(Duration.FromSeconds(10));
      await Assert.That(preEpochCeiled).IsEqualTo(Instant.UnixEpoch);

      await Assert.That(() => Instant.FromDateTimeUtc(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified))).ThrowsExactly<ArgumentException>();
      await Assert.That(() => Instant.FromDateTimeUtc(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local))).ThrowsExactly<ArgumentException>();
      await Assert.That(() => Instant.MinValue.WithOffset(UtcOffset.FromHours(-1))).ThrowsExactly<OverflowException>();
      await Assert.That(() => Instant.MaxValue.WithOffset(UtcOffset.FromHours(1))).ThrowsExactly<OverflowException>();
      await Assert.That(() => inst.FloorTo(Duration.Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => inst.CeilingTo(Duration.FromSeconds(-1))).ThrowsExactly<ArgumentOutOfRangeException>();

      var underflowOdt = new LocalDateTime(1, 1, 1, 1, 0, 0).WithOffset(UtcOffset.FromHours(5));
      await Assert.That(underflowOdt.TryToInstant().Failed).IsTrue();
      await Assert.That(underflowOdt.TryToInstant().Error.Code).IsEqualTo(TimeErrorCode.OutOfRange);

      var overflowOdt = new LocalDateTime(9999, 12, 31, 23, 0, 0).WithOffset(UtcOffset.FromHours(-5));
      await Assert.That(overflowOdt.TryToInstant().Failed).IsTrue();

      await Assert.That(default(TimeZoneId).Value).IsEqualTo("UTC");
      await Assert.That(default(TimeZoneId).HasExplicitValue).IsFalse();
      await Assert.That(TimeZoneId.TryCreate("".AsSpan()).Failed).IsTrue();
      await Assert.That(TimeZoneId.TryCreate("/Europe/Berlin".AsSpan()).Failed).IsTrue();
      await Assert.That(TimeZoneId.TryCreate("Europe/Berlin/".AsSpan()).Failed).IsTrue();
      await Assert.That(TimeZoneId.TryCreate("Europe/../Etc".AsSpan()).Failed).IsTrue();
      await Assert.That(TimeZoneId.TryCreate("Europe/Berlin\nBad".AsSpan()).Failed).IsTrue();
      await Assert.That(TimeZoneId.TryCreate(new string('A', 129).AsSpan()).Failed).IsTrue();
   }

   private static bool TryFormatLocalDateSmallBuffer(LocalDate date)
   {
      Span<char> tiny = stackalloc char[4];
      return date.TryFormat(tiny, out _, "G".AsSpan(), CultureInfo.InvariantCulture);
   }
}
