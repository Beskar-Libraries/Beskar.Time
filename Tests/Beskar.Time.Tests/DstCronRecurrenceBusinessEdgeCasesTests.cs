using Beskar.Time.Calendars;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.Scheduling;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Tests;

public sealed class DstCronRecurrenceBusinessEdgeCasesTests
{
   [Test]
   public async Task DstTransitionsAreExactToOneNanosecondInNorthernAndSouthernHemispheresAndDoubleSummerZones()
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var springT = Instant.FromUtc(2026, 3, 29, 1, 0, 0);
      var fallT = Instant.FromUtc(2026, 10, 25, 1, 0, 0);

      await Assert.That(berlin.GetUtcOffset(springT.Minus(Duration.Epsilon))).IsEqualTo(UtcOffset.FromHours(1));
      await Assert.That(berlin.GetUtcOffset(springT)).IsEqualTo(UtcOffset.FromHours(2));
      await Assert.That(berlin.GetUtcOffset(springT.Plus(Duration.Epsilon))).IsEqualTo(UtcOffset.FromHours(2));

      await Assert.That(berlin.GetUtcOffset(fallT.Minus(Duration.Epsilon))).IsEqualTo(UtcOffset.FromHours(2));
      await Assert.That(berlin.GetUtcOffset(fallT)).IsEqualTo(UtcOffset.FromHours(1));
      await Assert.That(berlin.GetUtcOffset(fallT.Plus(Duration.Epsilon))).IsEqualTo(UtcOffset.FromHours(1));

      var sydney = DateTimeZoneProviders.System.GetZone("Australia/Sydney");
      var sydneySpringGap = sydney.MapLocal(new LocalDateTime(2026, 10, 4, 2, 30, 0));
      var sydneyFallOverlap = sydney.MapLocal(new LocalDateTime(2026, 4, 5, 2, 30, 0));
      await Assert.That(sydneySpringGap.Kind).IsEqualTo(LocalMappingKind.Skipped);
      await Assert.That(sydneySpringGap.Resolve(TransitionResolveMode.Lenient).Offset).IsEqualTo(UtcOffset.FromHours(11));
      await Assert.That(sydneyFallOverlap.Kind).IsEqualTo(LocalMappingKind.Ambiguous);
      await Assert.That(sydneyFallOverlap.First().Offset).IsEqualTo(UtcOffset.FromHours(11));
      await Assert.That(sydneyFallOverlap.Last().Offset).IsEqualTo(UtcOffset.FromHours(10));

      var ny = DateTimeZoneProviders.System.GetZone("America/New_York");
      var nySpringGap = ny.MapLocal(new LocalDateTime(2026, 3, 8, 2, 15, 0));
      var nyFallOverlap = ny.MapLocal(new LocalDateTime(2026, 11, 1, 1, 15, 0));
      await Assert.That(nySpringGap.Kind).IsEqualTo(LocalMappingKind.Skipped);
      await Assert.That(nyFallOverlap.Kind).IsEqualTo(LocalMappingKind.Ambiguous);

      var bdstStart = Instant.FromUtc(1947, 4, 13, 1, 0, 0);
      var bdstEnd = Instant.FromUtc(1947, 8, 10, 1, 0, 0);
      var doubleSummer = new RuleDateTimeZone("Test/DoubleSummer", [
         new ZoneInterval("GMT", null, bdstStart, UtcOffset.Zero, UtcOffset.Zero),
         new ZoneInterval("BDST", bdstStart, bdstEnd, UtcOffset.FromHours(2), UtcOffset.FromHours(2)),
         new ZoneInterval("GMT", bdstEnd, null, UtcOffset.Zero, UtcOffset.Zero)
      ]);

      await Assert.That(doubleSummer.MapLocal(new LocalDateTime(1947, 4, 13, 2, 30, 0)).Kind).IsEqualTo(LocalMappingKind.Skipped);
      await Assert.That(doubleSummer.MapLocal(new LocalDateTime(1947, 8, 10, 1, 30, 0)).Kind).IsEqualTo(LocalMappingKind.Ambiguous);
      await Assert.That(doubleSummer.MapLocal(new LocalDateTime(1947, 8, 10, 2, 30, 0)).Kind).IsEqualTo(LocalMappingKind.Ambiguous);
   }

   [Test]
   public async Task CronHandlesNonLeapCentury2100SubSecondAnchorsMonthNamesQuestionWildcardsAndStrictDstSkip()
   {
      var leapCron = CronSchedule.Parse("0 0 29 2 *");
      var after2096 = new LocalDateTime(2096, 2, 29, 0, 0, 0).InUtc();
      var nextAfterCentury = leapCron.GetNextOccurrence(after2096, maxSearchYears: 10);
      await Assert.That(nextAfterCentury.HasValue).IsTrue();
      await Assert.That(nextAfterCentury.GetValueOrDefault().Date).IsEqualTo(new LocalDate(2104, 2, 29));

      var everySec = CronSchedule.Parse("* * * * * *");
      var oneNanoPast = Instant.FromUtc(2026, 1, 1, 0, 0, 0, 0, 0, 1).InUtc();
      var nextSec = everySec.GetNextOccurrence(oneNanoPast);
      await Assert.That(nextSec.GetValueOrDefault().ToInstant()).IsEqualTo(Instant.FromUtc(2026, 1, 1, 0, 0, 1));

      var monthNames = CronSchedule.Parse("0 12 1 JAN,JUN,DEC *");
      var monthsHit = monthNames.EnumerateOccurrences(new LocalDateTime(2026, 1, 1, 0, 0, 0).InUtc(), 3).Select(z => z.Month).ToArray();
      await Assert.That(monthsHit).IsEquivalentTo([1, 6, 12]);

      var sunZero = CronSchedule.Parse("0 0 ? * 0").GetNextOccurrence(new LocalDateTime(2026, 5, 16, 0, 0).InUtc());
      var sunSeven = CronSchedule.Parse("0 0 ? * 7").GetNextOccurrence(new LocalDateTime(2026, 5, 16, 0, 0).InUtc());
      var sunName = CronSchedule.Parse("0 0 ? * SUN").GetNextOccurrence(new LocalDateTime(2026, 5, 16, 0, 0).InUtc());
      await Assert.That(sunZero).IsEqualTo(sunSeven);
      await Assert.That(sunZero).IsEqualTo(sunName);

      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var strictGapCron = CronSchedule.Parse("30 2 * * *");
      var beforeSpring = new LocalDateTime(2026, 3, 28, 12, 0).InZoneStrictly(berlin);
      var strictNext = strictGapCron.GetNextOccurrence(beforeSpring, TransitionResolveMode.Strict);
      await Assert.That(strictNext.HasValue).IsTrue();
      await Assert.That(strictNext.GetValueOrDefault().Date).IsEqualTo(new LocalDate(2026, 3, 30));

      var sydney = DateTimeZoneProviders.System.GetZone("Australia/Sydney");
      var beforeSydneySpring = new LocalDateTime(2026, 10, 3, 12, 0).InZoneStrictly(sydney);
      var sydneyNext = strictGapCron.GetNextOccurrence(beforeSydneySpring, TransitionResolveMode.Lenient);
      await Assert.That(sydneyNext.GetValueOrDefault().LocalDateTime).IsEqualTo(new LocalDateTime(2026, 10, 4, 3, 0, 0));
   }

   [Test]
   public async Task BusinessCalendarAndRecurrenceHandleMenaWeekendsYearBoundsDstSlaHoursAndFifthWeekdaySkips()
   {
      var mena = BusinessCalendar.CreateBuilder("MENA")
         .WithWeekend(DayOfWeekMask.Friday | DayOfWeekMask.Saturday)
         .WithBusinessHours(new LocalTime(8, 0), new LocalTime(16, 0), DayOfWeekMask.Sunday | DayOfWeekMask.Monday | DayOfWeekMask.Tuesday | DayOfWeekMask.Wednesday | DayOfWeekMask.Thursday)
         .Build();

      var thursday = new LocalDate(2026, 5, 14);
      var friday = new LocalDate(2026, 5, 15);
      var sunday = new LocalDate(2026, 5, 17);
      await Assert.That(mena.IsBusinessDay(thursday)).IsTrue();
      await Assert.That(mena.IsBusinessDay(friday)).IsFalse();
      await Assert.That(mena.IsBusinessDay(sunday)).IsTrue();
      await Assert.That(mena.AddBusinessDays(thursday, 1)).IsEqualTo(sunday);
      await Assert.That(mena.AddBusinessDays(friday, 0)).IsEqualTo(friday);

      var us = BusinessCalendars.UnitedStatesFederal;
      await Assert.That(us.IsHoliday(new LocalDate(2020, 6, 19))).IsFalse();
      await Assert.That(us.IsHoliday(new LocalDate(2021, 6, 18))).IsTrue();
      await Assert.That(us.IsHoliday(new LocalDate(1985, 1, 21))).IsFalse();
      await Assert.That(us.IsHoliday(new LocalDate(1986, 1, 20))).IsTrue();

      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var nightShiftCalendar = BusinessCalendar.CreateBuilder("NightOps")
         .WithWeekend(DayOfWeekMask.Saturday)
         .WithBusinessHours(new LocalTime(1, 0), new LocalTime(5, 0), DayOfWeekMask.All)
         .Build();

      var springShiftStart = new LocalDateTime(2026, 3, 29, 1, 0).InZoneStrictly(berlin);
      var springShiftPlusThree = nightShiftCalendar.AddBusinessDuration(springShiftStart, 3.Hours());
      await Assert.That(springShiftPlusThree.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 3, 29, 5, 0));

      var fallShiftStart = new LocalDateTime(2026, 10, 25, 1, 0).InZoneStrictly(berlin);
      var fallShiftPlusFive = nightShiftCalendar.AddBusinessDuration(fallShiftStart, 5.Hours());
      await Assert.That(fallShiftPlusFive.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 10, 25, 5, 0));

      var fifthMondayRule = RecurrenceRule.Create(RecurrenceFrequency.Monthly)
         .OnNthWeekdayOfMonth(5, IsoDayOfWeek.Monday)
         .Take(3)
         .Build();

      var fifthMondays = fifthMondayRule.EnumerateOccurrences(new LocalDateTime(2026, 1, 1, 9, 0).InUtc()).Select(z => z.Date).ToArray();
      await Assert.That(fifthMondays).IsEquivalentTo([
         new LocalDate(2026, 3, 30),
         new LocalDate(2026, 6, 29),
         new LocalDate(2026, 8, 31)
      ]);

      var anchor31Rule = RecurrenceRule.Create(RecurrenceFrequency.Monthly).Take(4).Build();
      var anchor31Dates = anchor31Rule.EnumerateOccurrences(new LocalDateTime(2026, 1, 31, 9, 0).InUtc()).Select(z => z.Date).ToArray();
      await Assert.That(anchor31Dates).IsEquivalentTo([
         new LocalDate(2026, 1, 31),
         new LocalDate(2026, 2, 28),
         new LocalDate(2026, 3, 31),
         new LocalDate(2026, 4, 30)
      ]);

      var midWeekStart = new LocalDateTime(2026, 5, 14, 9, 0).InUtc();
      var monFriWeekly = RecurrenceRule.Create(RecurrenceFrequency.Weekly)
         .Every(2)
         .OnDays(DayOfWeekMask.Monday | DayOfWeekMask.Friday)
         .Take(3)
         .Build();
      var monFriDates = monFriWeekly.EnumerateOccurrences(midWeekStart).Select(z => z.Date).ToArray();
      await Assert.That(monFriDates).IsEquivalentTo([
         new LocalDate(2026, 5, 15),
         new LocalDate(2026, 5, 25),
         new LocalDate(2026, 5, 29)
      ]);

      var emptyUntil = RecurrenceRule.Create(RecurrenceFrequency.Daily)
         .Until(midWeekStart.ToInstant().Minus(1.Days()))
         .Build();
      await Assert.That(emptyUntil.EnumerateOccurrences(midWeekStart).Count()).IsEqualTo(0);
   }
}
