using System.Globalization;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;

namespace Beskar.Time.Tests;

public sealed class LocalCalendarAndDateTypesMatrixTests
{
   [Test]
   [Arguments(1, false)]
   [Arguments(4, true)]
   [Arguments(100, false)]
   [Arguments(400, true)]
   [Arguments(1600, true)]
   [Arguments(1700, false)]
   [Arguments(1800, false)]
   [Arguments(1900, false)]
   [Arguments(1996, true)]
   [Arguments(2000, true)]
   [Arguments(2020, true)]
   [Arguments(2023, false)]
   [Arguments(2024, true)]
   [Arguments(2025, false)]
   [Arguments(2100, false)]
   [Arguments(2400, true)]
   [Arguments(9996, true)]
   [Arguments(9999, false)]
   public async Task IsoCalendarMathLeapYearAndDaysInYearFollowGregorianRules(int year, bool expectedLeap)
   {
      await Assert.That(IsoCalendarMath.IsLeapYear(year)).IsEqualTo(expectedLeap);
      await Assert.That(IsoCalendarMath.DaysInYear(year)).IsEqualTo(expectedLeap ? 366 : 365);
      await Assert.That(IsoCalendarMath.DaysInMonth(year, 2)).IsEqualTo(expectedLeap ? 29 : 28);
      await Assert.That(IsoCalendarMath.IsValidDate(year, 2, 29)).IsEqualTo(expectedLeap);
   }

   [Test]
   [Arguments(1, 31, 31)]
   [Arguments(2, 28, 29)]
   [Arguments(3, 31, 31)]
   [Arguments(4, 30, 30)]
   [Arguments(5, 31, 31)]
   [Arguments(6, 30, 30)]
   [Arguments(7, 31, 31)]
   [Arguments(8, 31, 31)]
   [Arguments(9, 30, 30)]
   [Arguments(10, 31, 31)]
   [Arguments(11, 30, 30)]
   [Arguments(12, 31, 31)]
   public async Task IsoCalendarMathDaysInMonthMatchesAllTwelveMonths(int month, int commonDays, int leapDays)
   {
      await Assert.That(IsoCalendarMath.DaysInMonth(2025, month)).IsEqualTo(commonDays);
      await Assert.That(IsoCalendarMath.DaysInMonth(2024, month)).IsEqualTo(leapDays);
      await Assert.That(new YearMonth(2025, month).DaysInMonth).IsEqualTo(commonDays);
      await Assert.That(new YearMonth(2024, month).DaysInMonth).IsEqualTo(leapDays);
   }

   [Test]
   [Arguments(2004, 12, 31, 2004, 53)]
   [Arguments(2005, 1, 1, 2004, 53)]
   [Arguments(2005, 1, 2, 2004, 53)]
   [Arguments(2005, 1, 3, 2005, 1)]
   [Arguments(2009, 12, 31, 2009, 53)]
   [Arguments(2010, 1, 3, 2009, 53)]
   [Arguments(2010, 1, 4, 2010, 1)]
   [Arguments(2015, 12, 31, 2015, 53)]
   [Arguments(2016, 1, 3, 2015, 53)]
   [Arguments(2016, 1, 4, 2016, 1)]
   [Arguments(2019, 12, 30, 2020, 1)]
   [Arguments(2020, 12, 31, 2020, 53)]
   [Arguments(2021, 1, 1, 2020, 53)]
   [Arguments(2021, 1, 3, 2020, 53)]
   [Arguments(2021, 1, 4, 2021, 1)]
   [Arguments(2025, 12, 29, 2026, 1)]
   [Arguments(2026, 12, 31, 2026, 53)]
   [Arguments(2027, 1, 3, 2026, 53)]
   [Arguments(2027, 1, 4, 2027, 1)]
   public async Task LocalDateIsoWeekRoundTripsAcrossFiftyTwoAndFiftyThreeWeekBoundaries(
      int year,
      int month,
      int day,
      int expectedIsoYear,
      int expectedIsoWeek)
   {
      var date = new LocalDate(year, month, day);

      await Assert.That(date.IsoWeekYear).IsEqualTo(expectedIsoYear);
      await Assert.That(date.IsoWeekOfYear).IsEqualTo(expectedIsoWeek);
      await Assert.That(LocalDate.FromIsoWeek(expectedIsoYear, expectedIsoWeek, date.DayOfWeek)).IsEqualTo(date);
   }

   [Test]
   [Arguments(1583, 4, 10)]
   [Arguments(1600, 4, 2)]
   [Arguments(1700, 4, 11)]
   [Arguments(1818, 3, 22)]
   [Arguments(1900, 4, 15)]
   [Arguments(1943, 4, 25)]
   [Arguments(1954, 4, 18)]
   [Arguments(1981, 4, 19)]
   [Arguments(2000, 4, 23)]
   [Arguments(2008, 3, 23)]
   [Arguments(2019, 4, 21)]
   [Arguments(2020, 4, 12)]
   [Arguments(2024, 3, 31)]
   [Arguments(2025, 4, 20)]
   [Arguments(2026, 4, 5)]
   [Arguments(2027, 3, 28)]
   [Arguments(2038, 4, 25)]
   [Arguments(2049, 4, 18)]
   [Arguments(2100, 3, 28)]
   [Arguments(2285, 3, 22)]
   [Arguments(2500, 4, 18)]
   public async Task LocalDateEasterSundayMatchesHistoricalAndFutureGregorianTables(int year, int month, int day)
   {
      var easter = LocalDate.EasterSunday(year);

      await Assert.That(easter).IsEqualTo(new LocalDate(year, month, day));
      await Assert.That(easter.DayOfWeek).IsEqualTo(IsoDayOfWeek.Sunday);
   }

   [Test]
   [Arguments(2024, 1, 31, 1, 2024, 2, 29)]
   [Arguments(2023, 1, 31, 1, 2023, 2, 28)]
   [Arguments(2024, 3, 31, -1, 2024, 2, 29)]
   [Arguments(2023, 3, 31, -1, 2023, 2, 28)]
   [Arguments(2024, 2, 29, 12, 2025, 2, 28)]
   [Arguments(2024, 2, 29, 48, 2028, 2, 29)]
   [Arguments(2024, 2, 29, -48, 2020, 2, 29)]
   [Arguments(2024, 8, 31, 1, 2024, 9, 30)]
   [Arguments(2026, 1, 15, 0, 2026, 1, 15)]
   [Arguments(2026, 12, 31, 1, 2027, 1, 31)]
   [Arguments(2026, 1, 31, -1, 2025, 12, 31)]
   public async Task LocalDatePlusMonthsClampsMonthEndsCorrectly(
      int year,
      int month,
      int day,
      int deltaMonths,
      int expectedYear,
      int expectedMonth,
      int expectedDay)
   {
      var result = new LocalDate(year, month, day).PlusMonths(deltaMonths);
      await Assert.That(result).IsEqualTo(new LocalDate(expectedYear, expectedMonth, expectedDay));
   }

   [Test]
   [Arguments(2000, 2, 29, 2024, 2, 28, 23)]
   [Arguments(2000, 2, 29, 2024, 2, 29, 24)]
   [Arguments(2000, 2, 29, 2025, 2, 28, 24)]
   [Arguments(2000, 2, 29, 2025, 3, 1, 25)]
   [Arguments(2000, 6, 15, 2000, 6, 15, 0)]
   [Arguments(2000, 6, 15, 2001, 6, 14, 0)]
   [Arguments(2000, 6, 15, 2001, 6, 15, 1)]
   [Arguments(2026, 6, 15, 2020, 6, 15, -6)]
   public async Task LocalDateAgeAtHandlesLeapBirthdaysAndExactBoundaries(
      int birthYear,
      int birthMonth,
      int birthDay,
      int refYear,
      int refMonth,
      int refDay,
      int expectedAge)
   {
      var birth = new LocalDate(birthYear, birthMonth, birthDay);
      var reference = new LocalDate(refYear, refMonth, refDay);

      await Assert.That(birth.AgeAt(reference)).IsEqualTo(expectedAge);
   }

   [Test]
   [Arguments(2026, 1, 1, 1, 1, 1, 3, 31)]
   [Arguments(2026, 4, 15, 2, 4, 1, 6, 30)]
   [Arguments(2026, 8, 20, 3, 7, 1, 9, 30)]
   [Arguments(2026, 12, 31, 4, 10, 1, 12, 31)]
   public async Task LocalDateQuarterStartAndEndHelpersAlignWithIsoQuarters(
      int year,
      int month,
      int day,
      int expectedQuarter,
      int startMonth,
      int startDay,
      int endMonth,
      int endDay)
   {
      var date = new LocalDate(year, month, day);

      await Assert.That(date.Quarter).IsEqualTo(expectedQuarter);
      await Assert.That(date.StartOfQuarter()).IsEqualTo(new LocalDate(year, startMonth, startDay));
      await Assert.That(date.EndOfQuarter()).IsEqualTo(new LocalDate(year, endMonth, endDay));
      await Assert.That(date.StartOfMonth()).IsEqualTo(new LocalDate(year, month, 1));
      await Assert.That(date.EndOfMonth()).IsEqualTo(new LocalDate(year, month, IsoCalendarMath.DaysInMonth(year, month)));
      await Assert.That(date.StartOfYear()).IsEqualTo(new LocalDate(year, 1, 1));
      await Assert.That(date.EndOfYear()).IsEqualTo(new LocalDate(year, 12, 31));
   }

   [Test]
   public async Task LocalDateNavigationValidationAndBclInteropCoverAllEdges()
   {
      var wednesday = new LocalDate(2026, 4, 1);
      await Assert.That(wednesday.DayOfWeek).IsEqualTo(IsoDayOfWeek.Wednesday);
      await Assert.That(wednesday.Next(IsoDayOfWeek.Wednesday)).IsEqualTo(new LocalDate(2026, 4, 8));
      await Assert.That(wednesday.Previous(IsoDayOfWeek.Wednesday)).IsEqualTo(new LocalDate(2026, 3, 25));
      await Assert.That(wednesday.OnOrAfter(IsoDayOfWeek.Wednesday)).IsEqualTo(wednesday);
      await Assert.That(wednesday.OnOrBefore(IsoDayOfWeek.Wednesday)).IsEqualTo(wednesday);
      await Assert.That(wednesday.OnOrAfter(IsoDayOfWeek.Friday)).IsEqualTo(new LocalDate(2026, 4, 3));
      await Assert.That(wednesday.OnOrBefore(IsoDayOfWeek.Monday)).IsEqualTo(new LocalDate(2026, 3, 30));

      await Assert.That(LocalDate.NthDayOfWeekInMonth(2026, 11, IsoDayOfWeek.Thursday, 4)).IsEqualTo(new LocalDate(2026, 11, 26));
      await Assert.That(LocalDate.NthDayOfWeekInMonth(2026, 5, IsoDayOfWeek.Monday, -1)).IsEqualTo(new LocalDate(2026, 5, 25));
      await Assert.That(() => LocalDate.NthDayOfWeekInMonth(2026, 2, IsoDayOfWeek.Monday, 5)).ThrowsExactly<ArgumentOutOfRangeException>();

      await Assert.That(LocalDate.FromYearAndDayOfYear(2024, 366)).IsEqualTo(new LocalDate(2024, 12, 31));
      await Assert.That(() => LocalDate.FromYearAndDayOfYear(2025, 366)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(LocalDate.TryCreate(2025, 2, 29).Failed).IsTrue();
      await Assert.That(LocalDate.TryCreate(2024, 2, 29).HasValue).IsTrue();
      await Assert.That(() => LocalDate.MaxValue.PlusDays(1)).ThrowsExactly<OverflowException>();
      await Assert.That(() => LocalDate.MinValue.PlusDays(-1)).ThrowsExactly<OverflowException>();
      await Assert.That(() => LocalDate.FromDayNumber(-1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => LocalDate.FromDayNumber(TimeConstants.MaxDayNumber + 1)).ThrowsExactly<ArgumentOutOfRangeException>();

      var dateOnly = new DateOnly(2026, 7, 4);
      await Assert.That(dateOnly.ToLocalDate().ToDateOnly()).IsEqualTo(dateOnly);
      await Assert.That(LocalDate.FromDateTime(new DateTime(2026, 7, 4, 15, 30, 0))).IsEqualTo(new LocalDate(2026, 7, 4));
      await Assert.That(new LocalDate(2026, IsoMonth.July, 4).IsoMonth).IsEqualTo(IsoMonth.July);
      await Assert.That(wednesday.AtMidnight()).IsEqualTo(new LocalDateTime(2026, 4, 1, 0, 0, 0));
      await Assert.That(wednesday.AtNoon()).IsEqualTo(new LocalDateTime(2026, 4, 1, 12, 0, 0));
      await Assert.That(wednesday.DaysSince(new LocalDate(2026, 3, 25))).IsEqualTo(7);
      await Assert.That(wednesday - new LocalDate(2026, 3, 25)).IsEqualTo(7);
      await Assert.That(LocalDate.Min(LocalDate.MinValue, LocalDate.MaxValue)).IsEqualTo(LocalDate.MinValue);
      await Assert.That(LocalDate.Max(LocalDate.MinValue, LocalDate.MaxValue)).IsEqualTo(LocalDate.MaxValue);
   }

   [Test]
   [Arguments(0, 0, 0, 0, 0, 0, 0L)]
   [Arguments(12, 0, 0, 0, 0, 0, 43_200_000_000_000L)]
   [Arguments(23, 59, 59, 999, 999, 999, 86_399_999_999_999L)]
   [Arguments(1, 2, 3, 4, 5, 6, 3_723_004_005_006L)]
   public async Task LocalTimeComponentsAndNanosecondOfDayAreExact(
      int h,
      int m,
      int s,
      int ms,
      int us,
      int ns,
      long expectedNanoOfDay)
   {
      var t = new LocalTime(h, m, s, ms, us, ns);

      await Assert.That(t.Hour).IsEqualTo(h);
      await Assert.That(t.Minute).IsEqualTo(m);
      await Assert.That(t.Second).IsEqualTo(s);
      await Assert.That(t.Millisecond).IsEqualTo(ms);
      await Assert.That(t.Microsecond).IsEqualTo(us);
      await Assert.That(t.Nanosecond).IsEqualTo(ns);
      await Assert.That(t.NanosecondOfDay).IsEqualTo(expectedNanoOfDay);
      await Assert.That(LocalTime.FromNanosecondsSinceMidnight(expectedNanoOfDay)).IsEqualTo(t);
   }

   [Test]
   [Arguments(23, 30, 0, 1, 0, 30, 0, 1L)]
   [Arguments(0, 15, 0, -1, 23, 15, 0, -1L)]
   [Arguments(12, 0, 0, 48, 12, 0, 0, 2L)]
   [Arguments(12, 0, 0, -48, 12, 0, 0, -2L)]
   [Arguments(23, 59, 59, 0, 23, 59, 59, 0L)]
   public async Task LocalTimePlusWithDayCarryTracksMultiDayRollovers(
      int startH,
      int startM,
      int startS,
      int addHours,
      int expH,
      int expM,
      int expS,
      long expectedCarry)
   {
      var start = new LocalTime(startH, startM, startS);
      var result = start.PlusWithDayCarry(Duration.FromHours(addHours), out var daysCarried);

      await Assert.That(result).IsEqualTo(new LocalTime(expH, expM, expS));
      await Assert.That(daysCarried).IsEqualTo(expectedCarry);
      await Assert.That(start.PlusHours(addHours)).IsEqualTo(result);
   }

   [Test]
   [Arguments(-1, 0, 0, 0)]
   [Arguments(24, 0, 0, 0)]
   [Arguments(0, -1, 0, 0)]
   [Arguments(0, 60, 0, 0)]
   [Arguments(0, 0, -1, 0)]
   [Arguments(0, 0, 60, 0)]
   [Arguments(0, 0, 0, -1)]
   [Arguments(0, 0, 0, 1_000_000_000)]
   public async Task LocalTimeTryCreateRejectsInvalidComponents(int h, int m, int s, int ns)
   {
      await Assert.That(LocalTime.TryCreate(h, m, s, ns).Failed).IsTrue();
   }

   [Test]
   public async Task LocalTimeWrapAroundHelpersAndTimeOnlyInteropHold()
   {
      var t = new LocalTime(23, 59, 59);
      await Assert.That(t.PlusSeconds(1)).IsEqualTo(LocalTime.Midnight);
      await Assert.That(LocalTime.Midnight.PlusSeconds(-1)).IsEqualTo(new LocalTime(23, 59, 59));
      await Assert.That(LocalTime.Midnight.PlusMinutes(-1)).IsEqualTo(new LocalTime(23, 59, 0));
      await Assert.That(LocalTime.Midnight.PlusMilliseconds(-1)).IsEqualTo(new LocalTime(23, 59, 59, 999));
      await Assert.That(LocalTime.Midnight.PlusMicroseconds(-1)).IsEqualTo(new LocalTime(23, 59, 59, 999, 999));
      await Assert.That(LocalTime.Midnight.PlusNanoseconds(-1)).IsEqualTo(LocalTime.MaxValue);
      await Assert.That(LocalTime.Noon - LocalTime.Midnight).IsEqualTo(12.Hours());
      await Assert.That(LocalTime.Midnight - LocalTime.Noon).IsEqualTo(Duration.FromHours(-12));

      var timeOnly = new TimeOnly(16, 45, 30, 123, 456);
      await Assert.That(timeOnly.ToLocalTime().ToTimeOnly()).IsEqualTo(timeOnly);
      await Assert.That(() => LocalTime.FromNanosecondsSinceMidnight(-1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => LocalTime.FromNanosecondsSinceMidnight(TimeConstants.NanosecondsPerDay)).ThrowsExactly<ArgumentOutOfRangeException>();
   }

   [Test]
   public async Task LocalDateTimeArithmeticBoundariesAndInteropHold()
   {
      var ldt = new LocalDateTime(2024, 2, 28, 23, 30, 0);
      await Assert.That(ldt.PlusHours(1)).IsEqualTo(new LocalDateTime(2024, 2, 29, 0, 30, 0));
      await Assert.That(ldt.PlusDays(1)).IsEqualTo(new LocalDateTime(2024, 2, 29, 23, 30, 0));
      await Assert.That(ldt.PlusWeeks(1)).IsEqualTo(new LocalDateTime(2024, 3, 6, 23, 30, 0));
      await Assert.That(ldt.PlusMonths(1)).IsEqualTo(new LocalDateTime(2024, 3, 28, 23, 30, 0));
      await Assert.That(ldt.PlusYears(1)).IsEqualTo(new LocalDateTime(2025, 2, 28, 23, 30, 0));
      await Assert.That(ldt.PlusMinutes(30)).IsEqualTo(new LocalDateTime(2024, 2, 29, 0, 0, 0));
      await Assert.That(ldt.PlusSeconds(1800)).IsEqualTo(new LocalDateTime(2024, 2, 29, 0, 0, 0));
      await Assert.That(ldt.PlusNanoseconds(-1)).IsEqualTo(new LocalDateTime(2024, 2, 28, 23, 29, 59, 999, 999, 999));

      var dt = ldt.ToDateTimeUnspecified();
      await Assert.That(dt.Kind).IsEqualTo(DateTimeKind.Unspecified);
      await Assert.That(dt.ToLocalDateTime()).IsEqualTo(ldt);
      await Assert.That(ldt.WithDate(new LocalDate(2026, 1, 1))).IsEqualTo(new LocalDateTime(2026, 1, 1, 23, 30, 0));
      await Assert.That(ldt.WithTime(LocalTime.Noon)).IsEqualTo(new LocalDateTime(2024, 2, 28, 12, 0, 0));
      await Assert.That(() => LocalDateTime.MaxValue + Duration.Epsilon).ThrowsExactly<OverflowException>();
      await Assert.That(() => LocalDateTime.MinValue - Duration.Epsilon).ThrowsExactly<OverflowException>();
      await Assert.That(LocalDateTime.Min(LocalDateTime.MinValue, LocalDateTime.MaxValue)).IsEqualTo(LocalDateTime.MinValue);
      await Assert.That(LocalDateTime.Max(LocalDateTime.MinValue, LocalDateTime.MaxValue)).IsEqualTo(LocalDateTime.MaxValue);
   }

   [Test]
   [Arguments(2026, 1, 1, 2026, 2)]
   [Arguments(2026, 12, 1, 2027, 1)]
   [Arguments(2026, 1, -1, 2025, 12)]
   [Arguments(2024, 2, 24, 2026, 2)]
   [Arguments(1, 1, 0, 1, 1)]
   [Arguments(9999, 12, 0, 9999, 12)]
   public async Task YearMonthArithmeticEncodingAndIntervalsAreExact(
      int year,
      int month,
      int deltaMonths,
      int expYear,
      int expMonth)
   {
      var ym = new YearMonth(year, month);
      var shifted = ym.PlusMonths(deltaMonths);
      var expected = new YearMonth(expYear, expMonth);

      await Assert.That(shifted).IsEqualTo(expected);
      await Assert.That(shifted - ym).IsEqualTo(deltaMonths);
      await Assert.That(YearMonth.FromYearMonthInt(ym.ToYearMonthInt())).IsEqualTo(ym);
      await Assert.That(ym.ToDateInterval()).IsEqualTo(new DateInterval(ym.StartDate, ym.EndDate));
      await Assert.That(ym.OnDayOfMonth(1)).IsEqualTo(ym.StartDate);
      await Assert.That(ym.OnDayOfMonth(ym.DaysInMonth)).IsEqualTo(ym.EndDate);
   }

   [Test]
   public async Task YearMonthAndAnnualDateBoundariesAndClampingWork()
   {
      await Assert.That(() => new YearMonth(0, 1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new YearMonth(10000, 1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new YearMonth(2026, 0)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new YearMonth(2026, 13)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => YearMonth.MaxValue.PlusMonths(1)).ThrowsExactly<OverflowException>();
      await Assert.That(() => YearMonth.MinValue.PlusMonths(-1)).ThrowsExactly<OverflowException>();
      await Assert.That(new YearMonth(2026, IsoMonth.May).PlusYears(2)).IsEqualTo(new YearMonth(2028, 5));

      var leap = new AnnualDate(2, 29);
      await Assert.That(leap.IsValidYear(2024)).IsTrue();
      await Assert.That(leap.IsValidYear(2025)).IsFalse();
      await Assert.That(leap.InYear(2024)).IsEqualTo(new LocalDate(2024, 2, 29));
      await Assert.That(() => leap.InYear(2025)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(leap.InYearClamped(2025)).IsEqualTo(new LocalDate(2025, 2, 28));
      await Assert.That(leap.InYearClamped(2024)).IsEqualTo(new LocalDate(2024, 2, 29));
      await Assert.That(AnnualDate.FromMonthDayInt(leap.ToMonthDayInt())).IsEqualTo(leap);
      await Assert.That(new AnnualDate(IsoMonth.December, 31) > leap).IsTrue();
      await Assert.That(() => new AnnualDate(2, 30)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new AnnualDate(4, 31)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new AnnualDate(13, 1)).ThrowsExactly<ArgumentOutOfRangeException>();
   }
}
