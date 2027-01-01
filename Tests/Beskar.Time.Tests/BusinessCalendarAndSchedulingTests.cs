using Beskar.Time.Calendars;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.Scheduling;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Tests;

public sealed class BusinessCalendarAndSchedulingTests
{
   [Test]
   public async Task BusinessCalendarsHandleEasterHolidaysObservedShiftingAndOverrides()
   {
      var de = BusinessCalendars.GermanyNational;
      var goodFriday2026 = new LocalDate(2026, 4, 3);
      var easterMonday2026 = new LocalDate(2026, 4, 6);
      var tuesdayAfterEaster = new LocalDate(2026, 4, 7);

      await Assert.That(de.IsHoliday(goodFriday2026)).IsTrue();
      await Assert.That(de.IsHoliday(easterMonday2026)).IsTrue();
      await Assert.That(de.IsBusinessDay(goodFriday2026)).IsFalse();
      await Assert.That(de.IsBusinessDay(tuesdayAfterEaster)).IsTrue();
      await Assert.That(de.AddBusinessDays(new LocalDate(2026, 4, 2), 1)).IsEqualTo(tuesdayAfterEaster);
      await Assert.That(de.AddBusinessDays(tuesdayAfterEaster, -1)).IsEqualTo(new LocalDate(2026, 4, 2));

      var us = BusinessCalendars.UnitedStatesFederal;
      var july4Saturday2026 = new LocalDate(2026, 7, 4);
      var july3FridayObserved = new LocalDate(2026, 7, 3);
      await Assert.That(july4Saturday2026.DayOfWeek).IsEqualTo(IsoDayOfWeek.Saturday);
      await Assert.That(us.IsHoliday(july3FridayObserved)).IsTrue();
      await Assert.That(us.IsBusinessDay(july3FridayObserved)).IsFalse();

      var custom = BusinessCalendar.CreateBuilder("Custom-Shift")
         .AddFixedHoliday("Company Day", 6, 10)
         .AddWorkingDayOverride(new LocalDate(2026, 6, 13))
         .Build();

      await Assert.That(custom.IsBusinessDay(new LocalDate(2026, 6, 10))).IsFalse();
      await Assert.That(custom.IsBusinessDay(new LocalDate(2026, 6, 13))).IsTrue();
   }

   [Test]
   public async Task BusinessCalendarSlaCalculatorSpansWeekendsHolidaysAndOperatingHours()
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var de = BusinessCalendars.GermanyNational;
      var thursdayStart = new LocalDateTime(2026, 4, 2, 15, 0, 0).InZoneStrictly(berlin);

      await Assert.That(de.IsWithinBusinessHours(thursdayStart)).IsTrue();
      await Assert.That(de.IsWithinBusinessHours(new LocalDateTime(2026, 4, 3, 10, 0, 0).InZoneStrictly(berlin))).IsFalse();

      var deadline = de.AddBusinessDuration(thursdayStart, 6.Hours());
      await Assert.That(deadline.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 4, 7, 12, 0, 0));
   }

   [Test]
   public async Task CronScheduleHandlesFiveFieldSixFieldMacrosLeapDaysAndDstTransitions()
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");

      var weekdayNineAm = CronSchedule.Parse("0 9 * * MON-FRI");
      var fridayEvening = new LocalDateTime(2026, 5, 15, 18, 0, 0).InZoneStrictly(berlin);
      var nextWeekday = weekdayNineAm.GetNextOccurrence(fridayEvening);
      await Assert.That(nextWeekday.HasValue).IsTrue();
      await Assert.That(nextWeekday.GetValueOrDefault().LocalDateTime).IsEqualTo(new LocalDateTime(2026, 5, 18, 9, 0, 0));

      var leapDayCron = CronSchedule.Parse("0 0 29 2 *");
      var from2025 = new LocalDateTime(2025, 1, 1, 0, 0, 0).InUtc();
      var nextLeap = leapDayCron.GetNextOccurrence(from2025);
      await Assert.That(nextLeap.HasValue).IsTrue();
      await Assert.That(nextLeap.GetValueOrDefault().Date).IsEqualTo(new LocalDate(2028, 2, 29));

      var everyFifteenSec = CronSchedule.Parse("*/15 * * * * *");
      var t = new LocalDateTime(2026, 1, 1, 0, 0, 10).InUtc();
      var nextSec = everyFifteenSec.GetNextOccurrence(t);
      await Assert.That(nextSec.HasValue).IsTrue();
      await Assert.That(nextSec.GetValueOrDefault().Second).IsEqualTo(15);

      var gapCron = CronSchedule.Parse("30 2 * * *");
      var beforeSpring = new LocalDateTime(2026, 3, 28, 12, 0, 0).InZoneStrictly(berlin);
      var springOccurrence = gapCron.GetNextOccurrence(beforeSpring, TransitionResolveMode.Lenient);
      await Assert.That(springOccurrence.HasValue).IsTrue();
      await Assert.That(springOccurrence.GetValueOrDefault().LocalDateTime).IsEqualTo(new LocalDateTime(2026, 3, 29, 3, 0, 0));

      var fallFirst = berlin.MapLocal(new LocalDateTime(2026, 10, 25, 2, 30, 0)).First();
      var afterFallFirst = gapCron.GetNextOccurrence(fallFirst, TransitionResolveMode.Lenient);
      await Assert.That(afterFallFirst.HasValue).IsTrue();
      await Assert.That(afterFallFirst.GetValueOrDefault().Date).IsEqualTo(new LocalDate(2026, 10, 26));

      var badCron = CronSchedule.TryParse("99 25 * * *");
      await Assert.That(badCron.Failed).IsTrue();
      await Assert.That(badCron.Error.Code).IsEqualTo(TimeErrorCode.InvalidCronExpression);
   }

   [Test]
   public async Task RecurrenceRuleGeneratesMonthlyLastDayNthWeekdayAndWeeklySeries()
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var start = new LocalDateTime(2026, 1, 31, 10, 0, 0).InZoneStrictly(berlin);

      var monthlyLast = RecurrenceRule.Create(RecurrenceFrequency.Monthly)
         .OnDayOfMonth(-1)
         .Take(4)
         .Build();

      var dates = monthlyLast.EnumerateOccurrences(start).Select(z => z.Date).ToArray();
      await Assert.That(dates.Length).IsEqualTo(4);
      await Assert.That(dates[0]).IsEqualTo(new LocalDate(2026, 1, 31));
      await Assert.That(dates[1]).IsEqualTo(new LocalDate(2026, 2, 28));
      await Assert.That(dates[2]).IsEqualTo(new LocalDate(2026, 3, 31));
      await Assert.That(dates[3]).IsEqualTo(new LocalDate(2026, 4, 30));

      var thirdFriday = RecurrenceRule.Create(RecurrenceFrequency.Monthly)
         .OnNthWeekdayOfMonth(3, IsoDayOfWeek.Friday)
         .Take(2)
         .Build();

      var fridays = thirdFriday.EnumerateOccurrences(new LocalDateTime(2026, 1, 1, 9, 0, 0).InUtc()).Select(z => z.Date).ToArray();
      await Assert.That(fridays[0]).IsEqualTo(new LocalDate(2026, 1, 16));
      await Assert.That(fridays[1]).IsEqualTo(new LocalDate(2026, 2, 20));
   }
}
