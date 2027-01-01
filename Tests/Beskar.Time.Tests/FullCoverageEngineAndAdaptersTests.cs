using System.Globalization;
using System.Text;
using Beskar.Time.Calendars;
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.Formatting;
using Beskar.Time.Observers;
using Beskar.Time.Scheduling;
using Beskar.Time.Tests.Support;
using Beskar.Time.TimeZones;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Beskar.Time.Tests;

public sealed class FullCoverageEngineAndAdaptersTests
{
   [Test]
   public async Task EntityFrameworkCoreTicksModePersistsQueriesAndSortsUnixTicksAccurately()
   {
      await using var connection = new SqliteConnection("Data Source=:memory:");
      await connection.OpenAsync();

      var options = new DbContextOptionsBuilder<TestTicksTimeDbContext>()
         .UseSqlite(connection)
         .Options;

      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var early = Instant.FromUtc(2026, 2, 1, 8, 0, 0);
      var late = Instant.FromUtc(2026, 9, 1, 8, 0, 0);

      await using (var db = new TestTicksTimeDbContext(options))
      {
         await db.Database.EnsureCreatedAsync();

         db.Entries.AddRange(
            BuildTicksEntity("early", early, berlin),
            BuildTicksEntity("late", late, berlin));

         await db.SaveChangesAsync();
      }

      await using (var readDb = new TestTicksTimeDbContext(options))
      {
         var cutoff = Instant.FromUtc(2026, 5, 1, 0, 0, 0);
         var results = await readDb.Entries.AsNoTracking()
            .Where(e => e.CreatedUtc >= cutoff)
            .OrderByDescending(e => e.CreatedUtc)
            .ToListAsync();

         await Assert.That(results.Count).IsEqualTo(1);
         await Assert.That(results[0].Label).IsEqualTo("late");
         await Assert.That(results[0].CreatedUtc).IsEqualTo(late);
      }
   }

   [Test]
   public async Task NumericDurationBclInteropZonedClockAndFakeClockCoverAllHelpers()
   {
      await Assert.That(2.Weeks()).IsEqualTo(Duration.FromDays(14));
      await Assert.That(3.Days()).IsEqualTo(Duration.FromDays(3));
      await Assert.That(4.Hours()).IsEqualTo(Duration.FromHours(4));
      await Assert.That(5.Minutes()).IsEqualTo(Duration.FromMinutes(5));
      await Assert.That(6.Seconds()).IsEqualTo(Duration.FromSeconds(6));
      await Assert.That(7.Milliseconds()).IsEqualTo(Duration.FromMilliseconds(7));
      await Assert.That(8.Microseconds()).IsEqualTo(Duration.FromMicroseconds(8));
      await Assert.That(9.Nanoseconds()).IsEqualTo(Duration.FromNanoseconds(9));

      await Assert.That(4L.Hours()).IsEqualTo(Duration.FromHours(4));
      await Assert.That(5L.Minutes()).IsEqualTo(Duration.FromMinutes(5));
      await Assert.That(6L.Seconds()).IsEqualTo(Duration.FromSeconds(6));
      await Assert.That(7L.Milliseconds()).IsEqualTo(Duration.FromMilliseconds(7));
      await Assert.That(8L.Microseconds()).IsEqualTo(Duration.FromMicroseconds(8));
      await Assert.That(9L.Nanoseconds()).IsEqualTo(Duration.FromNanoseconds(9));

      var utcDt = new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc);
      await Assert.That(utcDt.ToInstantUtc()).IsEqualTo(Instant.FromUtc(2026, 6, 1, 10, 0, 0));
      await Assert.That(utcDt.ToLocalDateTime()).IsEqualTo(new LocalDateTime(2026, 6, 1, 10, 0, 0));
      await Assert.That(TimeSpan.FromHours(2).ToUtcOffset()).IsEqualTo(UtcOffset.FromHours(2));

      var fake = FakeClock.FromUtc(2026, 6, 1, 10, 0, 0);
      fake.AutoAdvance = Duration.Zero;
      await Assert.That(fake.AutoAdvance).IsEqualTo(Duration.Zero);
      fake.AdvanceMinutes(10);
      fake.AdvanceHours(1);
      fake.AdvanceDays(2);
      fake.AdvanceMonotonic(5.Seconds());
      fake.SetLocalTimeZone(TimeZoneInfo.Utc);
      await Assert.That(fake.LocalTimeZone).IsEqualTo(TimeZoneInfo.Utc);
      await Assert.That(fake.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 3, 11, 10, 0));
      fake.Reset(Instant.UnixEpoch);
      await Assert.That(fake.GetCurrentInstant()).IsEqualTo(Instant.UnixEpoch);
      await Assert.That(() => fake.AdvanceMonotonic(Duration.FromSeconds(-1))).ThrowsExactly<ArgumentOutOfRangeException>();

      var zc = fake.InUtc().InZone(DateTimeZoneProviders.System.GetZone("Europe/Berlin"));
      await Assert.That(zc.GetCurrentInstant()).IsEqualTo(Instant.UnixEpoch);
      await Assert.That(zc.GetCurrentOffsetDateTime().Offset).IsEqualTo(UtcOffset.FromHours(1));
      await Assert.That(zc.GetCurrentTimeOfDay()).IsEqualTo(new LocalTime(1, 0, 0));
   }

   [Test]
   public async Task TimeObserverDispatcherShieldsAsyncAndSyncObserversAndHttpDateValidatesErrors()
   {
      var recorder = new RecordingTimeObserver();
      var dispatcher = new TimeObserverDispatcher([new ThrowingTimeObserver(), new AsyncThrowingTimeObserver(), recorder]);

      await dispatcher.DispatchAsync(new TimeEvent(TimeOperationKind.CronEvaluation, true, Instant.UnixEpoch));
      dispatcher.DispatchFireAndForget(new TimeEvent(TimeOperationKind.RecurrenceEvaluation, true, Instant.UnixEpoch));

      await Assert.That(recorder.Events.Length).IsEqualTo(2);

      var httpTinyOk = TryFormatHttpTinyBuffers(Instant.UnixEpoch);
      await Assert.That(httpTinyOk).IsFalse();

      var httpUtf8Ok = TryRoundtripHttpUtf8(Instant.FromUtc(2026, 12, 31, 18, 41, 34));
      await Assert.That(httpUtf8Ok).IsTrue();

      await Assert.That(HttpDateFormat.TryParse("short".AsSpan(), out _)).IsFalse();
      await Assert.That(HttpDateFormat.TryParse("Thu, 31 Dec 2026 18:41:34 UTC".AsSpan(), out _)).IsFalse();
      await Assert.That(HttpDateFormat.TryParse("Xyz, 31 Dec 2026 18:41:34 GMT".AsSpan(), out _)).IsFalse();
      await Assert.That(HttpDateFormat.TryParse("Thu, 31 Xyz 2026 18:41:34 GMT".AsSpan(), out _)).IsFalse();
      await Assert.That(HttpDateFormat.TryParse("Thu, 32 Dec 2026 18:41:34 GMT".AsSpan(), out _)).IsFalse();
      await Assert.That(HttpDateFormat.TryParse(Encoding.ASCII.GetBytes("short"), out _)).IsFalse();
      await Assert.That(HttpDateFormat.TryParse([0xFF, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20], out _)).IsFalse();

      var zonedUtf8 = Encoding.ASCII.GetBytes("2026-12-31T18:41:34+01:00[Europe/Berlin]");
      await Assert.That(ZonedDateTimeFormat.TryParse(zonedUtf8, out var parsedZoned)).IsTrue();
      await Assert.That(ZonedDateTimeFormat.Format(parsedZoned)).IsEqualTo("2026-12-31T18:41:34+01:00[Europe/Berlin]");
      await Assert.That(ZonedDateTimeFormat.TryParse([0xFF], out _)).IsFalse();

      var cron = CronSchedule.Parse("0 9 * * MON-FRI");
      var nextFromInstant = cron.GetNextOccurrence(Instant.FromUtc(2026, 5, 15, 18, 0, 0), DateTimeZone.Utc);
      await Assert.That(nextFromInstant.HasValue).IsTrue();
      await Assert.That(nextFromInstant.GetValueOrDefault().Date).IsEqualTo(new LocalDate(2026, 5, 18));
      await Assert.That(() => cron.EnumerateOccurrences(Instant.UnixEpoch.InUtc(), -1).ToArray()).ThrowsExactly<ArgumentOutOfRangeException>();

      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Daily).Every(0)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Monthly).OnDayOfMonth(0)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Monthly).OnNthWeekdayOfMonth(0, IsoDayOfWeek.Monday)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Monthly).OnNthWeekdayOfMonth(1, IsoDayOfWeek.None)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => RecurrenceRule.Create(RecurrenceFrequency.Daily).Take(0)).ThrowsExactly<ArgumentOutOfRangeException>();

      var withMode = RecurrenceRule.Create(RecurrenceFrequency.Daily).WithResolveMode(TransitionResolveMode.ShiftForward).Take(1).Build();
      await Assert.That(withMode.ResolveMode).IsEqualTo(TransitionResolveMode.ShiftForward);
   }

   private static bool TryFormatHttpTinyBuffers(Instant instant)
   {
      Span<char> tinyChars = stackalloc char[10];
      Span<byte> tinyBytes = stackalloc byte[10];
      return HttpDateFormat.TryFormat(instant, tinyChars, out _) || HttpDateFormat.TryFormat(instant, tinyBytes, out _);
   }

   private static bool TryRoundtripHttpUtf8(Instant instant)
   {
      Span<byte> utf8 = stackalloc byte[HttpDateFormat.ImfFixdateLength];
      return HttpDateFormat.TryFormat(instant, utf8, out var written)
         && HttpDateFormat.TryParse(utf8[..written], out var parsed)
         && parsed == instant;
   }

   private static TestTimeEntity BuildTicksEntity(string label, Instant createdUtc, DateTimeZone zone)
   {
      var zoned = createdUtc.InZone(zone);

      return new TestTimeEntity
      {
         Label = label,
         CreatedUtc = createdUtc,
         Elapsed = 15.Minutes(),
         CalendarDate = zoned.Date,
         WallTime = zoned.TimeOfDay,
         LocalTimestamp = zoned.LocalDateTime,
         Offset = zoned.Offset,
         OffsetTimestamp = zoned.OffsetDateTime,
         OffsetDay = zoned.Date.WithOffset(zoned.Offset),
         OffsetClockTime = zoned.TimeOfDay.WithOffset(zoned.Offset),
         ZonedTimestamp = zoned,
         BillingMonth = zoned.Date.ToYearMonth(),
         RenewalDay = zoned.Date.ToAnnualDate(),
         ZoneId = zone.TimeZoneId,
         RetentionPeriod = Period.FromDays(30),
         ActiveDates = new DateInterval(zoned.Date, zoned.Date.PlusDays(1)),
         ActiveWindow = new Interval(createdUtc, createdUtc.PlusHours(1))
      };
   }
}
