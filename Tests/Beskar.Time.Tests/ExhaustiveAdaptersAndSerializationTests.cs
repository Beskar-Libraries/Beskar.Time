using System.Globalization;
using System.Text.Json;
using Beskar.Audit.Contracts.Enums;
using Beskar.Audit.DependencyInjection;
using Beskar.Time.AspNetCore;
using Beskar.Time.Audit;
using Beskar.Time.Calendars;
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.DependencyInjection;
using Beskar.Time.EntityFrameworkCore.Converters;
using Beskar.Time.Extensions;
using Beskar.Time.Serialization;
using Beskar.Time.Tests.Support;
using Beskar.Time.TimeZones;
using Beskar.Time.Validation;
using Beskar.Validation.Contracts.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;
using MvcJsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

namespace Beskar.Time.Tests;

public sealed class ExhaustiveAdaptersAndSerializationTests
{
   [Test]
   public async Task ValidationAdapterCoversEveryMethodPassAndFailBranch()
   {
      var clock = FakeClock.FromUtc(2026, 6, 15, 12, 0, 0);
      var outcome = RunAllValidations(clock);

      await Assert.That(outcome.AllPassSucceeded).IsTrue();
      await Assert.That(outcome.FailErrorCount).IsEqualTo(16);
      await Assert.That(outcome.FailCodes).Contains(TimeValidationErrorCodes.OutOfRange);
      await Assert.That(outcome.FailCodes).Contains(TimeValidationErrorCodes.MustNotBeInFuture);
      await Assert.That(outcome.FailCodes).Contains(TimeValidationErrorCodes.MustNotBeInPast);
      await Assert.That(outcome.FailCodes).Contains(TimeValidationErrorCodes.MinimumAgeNotMet);
      await Assert.That(outcome.FailCodes).Contains(TimeValidationErrorCodes.NotABusinessDay);
      await Assert.That(outcome.FailCodes).Contains(TimeValidationErrorCodes.DurationMustBePositive);
      await Assert.That(outcome.FailCodes).Contains(TimeValidationErrorCodes.DurationMustBeNonNegative);
      await Assert.That(outcome.FailCodes).Contains(TimeValidationErrorCodes.IntervalMustBeBounded);
      await Assert.That(outcome.FailCodes).Contains(TimeValidationErrorCodes.IntervalLengthOutOfRange);
      await Assert.That(outcome.FailCodes).Contains(TimeValidationErrorCodes.InvalidTimeZone);
      await Assert.That(outcome.FailCodes).Contains(TimeValidationErrorCodes.ZoneMismatch);
      await Assert.That(outcome.FailCodes).Contains(TimeValidationErrorCodes.InvalidCronExpression);
      await Assert.That(outcome.FailCodes).Contains(TimeValidationErrorCodes.InvalidPeriod);
   }

   [Test]
   public async Task EntityFrameworkCoreAdapterSupportsBothTicksAndIsoModesQueriesAndExtraConverters()
   {
      await using var connection = new SqliteConnection("Data Source=:memory:");
      await connection.OpenAsync();

      var options = new DbContextOptionsBuilder<TestTicksTimeDbContext>()
         .UseSqlite(connection)
         .Options;

      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var t1 = Instant.FromUtc(2026, 1, 15, 10, 0, 0);
      var t2 = Instant.FromUtc(2026, 6, 15, 10, 0, 0);

      await using (var db = new TestTicksTimeDbContext(options))
      {
         await db.Database.EnsureCreatedAsync();

         db.Entries.AddRange(
            CreateEntity("first", t1, berlin),
            CreateEntity("second", t2, berlin));

         await db.SaveChangesAsync();
      }

      await using (var readDb = new TestTicksTimeDbContext(options))
      {
         var cutoff = Instant.FromUtc(2026, 3, 1, 0, 0, 0);
         var filtered = await readDb.Entries.AsNoTracking().Where(x => x.CreatedUtc >= cutoff).OrderBy(x => x.CreatedUtc).ToListAsync();

         await Assert.That(filtered.Count).IsEqualTo(1);
         await Assert.That(filtered[0].Label).IsEqualTo("second");
         await Assert.That(filtered[0].OffsetDay).IsEqualTo(new OffsetDate(new LocalDate(2026, 6, 15), UtcOffset.FromHours(2)));
         await Assert.That(filtered[0].OffsetClockTime).IsEqualTo(new OffsetTime(new LocalTime(12, 0, 0), UtcOffset.FromHours(2)));
      }

      var durTicksConverter = new DurationTicksValueConverter();
      var dur = 90.Minutes();
      var ticks = durTicksConverter.ConvertToProviderTyped(dur);
      await Assert.That(durTicksConverter.ConvertFromProviderTyped(ticks)).IsEqualTo(dur);

      var ltIso = new LocalTimeIsoStringValueConverter();
      var lt = new LocalTime(14, 15, 16, 123, 456, 789);
      await Assert.That(ltIso.ConvertFromProviderTyped(ltIso.ConvertToProviderTyped(lt))).IsEqualTo(lt);

      var ldtIso = new LocalDateTimeIsoStringValueConverter();
      var ldt = new LocalDateTime(2026, 12, 31, 14, 15, 16, 123, 456, 789);
      await Assert.That(ldtIso.ConvertFromProviderTyped(ldtIso.ConvertToProviderTyped(ldt))).IsEqualTo(ldt);
   }

   [Test]
   public async Task AspNetCoreMiddlewareHandlesHeaderSmugglingQueryFallbackMvcJsonAndConditionalHttpDates()
   {
      var fakeClock = FakeClock.FromUtc(2026, 7, 1, 12, 0, 0);
      var auditSink = new TestAuditCaptureSink();

      var services = new ServiceCollection();
      services.AddBeskarAudit().AddSink(auditSink);
      services.AddBeskarTime(o => o.CustomClock = fakeClock)
         .UseBeskarAudit()
         .AddAspNetCore(o =>
         {
            o.HeaderName = "X-Time-Zone";
            o.QueryParameterName = "tz";
            o.DefaultTimeZoneId = "UTC";
            o.RejectInvalidHeaderWithBadRequest = true;
         });

      await using var strictProvider = services.BuildServiceProvider(new ServiceProviderOptions
      {
         ValidateOnBuild = true,
         ValidateScopes = true
      });

      var httpJson = strictProvider.GetRequiredService<IOptions<HttpJsonOptions>>().Value;
      var mvcJson = strictProvider.GetRequiredService<IOptions<MvcJsonOptions>>().Value;
      var sampleZoned = fakeClock.GetCurrentInstant().InZone("Europe/Berlin");
      var httpRoundtrip = JsonSerializer.Deserialize<ZonedDateTime>(JsonSerializer.Serialize(sampleZoned, httpJson.SerializerOptions), httpJson.SerializerOptions);
      var mvcRoundtrip = JsonSerializer.Deserialize<ZonedDateTime>(JsonSerializer.Serialize(sampleZoned, mvcJson.JsonSerializerOptions), mvcJson.JsonSerializerOptions);
      await Assert.That(httpRoundtrip).IsEqualTo(sampleZoned);
      await Assert.That(mvcRoundtrip).IsEqualTo(sampleZoned);

      var middleware = strictProvider.GetRequiredService<BeskarRequestTimeZoneMiddleware>();

      await using (var smuggleScope = strictProvider.CreateAsyncScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = smuggleScope.ServiceProvider };
         ctx.Request.Headers.Append("X-Time-Zone", "Europe/Berlin");
         ctx.Request.Headers.Append("X-Time-Zone", "America/New_York");

         await middleware.InvokeAsync(ctx, _ => Task.CompletedTask);
         await Assert.That(ctx.Response.StatusCode).IsEqualTo(StatusCodes.Status400BadRequest);
      }

      await using (var queryScope = strictProvider.CreateAsyncScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = queryScope.ServiceProvider };
         ctx.Request.QueryString = new QueryString("?tz=Asia/Tokyo");
         string? seen = null;

         await middleware.InvokeAsync(ctx, c =>
         {
            seen = c.RequestServices.GetRequiredService<IRequestTimeZoneAccessor>().TimeZone.Id;
            return Task.CompletedTask;
         });

         await Assert.That(seen).IsEqualTo("Asia/Tokyo");
      }

      await using (var noHeaderScope = strictProvider.CreateAsyncScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = noHeaderScope.ServiceProvider };
         var fromReq = true;
         string? seen = null;

         await middleware.InvokeAsync(ctx, c =>
         {
            var acc = c.RequestServices.GetRequiredService<IRequestTimeZoneAccessor>();
            fromReq = acc.WasResolvedFromRequest;
            seen = acc.TimeZone.Id;
            c.Response.SetDate(fakeClock.GetCurrentInstant());
            return Task.CompletedTask;
         });

         await Assert.That(fromReq).IsFalse();
         await Assert.That(seen).IsEqualTo("UTC");
         await Assert.That(ctx.Response.Headers.Date.ToString()).IsEqualTo("Wed, 01 Jul 2026 12:00:00 GMT");

         ctx.Request.Headers["If-Modified-Since"] = "Wed, 01 Jul 2026 12:00:00 GMT";
         await Assert.That(ctx.Request.IsNotModifiedSince(Instant.FromUtc(2026, 7, 1, 12, 0, 0, 999))).IsTrue();
         await Assert.That(ctx.Request.IsNotModifiedSince(Instant.FromUtc(2026, 7, 1, 12, 0, 1))).IsFalse();
      }

      var fallbackServices = new ServiceCollection();
      fallbackServices.AddBeskarTime(o => o.CustomClock = fakeClock)
         .AddAspNetCore(o =>
         {
            o.DefaultTimeZoneId = "Europe/Berlin";
            o.RejectInvalidHeaderWithBadRequest = false;
         });

      await using var fallbackProvider = fallbackServices.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
      var fallbackMiddleware = fallbackProvider.GetRequiredService<BeskarRequestTimeZoneMiddleware>();

      await using (var fallbackScope = fallbackProvider.CreateAsyncScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = fallbackScope.ServiceProvider };
         ctx.Request.Headers["X-Time-Zone"] = "No/SuchZone";
         string? resolvedZone = null;

         await fallbackMiddleware.InvokeAsync(ctx, c =>
         {
            resolvedZone = c.RequestServices.GetRequiredService<IRequestTimeZoneAccessor>().TimeZone.Id;
            return Task.CompletedTask;
         });

         await Assert.That(resolvedZone).IsEqualTo("Europe/Berlin");
      }
   }

   [Test]
   public async Task AuditObserverSanitizesBidiControlsAndShieldsThrowingRecorder()
   {
      var throwingObserver = new BeskarAuditTimeObserver(new ThrowingAuditRecorder(), recordInfoEvents: true);
      await throwingObserver.OnEventAsync(new TimeEvent(
         TimeOperationKind.ClockDriftCheck,
         false,
         Instant.UnixEpoch,
         TimeZoneId: "Europe/Berlin",
         ErrorCode: TimeErrorCode.ClockDriftExceeded,
         ErrorMessage: "drift"));

      var sink = new TestAuditCaptureSink();
      var services = new ServiceCollection();
      services.AddBeskarAudit().AddSink(sink);
      await using var sp = services.BuildServiceProvider();

      var observer = new BeskarAuditTimeObserver(sp.GetRequiredService<Beskar.Audit.Contracts.Interfaces.IAuditRecorder>(), recordInfoEvents: true);
      await observer.OnEventAsync(new TimeEvent(
         TimeOperationKind.LocalMappingResolution,
         true,
         Instant.UnixEpoch,
         TimeZoneId: "Europe/Berlin\u202E\r\nBad",
         ActorId: "actor\t1",
         Detail: new string('X', 700)));

      await Assert.That(sink.Records.Length).IsEqualTo(1);
      var rec = sink.Records[0];
      await Assert.That(rec.Severity).IsEqualTo(AuditSeverity.Info);
      await Assert.That(rec.EventCode).IsEqualTo("time.local_mapping_resolution");
      await Assert.That(rec.ScopeId is null || (!rec.ScopeId.Contains('\r') && !rec.ScopeId.Contains('\u202E'))).IsTrue();
   }

   [Test]
   public async Task JsonConvertersRejectInvalidTokensAndMalformedPayloads()
   {
      await Assert.That(() => JsonSerializer.Deserialize("123", TimeJsonSerializerContext.Default.Instant)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"not-a-date\"", TimeJsonSerializerContext.Default.LocalDate)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"bad\"", TimeJsonSerializerContext.Default.Duration)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"bad\"", TimeJsonSerializerContext.Default.Period)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("\"2026-12-31T18:00:00+02:00[Europe/Berlin]\"", TimeJsonSerializerContext.Default.ZonedDateTime)).ThrowsExactly<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize("{\"start\":\"2026-01-02T00:00:00Z\",\"end\":\"2026-01-01T00:00:00Z\"}", TimeJsonSerializerContext.Default.Interval)).ThrowsExactly<JsonException>();

      var withExtraProp = JsonSerializer.Deserialize("{\"extra\":42,\"start\":\"2026-01-01T00:00:00Z\",\"end\":null}", TimeJsonSerializerContext.Default.Interval);
      await Assert.That(withExtraProp).IsEqualTo(new Interval(Instant.FromUtc(2026, 1, 1), null));
   }

   private static TestTimeEntity CreateEntity(string label, Instant createdUtc, DateTimeZone zone)
   {
      var zoned = createdUtc.InZone(zone);

      return new TestTimeEntity
      {
         Label = label,
         CreatedUtc = createdUtc,
         Elapsed = 45.Minutes(),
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
         RetentionPeriod = Period.FromYears(1),
         ActiveDates = new DateInterval(zoned.Date, zoned.Date.PlusDays(5)),
         ActiveWindow = new Interval(createdUtc, createdUtc.PlusHours(1))
      };
   }

   private static (bool AllPassSucceeded, int FailErrorCount, string[] FailCodes) RunAllValidations(FakeClock clock)
   {
      var now = clock.GetCurrentInstant();
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");

      var passCtx = new ValidationContext(options: ValidationOptions.Default);
      var p1 = passCtx.ValidateInstantRange("Inst", now, now.Minus(1.Hours()), now.Plus(1.Hours()));
      var p2 = passCtx.ValidateNotInFuture("Past", now.Plus(1.Seconds()), clock, allowedSkew: 5.Seconds());
      var p3 = passCtx.ValidateNotInPast("Future", now.Minus(1.Seconds()), clock, allowedSkew: 5.Seconds());
      var p4 = passCtx.ValidateLocalDateRange("Date", new LocalDate(2026, 6, 15), new LocalDate(2026, 1, 1), new LocalDate(2026, 12, 31));
      var p5 = passCtx.ValidateLocalDateTimeRange("Ldt", new LocalDateTime(2026, 6, 15, 12, 0), new LocalDateTime(2026, 1, 1, 0, 0), new LocalDateTime(2026, 12, 31, 23, 59));
      var p6 = passCtx.ValidateMinimumAge("Dob", new LocalDate(2000, 1, 1), 18, new LocalDate(2026, 6, 15));
      var p7 = passCtx.ValidateBusinessDay("Biz", new LocalDate(2026, 6, 15), BusinessCalendars.GermanyNational);
      var p8 = passCtx.ValidateDuration("Dur", 10.Minutes(), requirePositive: true, minInclusive: 1.Minutes(), maxInclusive: 1.Hours());
      var p9 = passCtx.ValidateInterval("Int", Interval.FromStartAndDuration(now, 30.Minutes()), requireBounded: true, minDuration: 5.Minutes(), maxDuration: 1.Hours());
      var p10 = passCtx.ValidateDateInterval("Di", new DateInterval(new LocalDate(2026, 6, 1), new LocalDate(2026, 6, 5)), minDays: 2, maxDays: 10);
      var p11 = passCtx.ValidateTimeZoneId("Tz", "Europe/Berlin");
      var p12 = passCtx.ValidateZonedDateTime("Zdt", now.InZone(berlin), expectedZoneId: "Europe/Berlin", minInstant: now.Minus(1.Hours()), maxInstant: now.Plus(1.Hours()));
      var p13 = passCtx.ValidateCronExpression("Cron", "0 9 * * MON-FRI");
      var p14 = passCtx.ValidatePeriod("Per", Period.FromMonths(3), requireNonZero: true, requireDateOnly: true);

      using var passResult = passCtx.Complete();
      var allPass = p1 && p2 && p3 && p4 && p5 && p6 && p7 && p8 && p9 && p10 && p11 && p12 && p13 && p14 && passResult.IsValid;

      var failCtx = new ValidationContext(options: ValidationOptions.Default);
      failCtx.ValidateInstantRange("Inst", now.Plus(2.Hours()), now.Minus(1.Hours()), now.Plus(1.Hours()));
      failCtx.ValidateNotInFuture("Past", now.Plus(1.Hours()), clock);
      failCtx.ValidateNotInPast("Future", now.Minus(1.Hours()), clock);
      failCtx.ValidateLocalDateRange("Date", new LocalDate(2025, 1, 1), new LocalDate(2026, 1, 1), new LocalDate(2026, 12, 31));
      failCtx.ValidateLocalDateTimeRange("Ldt", new LocalDateTime(2025, 1, 1, 0, 0), new LocalDateTime(2026, 1, 1, 0, 0), new LocalDateTime(2026, 12, 31, 23, 59));
      failCtx.ValidateMinimumAge("Dob", new LocalDate(2015, 1, 1), 18, new LocalDate(2026, 6, 15));
      failCtx.ValidateBusinessDay("Biz", new LocalDate(2026, 4, 3), BusinessCalendars.GermanyNational);
      failCtx.ValidateDuration("DurPos", Duration.Zero, requirePositive: true);
      failCtx.ValidateDuration("DurNeg", Duration.FromSeconds(-1), requireNonNegative: true);
      failCtx.ValidateInterval("IntUnb", Interval.Unbounded, requireBounded: true);
      failCtx.ValidateInterval("IntShort", Interval.FromStartAndDuration(now, 1.Minutes()), minDuration: 5.Minutes());
      failCtx.ValidateDateInterval("DiShort", new DateInterval(new LocalDate(2026, 6, 1), new LocalDate(2026, 6, 1)), minDays: 2);
      failCtx.ValidateTimeZoneId("Tz", "Invalid/Zone");
      failCtx.ValidateZonedDateTime("Zdt", now.InUtc(), expectedZoneId: "Europe/Berlin");
      failCtx.ValidateCronExpression("Cron", "bad");
      failCtx.ValidatePeriod("PerZero", Period.Zero, requireNonZero: true);

      using var failResult = failCtx.Complete();
      var codes = new string[failResult.Errors.Length];

      for (var i = 0; i < failResult.Errors.Length; i++)
      {
         codes[i] = failResult.Errors[i].Code;
      }

      return (allPass, failResult.Errors.Length, codes);
   }
}
