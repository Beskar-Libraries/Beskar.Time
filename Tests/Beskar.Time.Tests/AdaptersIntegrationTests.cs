using System.Text.Json;
using Beskar.Audit.Contracts.Enums;
using Beskar.Audit.DependencyInjection;
using Beskar.Time.AspNetCore;
using Beskar.Time.Audit;
using Beskar.Time.Calendars;
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.DependencyInjection;
using Beskar.Time.Extensions;
using Beskar.Time.Observers;
using Beskar.Time.Tests.Support;
using Beskar.Time.TimeZones;
using Beskar.Time.Validation;
using Beskar.Validation.Contracts.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Beskar.Time.Tests;

public sealed class AdaptersIntegrationTests
{
   [Test]
   public async Task ValidationAdapterValidatesInstantsDatesAgesBusinessDaysZonesAndCron()
   {
      var clock = FakeClock.FromUtc(2026, 6, 15, 12, 0, 0);
      var outcome = RunValidationChecks(clock);

      await Assert.That(outcome.PastOk).IsTrue();
      await Assert.That(outcome.ZoneOk).IsTrue();
      await Assert.That(outcome.FutureFail).IsFalse();
      await Assert.That(outcome.AgeFail).IsFalse();
      await Assert.That(outcome.HolidayFail).IsFalse();
      await Assert.That(outcome.DurationFail).IsFalse();
      await Assert.That(outcome.ZoneFail).IsFalse();
      await Assert.That(outcome.CronFail).IsFalse();
      await Assert.That(outcome.IsValid).IsFalse();
      await Assert.That(outcome.ErrorCount).IsEqualTo(6);
   }

   private static (bool PastOk, bool ZoneOk, bool FutureFail, bool AgeFail, bool HolidayFail, bool DurationFail, bool ZoneFail, bool CronFail, bool IsValid, int ErrorCount) RunValidationChecks(FakeClock clock)
   {
      var ctx = new ValidationContext(options: ValidationOptions.Default);

      var pastOk = ctx.ValidateNotInFuture("CreatedAt", clock.GetCurrentInstant().Minus(1.Hours()), clock);
      var futureFail = ctx.ValidateNotInFuture("ScheduledAt", clock.GetCurrentInstant().Plus(1.Hours()), clock);
      var ageFail = ctx.ValidateMinimumAge("BirthDate", new LocalDate(2010, 6, 16), 18, new LocalDate(2026, 6, 15));
      var holidayFail = ctx.ValidateBusinessDay("SettlementDate", new LocalDate(2026, 4, 3), BusinessCalendars.GermanyNational);
      var durationFail = ctx.ValidateDuration("Timeout", Duration.Zero, requirePositive: true);
      var zoneOk = ctx.ValidateTimeZoneId("Zone", "Europe/Berlin");
      var zoneFail = ctx.ValidateTimeZoneId("BadZone", "Invalid/Zone");
      var cronFail = ctx.ValidateCronExpression("Schedule", "not a cron");

      using var result = ctx.Complete();
      return (pastOk, zoneOk, futureFail, ageFail, holidayFail, durationFail, zoneFail, cronFail, result.IsValid, result.Errors.Length);
   }

   [Test]
   public async Task EntityFrameworkCoreAdapterPersistsAndReloadsAllTimeTypesInSqlite()
   {
      await using var connection = new SqliteConnection("Data Source=:memory:");
      await connection.OpenAsync();

      var options = new DbContextOptionsBuilder<TestTimeDbContext>()
         .UseSqlite(connection)
         .Options;

      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var createdUtc = Instant.FromUtc(2026, 12, 31, 17, 41, 34, 123, 456, 789);
      var zoned = createdUtc.InZone(berlin);
      var expected = new TestTimeEntity
      {
         Label = "roundtrip-all",
         CreatedUtc = createdUtc,
         Elapsed = 3.Hours() + 15.Minutes() + Duration.FromNanoseconds(42),
         CalendarDate = new LocalDate(2026, 12, 31),
         WallTime = new LocalTime(18, 41, 34, 123),
         LocalTimestamp = new LocalDateTime(2026, 12, 31, 18, 41, 34, 123),
         Offset = UtcOffset.FromHours(1),
         OffsetTimestamp = zoned.OffsetDateTime,
         OffsetDay = zoned.Date.WithOffset(zoned.Offset),
         OffsetClockTime = zoned.TimeOfDay.WithOffset(zoned.Offset),
         ZonedTimestamp = zoned,
         BillingMonth = new YearMonth(2026, 12),
         RenewalDay = new AnnualDate(2, 29),
         ZoneId = new TimeZoneId("Europe/Berlin"),
         RetentionPeriod = new Period(years: 7, months: 6, days: 1),
         ActiveDates = new DateInterval(new LocalDate(2026, 1, 1), new LocalDate(2026, 12, 31)),
         ActiveWindow = new Interval(createdUtc, null)
      };

      await using (var writeDb = new TestTimeDbContext(options))
      {
         await writeDb.Database.EnsureCreatedAsync();
         writeDb.Entries.Add(expected);
         await writeDb.SaveChangesAsync();
      }

      await using (var readDb = new TestTimeDbContext(options))
      {
         var loaded = await readDb.Entries.AsNoTracking().SingleAsync();
         await Assert.That(loaded.CreatedUtc).IsEqualTo(expected.CreatedUtc);
         await Assert.That(loaded.Elapsed).IsEqualTo(expected.Elapsed);
         await Assert.That(loaded.CalendarDate).IsEqualTo(expected.CalendarDate);
         await Assert.That(loaded.WallTime).IsEqualTo(expected.WallTime);
         await Assert.That(loaded.LocalTimestamp).IsEqualTo(expected.LocalTimestamp);
         await Assert.That(loaded.Offset).IsEqualTo(expected.Offset);
         await Assert.That(loaded.OffsetTimestamp).IsEqualTo(expected.OffsetTimestamp);
         await Assert.That(loaded.ZonedTimestamp).IsEqualTo(expected.ZonedTimestamp);
         await Assert.That(loaded.BillingMonth).IsEqualTo(expected.BillingMonth);
         await Assert.That(loaded.RenewalDay).IsEqualTo(expected.RenewalDay);
         await Assert.That(loaded.ZoneId).IsEqualTo(expected.ZoneId);
         await Assert.That(loaded.RetentionPeriod).IsEqualTo(expected.RetentionPeriod);
         await Assert.That(loaded.ActiveDates).IsEqualTo(expected.ActiveDates);
         await Assert.That(loaded.ActiveWindow).IsEqualTo(expected.ActiveWindow);
      }
   }

   [Test]
   public async Task AspNetCoreMiddlewareAndAuditAdapterEnforceScopesHeaderSecurityAndHttpDates()
   {
      var fakeClock = FakeClock.FromUtc(2026, 7, 1, 12, 0, 0);
      var auditSink = new TestAuditCaptureSink();

      var services = new ServiceCollection();
      services.AddBeskarAudit().AddSink(auditSink);
      services.AddBeskarTime(o =>
         {
            o.CustomClock = fakeClock;
            o.DefaultTimeZoneId = "UTC";
         })
         .UseBeskarAudit()
         .AddAspNetCore(o =>
         {
            o.HeaderName = "X-Time-Zone";
            o.QueryParameterName = "tz";
            o.DefaultTimeZoneId = "UTC";
            o.RejectInvalidHeaderWithBadRequest = true;
         });

      await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
      {
         ValidateOnBuild = true,
         ValidateScopes = true
      });

      var jsonOpts = provider.GetRequiredService<IOptions<JsonOptions>>().Value;
      var serialized = JsonSerializer.Serialize(fakeClock.GetCurrentInstant().InUtc(), jsonOpts.SerializerOptions);
      await Assert.That(serialized).IsEqualTo("\"2026-07-01T12:00:00+00:00[UTC]\"");

      var middleware = provider.GetRequiredService<BeskarRequestTimeZoneMiddleware>();

      await using (var validScope = provider.CreateAsyncScope())
      {
         var httpCtx = new DefaultHttpContext { RequestServices = validScope.ServiceProvider };
         httpCtx.Request.Headers["X-Time-Zone"] = "Europe/Berlin";
         httpCtx.Request.Headers["If-Modified-Since"] = "Wed, 01 Jul 2026 12:00:00 GMT";

         string? seenZone = null;
         var seenFromRequest = false;
         var seenHour = -1;

         await middleware.InvokeAsync(httpCtx, ctx =>
         {
            var accessor = ctx.RequestServices.GetRequiredService<IRequestTimeZoneAccessor>();
            seenZone = accessor.TimeZone.Id;
            seenFromRequest = accessor.WasResolvedFromRequest;
            seenHour = accessor.Clock.GetCurrentZonedDateTime().Hour;
            ctx.Response.SetLastModified(fakeClock.GetCurrentInstant());
            return Task.CompletedTask;
         });

         await Assert.That(seenZone).IsEqualTo("Europe/Berlin");
         await Assert.That(seenFromRequest).IsTrue();
         await Assert.That(seenHour).IsEqualTo(14);
         await Assert.That(httpCtx.Response.Headers.LastModified.ToString()).IsEqualTo("Wed, 01 Jul 2026 12:00:00 GMT");
         await Assert.That(httpCtx.Request.TryGetIfModifiedSince(out var ifMod)).IsTrue();
         await Assert.That(ifMod).IsEqualTo(Instant.FromUtc(2026, 7, 1, 12, 0, 0));
      }

      await using (var badScope = provider.CreateAsyncScope())
      {
         var badCtx = new DefaultHttpContext { RequestServices = badScope.ServiceProvider };
         badCtx.Request.Headers["X-Time-Zone"] = "Evil/Zone\r\nInjected";
         var nextInvoked = false;

         await middleware.InvokeAsync(badCtx, _ =>
         {
            nextInvoked = true;
            return Task.CompletedTask;
         });

         await Assert.That(nextInvoked).IsFalse();
         await Assert.That(badCtx.Response.StatusCode).IsEqualTo(StatusCodes.Status400BadRequest);
      }

      var driftMonitor = new ClockDriftMonitor(
         fakeClock,
         fakeClock,
         250.Milliseconds(),
         provider.GetRequiredService<TimeObserverDispatcher>());

      fakeClock.JumpWallClock(2.Seconds());
      var driftResult = driftMonitor.CheckDrift();
      await Assert.That(driftResult.Failed).IsTrue();

      var auditRecords = auditSink.Records;
      await Assert.That(auditRecords.Length).IsGreaterThanOrEqualTo(2);
      await Assert.That(auditRecords.Any(r => r.EventCode == "time.clock_drift_check" && r.Severity == AuditSeverity.Security)).IsTrue();
      await Assert.That(auditRecords.Any(r => r.EventCode == "time.request_time_zone_resolution" && r.Severity == AuditSeverity.Warning)).IsTrue();
      await Assert.That(auditRecords.All(r => r.ScopeId is null || (!r.ScopeId.Contains('\r') && !r.ScopeId.Contains('\n')))).IsTrue();
   }
}
