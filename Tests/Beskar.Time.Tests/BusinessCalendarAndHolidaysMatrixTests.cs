using Beskar.Time.Calendars;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Tests;

public sealed class BusinessCalendarAndHolidaysMatrixTests
{
   [Test]
   [Arguments(2022, 1, 1, ObservedRule.None, 2022, 1, 1)]
   [Arguments(2022, 1, 1, ObservedRule.NearestWeekday, 2021, 12, 31)]
   [Arguments(2022, 1, 1, ObservedRule.NextMonday, 2022, 1, 3)]
   [Arguments(2022, 1, 1, ObservedRule.PreviousFriday, 2021, 12, 31)]
   [Arguments(2023, 1, 1, ObservedRule.None, 2023, 1, 1)]
   [Arguments(2023, 1, 1, ObservedRule.NearestWeekday, 2023, 1, 2)]
   [Arguments(2023, 1, 1, ObservedRule.NextMonday, 2023, 1, 2)]
   [Arguments(2023, 1, 1, ObservedRule.PreviousFriday, 2022, 12, 30)]
   [Arguments(2023, 12, 31, ObservedRule.NearestWeekday, 2024, 1, 1)]
   [Arguments(2023, 12, 31, ObservedRule.NextMonday, 2024, 1, 1)]
   [Arguments(2023, 12, 31, ObservedRule.PreviousFriday, 2023, 12, 29)]
   [Arguments(2026, 7, 4, ObservedRule.NearestWeekday, 2026, 7, 3)]
   [Arguments(2026, 7, 4, ObservedRule.NextMonday, 2026, 7, 6)]
   [Arguments(2026, 12, 25, ObservedRule.NearestWeekday, 2026, 12, 25)]
   public async Task HolidayRuleFixedAppliesObservedRuleAcrossWeekendAndYearBoundaries(
      int year,
      int month,
      int day,
      ObservedRule observedRule,
      int expYear,
      int expMonth,
      int expDay)
   {
      var rule = HolidayRule.Fixed("TestHoliday", new AnnualDate(month, day), observedRule);
      var resolved = rule.ResolveForYear(year);

      await Assert.That(resolved).IsEqualTo(new LocalDate(expYear, expMonth, expDay));
   }

   [Test]
   [Arguments(2026, 1, IsoDayOfWeek.Monday, 3, 2026, 1, 19)]
   [Arguments(2026, 5, IsoDayOfWeek.Monday, -1, 2026, 5, 25)]
   [Arguments(2026, 9, IsoDayOfWeek.Monday, 1, 2026, 9, 7)]
   [Arguments(2026, 11, IsoDayOfWeek.Thursday, 4, 2026, 11, 26)]
   [Arguments(2026, 1, IsoDayOfWeek.Thursday, 5, 2026, 1, 29)]
   [Arguments(2026, 1, IsoDayOfWeek.Thursday, -5, 2026, 1, 1)]
   public async Task HolidayRuleFloatingResolvesPositiveAndNegativeOccurrences(
      int year,
      int month,
      IsoDayOfWeek dow,
      int occurrence,
      int expYear,
      int expMonth,
      int expDay)
   {
      var rule = HolidayRule.Floating("Floating", month, dow, occurrence);
      var resolved = rule.ResolveForYear(year);

      await Assert.That(resolved).IsEqualTo(new LocalDate(expYear, expMonth, expDay));
   }

   [Test]
   [Arguments(2024, -2, 2024, 3, 29)]
   [Arguments(2024, 1, 2024, 4, 1)]
   [Arguments(2024, 39, 2024, 5, 9)]
   [Arguments(2024, 50, 2024, 5, 20)]
   [Arguments(2025, -2, 2025, 4, 18)]
   [Arguments(2025, 1, 2025, 4, 21)]
   [Arguments(2026, -2, 2026, 4, 3)]
   [Arguments(2026, 1, 2026, 4, 6)]
   [Arguments(2026, 39, 2026, 5, 14)]
   [Arguments(2026, 50, 2026, 5, 25)]
   public async Task HolidayRuleEasterOffsetResolvesChristianMoveableFeasts(
      int year,
      int offsetDays,
      int expYear,
      int expMonth,
      int expDay)
   {
      var rule = HolidayRule.EasterOffset("EasterRelative", offsetDays);
      await Assert.That(rule.ResolveForYear(year)).IsEqualTo(new LocalDate(expYear, expMonth, expDay));
   }

   [Test]
   public async Task HolidayRuleEdgeCasesFirstLastYearBoundsAndValidationWork()
   {
      var leapHoliday = HolidayRule.Fixed("LeapDay", new AnnualDate(2, 29));
      await Assert.That(leapHoliday.ResolveForYear(2024)).IsEqualTo(new LocalDate(2024, 2, 29));
      await Assert.That(leapHoliday.ResolveForYear(2025)).IsNull();

      var fifthFebMonday = HolidayRule.Floating("FifthFebMon", 2, IsoDayOfWeek.Monday, 5);
      await Assert.That(fifthFebMonday.ResolveForYear(2026)).IsNull();

      var negFifthFebMonday = HolidayRule.Floating("NegFifthFebMon", 2, IsoDayOfWeek.Monday, -5);
      await Assert.That(negFifthFebMonday.ResolveForYear(2026)).IsNull();

      var bounded = HolidayRule.Fixed("Juneteenth", new AnnualDate(6, 19), ObservedRule.None, firstYear: 2021, lastYear: 2030);
      await Assert.That(bounded.ResolveForYear(2020)).IsNull();
      await Assert.That(bounded.ResolveForYear(2021)).IsEqualTo(new LocalDate(2021, 6, 19));
      await Assert.That(bounded.ResolveForYear(2031)).IsNull();
      await Assert.That(bounded.ResolveForYear(0)).IsNull();
      await Assert.That(bounded.ResolveForYear(10000)).IsNull();

      await Assert.That(() => HolidayRule.Fixed("", new AnnualDate(1, 1))).ThrowsExactly<ArgumentException>();
      await Assert.That(() => HolidayRule.Fixed("BadRange", new AnnualDate(1, 1), ObservedRule.None, firstYear: 2025, lastYear: 2020))
         .ThrowsExactly<ArgumentException>();
      await Assert.That(() => HolidayRule.Floating("BadMonth", 13, IsoDayOfWeek.Monday, 1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => HolidayRule.Floating("BadDow", 1, IsoDayOfWeek.None, 1)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => HolidayRule.Floating("BadOcc", 1, IsoDayOfWeek.Monday, 0)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => HolidayRule.Floating("BadOccHigh", 1, IsoDayOfWeek.Monday, 6)).ThrowsExactly<ArgumentOutOfRangeException>();
   }

   [Test]
   [Arguments("ISO-Weekdays", 2026, 1, 1, false, true)]
   [Arguments("ISO-Weekdays", 2026, 1, 3, false, false)]
   [Arguments("TARGET2", 2026, 1, 1, true, false)]
   [Arguments("TARGET2", 2026, 4, 3, true, false)]
   [Arguments("TARGET2", 2026, 4, 6, true, false)]
   [Arguments("TARGET2", 2026, 5, 1, true, false)]
   [Arguments("TARGET2", 2026, 12, 25, true, false)]
   [Arguments("TARGET2", 2026, 12, 26, true, false)]
   [Arguments("DE-National", 2026, 5, 14, true, false)]
   [Arguments("DE-National", 2026, 5, 25, true, false)]
   [Arguments("DE-National", 2026, 10, 3, true, false)]
   [Arguments("US-Federal", 2026, 1, 19, true, false)]
   [Arguments("US-Federal", 2026, 6, 19, true, false)]
   [Arguments("US-Federal", 2026, 7, 3, true, false)]
   [Arguments("US-Federal", 2026, 11, 26, true, false)]
   [Arguments("US-Federal", 2020, 6, 19, false, true)]
   public async Task BuiltInBusinessCalendarsClassifyHolidaysAndBusinessDaysAccurately(
      string calendarName,
      int year,
      int month,
      int day,
      bool expectedHoliday,
      bool expectedBusinessDay)
   {
      var registry = new InMemoryBusinessCalendarRegistry(registerDefaults: true);
      var calendar = registry.GetRequired(calendarName);
      var date = new LocalDate(year, month, day);

      await Assert.That(calendar.IsHoliday(date)).IsEqualTo(expectedHoliday);
      await Assert.That(calendar.IsBusinessDay(date)).IsEqualTo(expectedBusinessDay);
   }

   [Test]
   [Arguments(2026, 4, 2, 0, 2026, 4, 2)]
   [Arguments(2026, 4, 2, 1, 2026, 4, 7)]
   [Arguments(2026, 4, 2, 2, 2026, 4, 8)]
   [Arguments(2026, 4, 7, -1, 2026, 4, 2)]
   [Arguments(2026, 4, 7, -2, 2026, 4, 1)]
   [Arguments(2026, 4, 3, 1, 2026, 4, 7)]
   [Arguments(2026, 4, 4, -1, 2026, 4, 2)]
   [Arguments(2026, 12, 24, 1, 2026, 12, 28)]
   [Arguments(2026, 12, 31, 1, 2027, 1, 4)]
   [Arguments(2027, 1, 4, -1, 2026, 12, 31)]
   public async Task BusinessCalendarAddBusinessDaysSkipsEasterChristmasNewYearAndWeekends(
      int startYear,
      int startMonth,
      int startDay,
      int deltaDays,
      int expYear,
      int expMonth,
      int expDay)
   {
      var result = BusinessCalendars.Target2.AddBusinessDays(new LocalDate(startYear, startMonth, startDay), deltaDays);
      await Assert.That(result).IsEqualTo(new LocalDate(expYear, expMonth, expDay));
   }

   [Test]
   [Arguments(2026, 3, 27, 16, 0, 2, 2026, 3, 30, 10, 0)]
   [Arguments(2026, 3, 27, 9, 0, 8, 2026, 3, 27, 17, 0)]
   [Arguments(2026, 3, 27, 8, 0, 2, 2026, 3, 27, 11, 0)]
   [Arguments(2026, 3, 27, 18, 0, 2, 2026, 3, 30, 11, 0)]
   [Arguments(2026, 3, 28, 12, 0, 4, 2026, 3, 30, 13, 0)]
   [Arguments(2026, 10, 23, 15, 0, 5, 2026, 10, 26, 12, 0)]
   [Arguments(2026, 4, 2, 16, 0, 3, 2026, 4, 7, 11, 0)]
   public async Task BusinessCalendarAddBusinessDurationCrossesWeekendsHolidaysAndDstCleanly(
      int startYear,
      int startMonth,
      int startDay,
      int startHour,
      int startMinute,
      int addHours,
      int expYear,
      int expMonth,
      int expDay,
      int expHour,
      int expMinute)
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var calendar = BusinessCalendar.CreateBuilder("Test-DE")
         .WithWeekend(DayOfWeekMask.Weekend)
         .WithBusinessHours(new LocalTime(9, 0), new LocalTime(17, 0))
         .AddEasterOffsetHoliday("Good Friday", -2)
         .AddEasterOffsetHoliday("Easter Monday", 1)
         .Build();

      var start = new LocalDateTime(startYear, startMonth, startDay, startHour, startMinute, 0).InZoneStrictly(berlin);
      var due = calendar.AddBusinessDuration(start, Duration.FromHours(addHours));

      await Assert.That(due.LocalDateTime).IsEqualTo(new LocalDateTime(expYear, expMonth, expDay, expHour, expMinute, 0));
   }

   [Test]
   public async Task BusinessCalendarOverridesExtraHolidaysCacheEvictionAndRegistryWork()
   {
      var calendar = BusinessCalendar.CreateBuilder("Custom-Shift")
         .WithWeekend(DayOfWeekMask.Friday | DayOfWeekMask.Saturday)
         .WithBusinessHours(new LocalTime(8, 30), new LocalTime(16, 30), DayOfWeekMask.All ^ (DayOfWeekMask.Friday | DayOfWeekMask.Saturday))
         .AddFixedHoliday("New Year", 1, 1, ObservedRule.NearestWeekday)
         .AddExtraHoliday(new LocalDate(2026, 5, 10))
         .AddWorkingDayOverride(new LocalDate(2026, 5, 8))
         .Build();

      await Assert.That(calendar.IsBusinessDay(new LocalDate(2026, 5, 10))).IsFalse();
      await Assert.That(calendar.IsHoliday(new LocalDate(2026, 5, 10))).IsTrue();
      await Assert.That(calendar.IsBusinessDay(new LocalDate(2026, 5, 8))).IsTrue();
      await Assert.That(calendar.IsBusinessDay(new LocalDate(2026, 5, 9))).IsFalse();
      await Assert.That(calendar.OnOrAfterBusinessDay(new LocalDate(2026, 5, 9))).IsEqualTo(new LocalDate(2026, 5, 11));
      await Assert.That(calendar.NextBusinessDay(new LocalDate(2026, 5, 8))).IsEqualTo(new LocalDate(2026, 5, 11));
      await Assert.That(calendar.PreviousBusinessDay(new LocalDate(2026, 5, 11))).IsEqualTo(new LocalDate(2026, 5, 8));
      await Assert.That(calendar.CountBusinessDays(new DateInterval(new LocalDate(2026, 5, 8), new LocalDate(2026, 5, 11)))).IsEqualTo(2);

      var workingZdt = Instant.FromUtc(2026, 5, 11, 10, 0, 0).InUtc();
      var afterCloseZdt = Instant.FromUtc(2026, 5, 11, 16, 30, 0).InUtc();
      await Assert.That(calendar.IsWithinBusinessHours(workingZdt)).IsTrue();
      await Assert.That(calendar.IsWithinBusinessHours(afterCloseZdt)).IsFalse();
      await Assert.That(calendar.AddBusinessDuration(workingZdt, Duration.Zero)).IsEqualTo(workingZdt);
      await Assert.That(() => calendar.AddBusinessDuration(workingZdt, Duration.FromMinutes(-1)))
         .ThrowsExactly<ArgumentOutOfRangeException>();

      for (var year = 1900; year <= 2200; year++)
      {
         var holidays = calendar.GetHolidaysInYear(year);
         await Assert.That(holidays.Count <= 3).IsTrue();
      }

      await Assert.That(calendar.GetHolidaysInYear(2021).Count).IsEqualTo(2);
      await Assert.That(calendar.GetHolidaysInYear(2022).Count).IsEqualTo(0);

      await Assert.That(() => calendar.GetHolidaysInYear(0)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => calendar.GetHolidaysInYear(10000)).ThrowsExactly<ArgumentOutOfRangeException>();

      await Assert.That(() => new BusinessHoursWindow(new LocalTime(17, 0), new LocalTime(9, 0)))
         .ThrowsExactly<ArgumentException>();
      await Assert.That(() => new BusinessHoursWindow(new LocalTime(9, 0), new LocalTime(17, 0), DayOfWeekMask.None))
         .ThrowsExactly<ArgumentException>();
      await Assert.That(() => BusinessCalendar.CreateBuilder("NoWorkable")
         .WithWeekend(DayOfWeekMask.Weekdays)
         .WithBusinessHours(BusinessHoursWindow.StandardNineToFive)
         .Build()).ThrowsExactly<InvalidOperationException>();
      await Assert.That(() => BusinessCalendar.CreateBuilder("AllWeekend").WithWeekend(DayOfWeekMask.All))
         .ThrowsExactly<ArgumentException>();

      var emptyRegistry = new InMemoryBusinessCalendarRegistry(registerDefaults: false);
      await Assert.That(emptyRegistry.TryGet("TARGET2", out _)).IsFalse();
      await Assert.That(emptyRegistry.TryGet("   ", out _)).IsFalse();
      await Assert.That(() => emptyRegistry.GetRequired("TARGET2")).ThrowsExactly<KeyNotFoundException>();

      emptyRegistry.Register(calendar);
      await Assert.That(emptyRegistry.TryGet("custom-shift", out var found)).IsTrue();
      await Assert.That(found).IsSameReferenceAs(calendar);
   }
}
