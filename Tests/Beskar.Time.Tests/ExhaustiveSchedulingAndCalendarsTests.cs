using Beskar.Time.Calendars;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.Scheduling;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Tests;

public sealed class ExhaustiveSchedulingAndCalendarsTests
{
   [Test]
   public async Task CronScheduleSupportsSunWrapRangesLastDayMacrosFallbackReturnLaterAndImpossibleDates()
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");

      var sunToTue = CronSchedule.Parse("0 9 * * SUN-TUE");
      var satMorning = new LocalDateTime(2026, 5, 16, 10, 0, 0).InUtc();
      var occurrences = sunToTue.EnumerateOccurrences(satMorning, 4).Select(z => z.DayOfWeek).ToArray();
      await Assert.That(occurrences).IsEquivalentTo([IsoDayOfWeek.Sunday, IsoDayOfWeek.Monday, IsoDayOfWeek.Tuesday, IsoDayOfWeek.Sunday]);

      var friToSun = CronSchedule.Parse("0 9 * * FRI-SUN");
      var thu = new LocalDateTime(2026, 5, 14, 10, 0, 0).InUtc();
      var friSunDays = friToSun.EnumerateOccurrences(thu, 3).Select(z => z.DayOfWeek).ToArray();
      await Assert.That(friSunDays).IsEquivalentTo([IsoDayOfWeek.Friday, IsoDayOfWeek.Saturday, IsoDayOfWeek.Sunday]);

      var lastDay = CronSchedule.Parse("0 0 L * *");
      var jan2024 = new LocalDateTime(2024, 1, 1, 0, 0, 0).InUtc();
      var lastDays = lastDay.EnumerateOccurrences(jan2024, 4).Select(z => z.Date).ToArray();
      await Assert.That(lastDays).IsEquivalentTo([
         new LocalDate(2024, 1, 31),
         new LocalDate(2024, 2, 29),
         new LocalDate(2024, 3, 31),
         new LocalDate(2024, 4, 30)
      ]);

      var fallCron = CronSchedule.Parse("30 2 * * *");
      var fallFirst = berlin.MapLocal(new LocalDateTime(2026, 10, 25, 2, 30, 0)).First();
      var returnLaterNext = fallCron.GetNextOccurrence(fallFirst, TransitionResolveMode.ReturnLater);
      await Assert.That(returnLaterNext.HasValue).IsTrue();
      await Assert.That(returnLaterNext.GetValueOrDefault().LocalDateTime).IsEqualTo(new LocalDateTime(2026, 10, 25, 2, 30, 0));
      await Assert.That(returnLaterNext.GetValueOrDefault().Offset).IsEqualTo(UtcOffset.FromHours(1));

      var impossibleFeb31 = CronSchedule.Parse("0 0 31 2 *");
      await Assert.That(impossibleFeb31.GetNextOccurrence(jan2024).HasValue).IsFalse();

      var atMaxBoundary = new LocalDateTime(9999, 12, 31, 23, 59, 59).InUtc();
      await Assert.That(CronSchedule.Parse("* * * * *").GetNextOccurrence(atMaxBoundary).HasValue).IsFalse();

      var domOrDow = CronSchedule.Parse("0 0 15 * MON");
      var fromMay14 = new LocalDateTime(2026, 5, 14, 0, 0, 0).InUtc();
      var domDowHits = domOrDow.EnumerateOccurrences(fromMay14, 2).Select(z => z.Date).ToArray();
      await Assert.That(domDowHits[0]).IsEqualTo(new LocalDate(2026, 5, 15));
      await Assert.That(domDowHits[1]).IsEqualTo(new LocalDate(2026, 5, 18));

      string[] validMacros = ["@yearly", "@annually", "@monthly", "@weekly", "@daily", "@midnight", "@hourly"];

      for (var i = 0; i < validMacros.Length; i++)
      {
         await Assert.That(CronSchedule.TryParse(validMacros[i].AsSpan()).HasValue).IsTrue();
      }

      string[] invalidCrons = ["", "@unknown", "* * *", "0 0 * * * * *", "*/0 * * * *", "0 0 * 13 *", "0 0 * * 8", "60 * * * *", "0 0 32 * *"];

      for (var i = 0; i < invalidCrons.Length; i++)
      {
         await Assert.That(CronSchedule.TryParse(invalidCrons[i].AsSpan()).Failed).IsTrue();
      }
   }

   [Test]
   public async Task RecurrenceRuleCoversEveryFrequencyUntilGetNextAndNearMaxTermination()
   {
      var start = new LocalDateTime(2026, 1, 1, 9, 0, 0).InUtc();

      var minutely = RecurrenceRule.Create(RecurrenceFrequency.Minutely).Every(15).Take(3).Build();
      var mins = minutely.EnumerateOccurrences(start).Select(z => z.Minute).ToArray();
      await Assert.That(mins).IsEquivalentTo([0, 15, 30]);

      var hourly = RecurrenceRule.Create(RecurrenceFrequency.Hourly).Every(2).Until(start.ToInstant().PlusHours(4)).Build();
      var hrs = hourly.EnumerateOccurrences(start).Select(z => z.Hour).ToArray();
      await Assert.That(hrs).IsEquivalentTo([9, 11, 13]);

      var dailyEveryTwoWeekdays = RecurrenceRule.Create(RecurrenceFrequency.Daily)
         .Every(2)
         .OnDays(DayOfWeekMask.Weekdays)
         .Take(3)
         .Build();
      var dailyDates = dailyEveryTwoWeekdays.EnumerateOccurrences(new LocalDateTime(2026, 5, 11, 9, 0, 0).InUtc()).Select(z => z.Date).ToArray();
      await Assert.That(dailyDates).IsEquivalentTo([
         new LocalDate(2026, 5, 11),
         new LocalDate(2026, 5, 13),
         new LocalDate(2026, 5, 15)
      ]);

      var biweeklyMonWed = RecurrenceRule.Create(RecurrenceFrequency.Weekly)
         .Every(2)
         .OnDays(DayOfWeekMask.Monday | DayOfWeekMask.Wednesday)
         .Take(4)
         .Build();
      var weeklyDates = biweeklyMonWed.EnumerateOccurrences(new LocalDateTime(2026, 5, 11, 9, 0, 0).InUtc()).Select(z => z.Date).ToArray();
      await Assert.That(weeklyDates).IsEquivalentTo([
         new LocalDate(2026, 5, 11),
         new LocalDate(2026, 5, 13),
         new LocalDate(2026, 5, 25),
         new LocalDate(2026, 5, 27)
      ]);

      var yearlyLeap = RecurrenceRule.Create(RecurrenceFrequency.Yearly).Take(2).Build();
      var yearlyDates = yearlyLeap.EnumerateOccurrences(new LocalDateTime(2024, 2, 29, 10, 0, 0).InUtc()).Select(z => z.Date).ToArray();
      await Assert.That(yearlyDates).IsEquivalentTo([new LocalDate(2024, 2, 29), new LocalDate(2025, 2, 28)]);

      var nextAfter = yearlyLeap.GetNextOccurrence(
         new LocalDateTime(2024, 2, 29, 10, 0, 0).InUtc(),
         new LocalDateTime(2024, 6, 1, 0, 0, 0).InUtc());
      await Assert.That(nextAfter.HasValue).IsTrue();
      await Assert.That(nextAfter.GetValueOrDefault().Date).IsEqualTo(new LocalDate(2025, 2, 28));

      var nearMax = new LocalDateTime(9999, 12, 30, 9, 0, 0).InUtc();
      var nearMaxResults = RecurrenceRule.Create(RecurrenceFrequency.Daily).Every(5).Take(10).Build().EnumerateOccurrences(nearMax).ToArray();
      await Assert.That(nearMaxResults.Length).IsEqualTo(1);
   }

   [Test]
   public async Task BusinessCalendarCoversPresetsObservedRulesYearBoundarySlaEdgeCasesAndRegistry()
   {
      var observedBoundary = BusinessCalendar.CreateBuilder("Boundary-Observed")
         .AddFixedHoliday("New Year", 1, 1, ObservedRule.NearestWeekday)
         .AddFixedHoliday("July NextMon", 7, 4, ObservedRule.NextMonday)
         .AddFixedHoliday("Oct PrevFri", 10, 4, ObservedRule.PreviousFriday)
         .AddExtraHoliday(new LocalDate(2026, 8, 12))
         .Build();

      var jan1Sat2028 = new LocalDate(2028, 1, 1);
      await Assert.That(jan1Sat2028.DayOfWeek).IsEqualTo(IsoDayOfWeek.Saturday);
      await Assert.That(observedBoundary.IsHoliday(new LocalDate(2027, 12, 31))).IsTrue();
      await Assert.That(observedBoundary.IsHoliday(new LocalDate(2026, 7, 6))).IsTrue();
      await Assert.That(observedBoundary.IsHoliday(new LocalDate(2026, 10, 2))).IsTrue();
      await Assert.That(observedBoundary.IsHoliday(new LocalDate(2026, 8, 12))).IsTrue();
      await Assert.That(observedBoundary.GetHolidaysInYear(2026).Count).IsGreaterThanOrEqualTo(3);

      var target2 = BusinessCalendars.Target2;
      await Assert.That(target2.CountBusinessDays(new DateInterval(new LocalDate(2026, 4, 2), new LocalDate(2026, 4, 7)))).IsEqualTo(2);
      await Assert.That(target2.OnOrAfterBusinessDay(new LocalDate(2026, 4, 3))).IsEqualTo(new LocalDate(2026, 4, 7));
      await Assert.That(target2.NextBusinessDay(new LocalDate(2026, 4, 2))).IsEqualTo(new LocalDate(2026, 4, 7));
      await Assert.That(target2.PreviousBusinessDay(new LocalDate(2026, 4, 7))).IsEqualTo(new LocalDate(2026, 4, 2));

      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var beforeOpen = new LocalDateTime(2026, 4, 2, 6, 30, 0).InZoneStrictly(berlin);
      await Assert.That(BusinessCalendars.GermanyNational.AddBusinessDuration(beforeOpen, Duration.Zero)).IsEqualTo(beforeOpen);
      await Assert.That(BusinessCalendars.GermanyNational.AddBusinessDuration(beforeOpen, 2.Hours()).LocalDateTime).IsEqualTo(new LocalDateTime(2026, 4, 2, 10, 0, 0));

      var afterClose = new LocalDateTime(2026, 4, 2, 19, 0, 0).InZoneStrictly(berlin);
      await Assert.That(BusinessCalendars.GermanyNational.AddBusinessDuration(afterClose, 1.Hours()).LocalDateTime).IsEqualTo(new LocalDateTime(2026, 4, 7, 9, 0, 0));

      var exactClose = new LocalDateTime(2026, 4, 2, 15, 0, 0).InZoneStrictly(berlin);
      await Assert.That(BusinessCalendars.GermanyNational.AddBusinessDuration(exactClose, 2.Hours()).LocalDateTime).IsEqualTo(new LocalDateTime(2026, 4, 2, 17, 0, 0));
      await Assert.That(BusinessCalendars.GermanyNational.AddBusinessDuration(exactClose, 2.Hours() + Duration.Epsilon).LocalDateTime).IsEqualTo(new LocalDateTime(2026, 4, 7, 8, 0, 0, 0, 0, 1));

      await Assert.That(() => BusinessCalendar.CreateBuilder("Unworkable")
         .WithWeekend(DayOfWeekMask.Weekdays)
         .WithBusinessHours(BusinessHoursWindow.StandardNineToFive)
         .Build()).ThrowsExactly<InvalidOperationException>();

      var registry = new InMemoryBusinessCalendarRegistry();
      await Assert.That(registry.TryGet("TARGET2", out var found)).IsTrue();
      await Assert.That(found).IsNotNull();
      await Assert.That(registry.GetRequired("DE-National").Name).IsEqualTo("DE-National");
      await Assert.That(registry.TryGet("Missing", out _)).IsFalse();
      await Assert.That(() => registry.GetRequired("Missing")).ThrowsExactly<KeyNotFoundException>();
   }
}
