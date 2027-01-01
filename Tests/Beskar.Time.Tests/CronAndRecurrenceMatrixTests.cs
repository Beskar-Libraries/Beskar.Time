using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Scheduling;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Tests;

public sealed class CronAndRecurrenceMatrixTests
{
   [Test]
   [Arguments("* * * * *", false)]
   [Arguments("0 0 * * *", false)]
   [Arguments("*/15 * * * *", false)]
   [Arguments("0 9-17 * * MON-FRI", false)]
   [Arguments("30 8 1,15 JAN,JUN,DEC *", false)]
   [Arguments("0 0 L * *", false)]
   [Arguments("0 0 ? * SUN", false)]
   [Arguments("0 0 * * 0", false)]
   [Arguments("0 0 * * 7", false)]
   [Arguments("0 0 29 2 *", false)]
   [Arguments("0/5 10-20/2 * * *", false)]
   [Arguments("1/2147483647 * * * *", false)]
   [Arguments("@yearly", false)]
   [Arguments("@annually", false)]
   [Arguments("@monthly", false)]
   [Arguments("@weekly", false)]
   [Arguments("@daily", false)]
   [Arguments("@midnight", false)]
   [Arguments("@hourly", false)]
   [Arguments("0 * * * * *", true)]
   [Arguments("*/10 */5 0-23 * * *", true)]
   [Arguments("15,45 30 12 L 1-12 MON,WED,FRI", true)]
   public async Task CronScheduleParsesValidFiveFieldSixFieldAndMacroExpressions(string expression, bool expectedHasSeconds)
   {
      var result = CronSchedule.TryParse(expression.AsSpan());

      await Assert.That(result.HasValue).IsTrue();

      if (result.HasValue)
      {
         await Assert.That(result.Success.HasSecondsField).IsEqualTo(expectedHasSeconds);
         await Assert.That(CronSchedule.Parse(expression.AsSpan()).HasSecondsField).IsEqualTo(expectedHasSeconds);
      }
   }

   [Test]
   [Arguments("")]
   [Arguments("   ")]
   [Arguments("@unknown")]
   [Arguments("* * * *")]
   [Arguments("* * * * * * *")]
   [Arguments("60 * * * *")]
   [Arguments("* 24 * * *")]
   [Arguments("* * 0 * *")]
   [Arguments("* * 32 * *")]
   [Arguments("* * * 0 *")]
   [Arguments("* * * 13 *")]
   [Arguments("* * * * 8")]
   [Arguments("*/0 * * * *")]
   [Arguments("10-5 * * * *")]
   [Arguments("1/-5 * * * *")]
   [Arguments("60 0 0 * * *")]
   [Arguments("* * * FOO *")]
   [Arguments("* * * * BAR")]
   [Arguments("1,,2 * * * *")]
   [Arguments("1/2/3 * * * *")]
   public async Task CronScheduleRejectsInvalidAndMalformedExpressions(string invalid)
   {
      var result = CronSchedule.TryParse(invalid.AsSpan());

      await Assert.That(result.Failed).IsTrue();
      await Assert.That(result.Error.Code).IsEqualTo(TimeErrorCode.InvalidCronExpression);
      await Assert.That(() => CronSchedule.Parse(invalid.AsSpan())).ThrowsExactly<FormatException>();
   }

   [Test]
   [Arguments("0 0 31 2 *")]
   [Arguments("0 0 30 2 *")]
   [Arguments("0 0 31 4 *")]
   [Arguments("0 0 31 6 *")]
   [Arguments("0 0 31 9 *")]
   [Arguments("0 0 31 11 *")]
   public async Task CronScheduleImpossibleCalendarDatesTerminateWithNullWithoutLooping(string impossible)
   {
      var cron = CronSchedule.Parse(impossible.AsSpan());
      var start = Instant.FromUtc(2026, 1, 1, 0, 0, 0).InUtc();

      await Assert.That(cron.GetNextOccurrence(start)).IsNull();
   }

   [Test]
   [Arguments("0 0 29 2 *", 2024, 2, 29, 0, 0, 2028, 2, 29, 0, 0)]
   [Arguments("0 0 29 2 *", 2096, 2, 29, 0, 0, 2104, 2, 29, 0, 0)]
   [Arguments("0 0 L 2 *", 2024, 1, 31, 0, 0, 2024, 2, 29, 0, 0)]
   [Arguments("0 0 L 2 *", 2025, 1, 31, 0, 0, 2025, 2, 28, 0, 0)]
   [Arguments("@monthly", 2026, 1, 1, 0, 0, 2026, 2, 1, 0, 0)]
   [Arguments("@yearly", 2026, 1, 1, 0, 0, 2027, 1, 1, 0, 0)]
   [Arguments("@hourly", 2026, 6, 15, 23, 0, 2026, 6, 16, 0, 0)]
   [Arguments("0 9 * * MON-FRI", 2026, 6, 12, 9, 0, 2026, 6, 15, 9, 0)]
   public async Task CronScheduleNextOccurrenceAdvancesAcrossLeapCenturyMonthEndAndWeekends(
      string expression,
      int startYear,
      int startMonth,
      int startDay,
      int startHour,
      int startMinute,
      int expYear,
      int expMonth,
      int expDay,
      int expHour,
      int expMinute)
   {
      var cron = CronSchedule.Parse(expression.AsSpan());
      var after = Instant.FromUtc(startYear, startMonth, startDay, startHour, startMinute, 0).InUtc();
      var next = cron.GetNextOccurrence(after);

      await Assert.That(next.HasValue).IsTrue();

      if (next is { } occurrence)
      {
         await Assert.That(occurrence.LocalDateTime).IsEqualTo(new LocalDateTime(expYear, expMonth, expDay, expHour, expMinute, 0));
      }
   }

   [Test]
   public async Task CronScheduleSixFieldSecondsEnumerationAndYear9999BoundsWork()
   {
      var sixField = CronSchedule.Parse("*/20 0 12 * * *".AsSpan());
      var start = Instant.FromUtc(2026, 6, 15, 11, 59, 59).InUtc();
      var hits = sixField.EnumerateOccurrences(start, 4, TransitionResolveMode.Lenient).ToArray();

      await Assert.That(hits.Length).IsEqualTo(4);
      await Assert.That(hits[0].TimeOfDay).IsEqualTo(new LocalTime(12, 0, 0));
      await Assert.That(hits[1].TimeOfDay).IsEqualTo(new LocalTime(12, 0, 20));
      await Assert.That(hits[2].TimeOfDay).IsEqualTo(new LocalTime(12, 0, 40));
      await Assert.That(hits[3].Date).IsEqualTo(new LocalDate(2026, 6, 16));

      var daily = CronSchedule.Parse("0 0 * * *".AsSpan());
      var utcEnd = Instant.FromUtc(9999, 12, 31, 23, 59, 0).InUtc();
      await Assert.That(daily.GetNextOccurrence(utcEnd)).IsNull();

      var negZone = DateTimeZone.ForOffset(UtcOffset.FromHours(-5));
      var posZone = DateTimeZone.ForOffset(UtcOffset.FromHours(5));
      await Assert.That(daily.GetNextOccurrence(Instant.FromUtc(9999, 12, 31, 23, 59, 0).InZone(negZone))).IsNull();
      await Assert.That(daily.GetNextOccurrence(Instant.FromUtc(9999, 12, 31, 18, 59, 0).InZone(posZone))).IsNull();
   }

   [Test]
   [Arguments(TransitionResolveMode.Lenient, 3, 0)]
   [Arguments(TransitionResolveMode.ShiftForward, 3, 30)]
   [Arguments(TransitionResolveMode.ReturnEndOfIntervalBefore, 1, 59)]
   public async Task CronScheduleHandlesSpringForwardDstGapAcrossResolveModes(
      TransitionResolveMode mode,
      int expectedHour,
      int expectedMinute)
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var cron = CronSchedule.Parse("30 2 * * *".AsSpan());
      var beforeGap = new LocalDateTime(2026, 3, 29, 1, 0, 0).InZoneStrictly(berlin);

      var next = cron.GetNextOccurrence(beforeGap, mode);

      await Assert.That(next.HasValue).IsTrue();

      if (next is { } occurrence)
      {
         await Assert.That(occurrence.Date).IsEqualTo(new LocalDate(2026, 3, 29));
         await Assert.That(occurrence.Hour).IsEqualTo(expectedHour);
         await Assert.That(occurrence.Minute).IsEqualTo(expectedMinute);
      }
   }

   [Test]
   [Arguments(TransitionResolveMode.ReturnEarlier, 2)]
   [Arguments(TransitionResolveMode.ReturnLater, 1)]
   [Arguments(TransitionResolveMode.Lenient, 2)]
   public async Task CronScheduleHandlesFallBackDstOverlapAcrossResolveModes(
      TransitionResolveMode mode,
      int expectedOffsetHours)
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var cron = CronSchedule.Parse("30 2 * * *".AsSpan());
      var beforeOverlap = new LocalDateTime(2026, 10, 25, 0, 30, 0).InZoneStrictly(berlin);

      var next = cron.GetNextOccurrence(beforeOverlap, mode);

      await Assert.That(next.HasValue).IsTrue();

      if (next is { } occurrence)
      {
         await Assert.That(occurrence.LocalDateTime).IsEqualTo(new LocalDateTime(2026, 10, 25, 2, 30, 0));
         await Assert.That(occurrence.Offset).IsEqualTo(UtcOffset.FromHours(expectedOffsetHours));
      }
   }

   [Test]
   [Arguments(RecurrenceFrequency.Minutely, 15, 4)]
   [Arguments(RecurrenceFrequency.Hourly, 6, 4)]
   [Arguments(RecurrenceFrequency.Daily, 3, 5)]
   [Arguments(RecurrenceFrequency.Weekly, 2, 5)]
   [Arguments(RecurrenceFrequency.Monthly, 1, 6)]
   [Arguments(RecurrenceFrequency.Yearly, 1, 5)]
   public async Task RecurrenceRuleEnumeratesExactCountAcrossAllFrequencies(
      RecurrenceFrequency frequency,
      int interval,
      int takeCount)
   {
      var rule = RecurrenceRule.Create(frequency)
         .Every(interval)
         .Take(takeCount)
         .Build();

      var start = Instant.FromUtc(2026, 1, 15, 9, 0, 0).InUtc();
      var items = rule.EnumerateOccurrences(start).ToArray();

      await Assert.That(items.Length).IsEqualTo(takeCount);
      await Assert.That(items[0]).IsEqualTo(start);

      for (var i = 1; i < items.Length; i++)
      {
         await Assert.That(items[i].ToInstant() > items[i - 1].ToInstant()).IsTrue();
      }

      var afterFirst = rule.GetNextOccurrence(start, items[0]);
      await Assert.That(afterFirst).IsEqualTo(items[1]);
   }

   [Test]
   [Arguments(31, 2024, 1, 31, 2024, 2, 29, 2024, 3, 31)]
   [Arguments(-1, 2025, 1, 31, 2025, 2, 28, 2025, 3, 31)]
   [Arguments(-1, 2024, 1, 31, 2024, 2, 29, 2024, 3, 31)]
   [Arguments(15, 2026, 1, 15, 2026, 2, 15, 2026, 3, 15)]
   public async Task RecurrenceRuleMonthlyOnDayOfMonthHandlesLastDayAndClamping(
      int dayOfMonth,
      int y1,
      int m1,
      int d1,
      int y2,
      int m2,
      int d2,
      int y3,
      int m3,
      int d3)
   {
      var rule = RecurrenceRule.Create(RecurrenceFrequency.Monthly)
         .OnDayOfMonth(dayOfMonth)
         .Take(3)
         .Build();

      var start = Instant.FromUtc(y1, m1, d1, 10, 0, 0).InUtc();
      var items = rule.EnumerateOccurrences(start).ToArray();

      await Assert.That(items.Length).IsEqualTo(3);
      await Assert.That(items[0].Date).IsEqualTo(new LocalDate(y1, m1, d1));
      await Assert.That(items[1].Date).IsEqualTo(new LocalDate(y2, m2, d2));
      await Assert.That(items[2].Date).IsEqualTo(new LocalDate(y3, m3, d3));
   }

   [Test]
   public async Task RecurrenceRuleWeeklyByDayNthWeekdayUntilAndYear9999BoundsWork()
   {
      var weekly = RecurrenceRule.Create(RecurrenceFrequency.Weekly)
         .OnDays(DayOfWeekMask.Monday | DayOfWeekMask.Wednesday | DayOfWeekMask.Friday)
         .Take(6)
         .Build();

      var start = Instant.FromUtc(2026, 6, 1, 9, 0, 0).InUtc();
      var weeklyHits = weekly.EnumerateOccurrences(start).ToArray();

      await Assert.That(weeklyHits.Length).IsEqualTo(6);
      await Assert.That(weeklyHits[0].DayOfWeek).IsEqualTo(IsoDayOfWeek.Monday);
      await Assert.That(weeklyHits[1].DayOfWeek).IsEqualTo(IsoDayOfWeek.Wednesday);
      await Assert.That(weeklyHits[2].DayOfWeek).IsEqualTo(IsoDayOfWeek.Friday);
      await Assert.That(weeklyHits[3].Date).IsEqualTo(new LocalDate(2026, 6, 8));

      var lastFriday = RecurrenceRule.Create(RecurrenceFrequency.Monthly)
         .OnNthWeekdayOfMonth(-1, IsoDayOfWeek.Friday)
         .Take(3)
         .Build();

      var lastFridays = lastFriday.EnumerateOccurrences(Instant.FromUtc(2026, 1, 1, 15, 0, 0).InUtc()).ToArray();
      await Assert.That(lastFridays.Length).IsEqualTo(3);
      await Assert.That(lastFridays[0].Date).IsEqualTo(new LocalDate(2026, 1, 30));
      await Assert.That(lastFridays[1].Date).IsEqualTo(new LocalDate(2026, 2, 27));
      await Assert.That(lastFridays[2].Date).IsEqualTo(new LocalDate(2026, 3, 27));

      var boundedUntil = RecurrenceRule.Create(RecurrenceFrequency.Daily)
         .Until(Instant.FromUtc(2026, 1, 3, 9, 0, 0))
         .Build();

      var untilHits = boundedUntil.EnumerateOccurrences(Instant.FromUtc(2026, 1, 1, 9, 0, 0).InUtc()).ToArray();
      await Assert.That(untilHits.Length).IsEqualTo(3);

      var hugeStep = RecurrenceRule.Create(RecurrenceFrequency.Yearly)
         .Every(100_000)
         .Take(5)
         .Build();

      var hugeHits = hugeStep.EnumerateOccurrences(Instant.FromUtc(2026, 1, 1, 0, 0, 0).InUtc()).ToArray();
      await Assert.That(hugeHits.Length).IsEqualTo(1);

      var posOffset = DateTimeZone.ForOffset(UtcOffset.FromHours(14));
      var negOffset = DateTimeZone.ForOffset(UtcOffset.FromHours(-12));
      var nearMaxDaily = RecurrenceRule.Create(RecurrenceFrequency.Daily).Take(5).Build();

      var posHits = nearMaxDaily.EnumerateOccurrences(Instant.FromUtc(9999, 12, 30, 0, 0, 0).InZone(posOffset)).ToArray();
      var negHits = nearMaxDaily.EnumerateOccurrences(Instant.FromUtc(9999, 12, 30, 20, 0, 0).InZone(negOffset)).ToArray();
      await Assert.That(posHits.Length >= 1 && posHits.Length <= 3).IsTrue();
      await Assert.That(negHits.Length >= 1 && negHits.Length <= 3).IsTrue();
   }

   [Test]
   public async Task RecurrenceRuleBuilderRejectsInvalidArguments()
   {
      await Assert.That(() => RecurrenceRule.Create((RecurrenceFrequency)99)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Daily).Every(0)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Daily).Every(-2)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Daily).OnDays((DayOfWeekMask)0x80)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Monthly).OnDayOfMonth(0)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Monthly).OnDayOfMonth(-2)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Monthly).OnDayOfMonth(32)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Monthly).OnNthWeekdayOfMonth(0, IsoDayOfWeek.Monday)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Monthly).OnNthWeekdayOfMonth(6, IsoDayOfWeek.Monday)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Monthly).OnNthWeekdayOfMonth(1, IsoDayOfWeek.None)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Daily).Take(0)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Daily).WithResolveMode((TransitionResolveMode)99)).ThrowsExactly<ArgumentOutOfRangeException>();
   }
}
