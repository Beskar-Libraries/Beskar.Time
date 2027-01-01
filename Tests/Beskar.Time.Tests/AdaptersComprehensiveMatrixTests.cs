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
using Beskar.Time.Formatting;
using Beskar.Time.Tests.Support;
using Beskar.Time.TimeZones;
using Beskar.Time.Validation;
using Beskar.Validation.Contracts.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;
using MvcJsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

namespace Beskar.Time.Tests;

public sealed class AdaptersComprehensiveMatrixTests
{
   [Test]
   [Arguments(0L, 0L, true)]
   [Arguments(5L, 5L, true)]
   [Arguments(-5L, 0L, true)]
   [Arguments(6L, 5L, false)]
   public async Task ValidationNotInFutureEnforcesExactSkewBoundaries(long offsetSeconds, long skewSeconds, bool expectedValid)
   {
      var clock = FakeClock.FromUtc(2026, 6, 15, 12, 0, 0);
      var value = clock.GetCurrentInstant() + Duration.FromSeconds(offsetSeconds);
      var outcome = RunSingleValidation((ref ValidationContext ctx) =>
         ctx.ValidateNotInFuture("CreatedAt", value, clock, Duration.FromSeconds(skewSeconds)));

      await Assert.That(outcome.Returned).IsEqualTo(expectedValid);
      await Assert.That(outcome.IsValid).IsEqualTo(expectedValid);

      if (!expectedValid)
      {
         await Assert.That(outcome.FirstErrorCode).IsEqualTo(TimeValidationErrorCodes.MustNotBeInFuture);
      }
   }

   [Test]
   [Arguments(0L, 0L, true)]
   [Arguments(-5L, 5L, true)]
   [Arguments(5L, 0L, true)]
   [Arguments(-6L, 5L, false)]
   public async Task ValidationNotInPastEnforcesExactSkewBoundaries(long offsetSeconds, long skewSeconds, bool expectedValid)
   {
      var clock = FakeClock.FromUtc(2026, 6, 15, 12, 0, 0);
      var value = clock.GetCurrentInstant() + Duration.FromSeconds(offsetSeconds);
      var outcome = RunSingleValidation((ref ValidationContext ctx) =>
         ctx.ValidateNotInPast("ExpiresAt", value, clock, Duration.FromSeconds(skewSeconds)));

      await Assert.That(outcome.Returned).IsEqualTo(expectedValid);
      await Assert.That(outcome.IsValid).IsEqualTo(expectedValid);

      if (!expectedValid)
      {
         await Assert.That(outcome.FirstErrorCode).IsEqualTo(TimeValidationErrorCodes.MustNotBeInPast);
      }
   }

   [Test]
   [Arguments(10, true, false, 1, 60, true)]
   [Arguments(0, true, false, null, null, false)]
   [Arguments(0, false, true, null, null, true)]
   [Arguments(-1, false, true, null, null, false)]
   [Arguments(5, false, false, 10, 60, false)]
   [Arguments(61, false, false, 10, 60, false)]
   public async Task ValidationDurationChecksSignAndInclusiveBounds(
      int seconds,
      bool requirePositive,
      bool requireNonNegative,
      int? minSeconds,
      int? maxSeconds,
      bool expectedValid)
   {
      var outcome = RunSingleValidation((ref ValidationContext ctx) =>
         ctx.ValidateDuration(
            "Timeout",
            Duration.FromSeconds(seconds),
            requirePositive,
            requireNonNegative,
            minSeconds.HasValue ? Duration.FromSeconds(minSeconds.Value) : null,
            maxSeconds.HasValue ? Duration.FromSeconds(maxSeconds.Value) : null));

      await Assert.That(outcome.Returned).IsEqualTo(expectedValid);
      await Assert.That(outcome.IsValid).IsEqualTo(expectedValid);
   }

   [Test]
   [Arguments(true, 60, true, 30, 120, true)]
   [Arguments(true, 10, true, 30, 120, false)]
   [Arguments(true, 180, true, 30, 120, false)]
   [Arguments(false, 0, false, null, null, true)]
   [Arguments(false, 0, true, null, null, false)]
   [Arguments(false, 0, false, 30, null, false)]
   public async Task ValidationIntervalChecksBoundednessAndLengthBounds(
      bool bounded,
      int durationSeconds,
      bool requireBounded,
      int? minSeconds,
      int? maxSeconds,
      bool expectedValid)
   {
      var start = Instant.FromUtc(2026, 6, 15, 12, 0, 0);
      var interval = bounded ? new Interval(start, start + Duration.FromSeconds(durationSeconds)) : new Interval(start, null);

      var outcome = RunSingleValidation((ref ValidationContext ctx) =>
         ctx.ValidateInterval(
            "Window",
            interval,
            requireBounded,
            minSeconds.HasValue ? Duration.FromSeconds(minSeconds.Value) : null,
            maxSeconds.HasValue ? Duration.FromSeconds(maxSeconds.Value) : null));

      await Assert.That(outcome.Returned).IsEqualTo(expectedValid);
      await Assert.That(outcome.IsValid).IsEqualTo(expectedValid);
   }

   [Test]
   [Arguments("UTC", true)]
   [Arguments("Europe/Berlin", true)]
   [Arguments("Asia/Tokyo", true)]
   [Arguments("Mars/Phobos", false)]
   [Arguments("Europe/../Berlin", false)]
   [Arguments("", false)]
   public async Task ValidationTimeZoneIdValidatesSpanAndStructOverloads(string zoneId, bool expectedValid)
   {
      var outcome = RunSingleValidation((ref ValidationContext ctx) =>
         ctx.ValidateTimeZoneId("TimeZone", zoneId.AsSpan()));

      await Assert.That(outcome.Returned).IsEqualTo(expectedValid);

      if (!expectedValid)
      {
         await Assert.That(outcome.FirstErrorCode).IsEqualTo(TimeValidationErrorCodes.InvalidTimeZone);
      }
      else
      {
         var structOutcome = RunSingleValidation((ref ValidationContext ctx) =>
            ctx.ValidateTimeZoneId("TimeZoneStruct", new TimeZoneId(zoneId)));
         await Assert.That(structOutcome.Returned).IsTrue();
      }
   }

   [Test]
   [Arguments("*/5 * * * *", true)]
   [Arguments("0 0 L * *", true)]
   [Arguments("@daily", true)]
   [Arguments("invalid cron", false)]
   [Arguments("60 * * * *", false)]
   public async Task ValidationCronExpressionReportsExactErrorCodes(string expression, bool expectedValid)
   {
      var outcome = RunSingleValidation((ref ValidationContext ctx) =>
         ctx.ValidateCronExpression("Schedule", expression.AsSpan()));

      await Assert.That(outcome.Returned).IsEqualTo(expectedValid);

      if (!expectedValid)
      {
         await Assert.That(outcome.FirstErrorCode).IsEqualTo(TimeValidationErrorCodes.InvalidCronExpression);
      }
   }

   [Test]
   public async Task ValidationAllRemainingMethodsBoundaryClampingAndArgumentGuardsWork()
   {
      var t0 = Instant.FromUtc(2026, 1, 1, 0, 0, 0);
      var t1 = Instant.FromUtc(2026, 6, 1, 0, 0, 0);
      var t2 = Instant.FromUtc(2026, 12, 31, 0, 0, 0);
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var minClock = new FakeClock(Instant.MinValue);
      var maxClock = new FakeClock(Instant.MaxValue);
      var hugeInvalid = new string('X', 200);

      var summary = RunBatchValidationChecks(t0, t1, t2, berlin, minClock, maxClock, hugeInvalid);

      await Assert.That(summary.AllExpectedValidPassed).IsTrue();
      await Assert.That(summary.AllExpectedInvalidFailed).IsTrue();
      await Assert.That(summary.ErrorCount).IsEqualTo(13);

      AssertValidationThrows(() =>
      {
         var c = new ValidationContext(options: ValidationOptions.Default);
         try
         {
            c.ValidateInstantRange("X", t1, t2, t0);
         }
         finally
         {
            using var res = c.Complete();
         }
      }, typeof(ArgumentException));

      AssertValidationThrows(() =>
      {
         var c = new ValidationContext(options: ValidationOptions.Default);
         try
         {
            c.ValidateNotInFuture("X", t1, minClock, Duration.FromSeconds(-1));
         }
         finally
         {
            using var res = c.Complete();
         }
      }, typeof(ArgumentOutOfRangeException));

      AssertValidationThrows(() =>
      {
         var c = new ValidationContext(options: ValidationOptions.Default);
         try
         {
            c.ValidateNotInPast("X", t1, minClock, Duration.FromSeconds(-1));
         }
         finally
         {
            using var res = c.Complete();
         }
      }, typeof(ArgumentOutOfRangeException));

      AssertValidationThrows(() =>
      {
         var c = new ValidationContext(options: ValidationOptions.Default);
         try
         {
            c.ValidateMinimumAge("X", new LocalDate(2000, 1, 1), -1, new LocalDate(2026, 1, 1));
         }
         finally
         {
            using var res = c.Complete();
         }
      }, typeof(ArgumentOutOfRangeException));

      AssertValidationThrows(() =>
      {
         var c = new ValidationContext(options: ValidationOptions.Default);
         try
         {
            c.ValidateDuration("X", 1.Seconds(), minInclusive: 10.Seconds(), maxInclusive: 5.Seconds());
         }
         finally
         {
            using var res = c.Complete();
         }
      }, typeof(ArgumentException));

      AssertValidationThrows(() =>
      {
         var c = new ValidationContext(options: ValidationOptions.Default);
         try
         {
            c.ValidateInterval("X", Interval.Unbounded, minDuration: 10.Seconds(), maxDuration: 5.Seconds());
         }
         finally
         {
            using var res = c.Complete();
         }
      }, typeof(ArgumentException));

      AssertValidationThrows(() =>
      {
         var c = new ValidationContext(options: ValidationOptions.Default);
         try
         {
            c.ValidateDateInterval("X", new DateInterval(new LocalDate(2026, 1, 1), new LocalDate(2026, 1, 2)), minDays: 5, maxDays: 2);
         }
         finally
         {
            using var res = c.Complete();
         }
      }, typeof(ArgumentException));

      AssertValidationThrows(() =>
      {
         var c = new ValidationContext(options: ValidationOptions.Default);
         try
         {
            c.ValidateZonedDateTime("X", t1.InUtc(), minInstant: t2, maxInstant: t0);
         }
         finally
         {
            using var res = c.Complete();
         }
      }, typeof(ArgumentException));

      AssertValidationThrows(() =>
      {
         var c = new ValidationContext(options: ValidationOptions.Default);
         try
         {
            c.ValidateLocalDateRange("X", new LocalDate(2026, 1, 1), new LocalDate(2026, 12, 31), new LocalDate(2026, 1, 1));
         }
         finally
         {
            using var res = c.Complete();
         }
      }, typeof(ArgumentException));

      AssertValidationThrows(() =>
      {
         var c = new ValidationContext(options: ValidationOptions.Default);
         try
         {
            c.ValidateLocalDateTimeRange("X", new LocalDateTime(2026, 1, 1, 0, 0, 0), new LocalDateTime(2026, 12, 31, 0, 0, 0), new LocalDateTime(2026, 1, 1, 0, 0, 0));
         }
         finally
         {
            using var res = c.Complete();
         }
      }, typeof(ArgumentException));
   }

   [Test]
   public async Task EntityFrameworkCoreAllTwentyOneValueConvertersRoundTripAndFailClosedOnCorruptData()
   {
      var instant = Instant.FromUtc(2026, 6, 15, 14, 30, 45, 123, 456, 700);
      var instantNano = Instant.FromUtc(2026, 6, 15, 14, 30, 45, 123, 456, 789);
      var duration = Duration.FromSeconds(3661) + Duration.FromNanoseconds(500);
      var localDate = new LocalDate(2026, 6, 15);
      var localTime = new LocalTime(14, 30, 45, 123, 456, 700);
      var localDateTime = new LocalDateTime(localDate, localTime);
      var offset = UtcOffset.FromHoursAndMinutes(5, 30);
      var offsetDateTime = new OffsetDateTime(localDateTime, offset);
      var offsetDate = new OffsetDate(localDate, offset);
      var offsetTime = new OffsetTime(localTime, offset);
      var zdt = instantNano.InZone(DateTimeZoneProviders.System.GetZone("Europe/Berlin"));
      var yearMonth = new YearMonth(2026, 6);
      var annualDate = new AnnualDate(2, 29);
      var zoneId = new TimeZoneId("Europe/Berlin");
      var period = new Period(years: 1, months: 2, days: 3, hours: 4);
      var interval = new Interval(instantNano, instantNano + 2.Hours());
      var dateInterval = new DateInterval(localDate, localDate.PlusDays(10));

      var c1 = new InstantIsoStringValueConverter();
      await Assert.That(RoundTripConverter(c1, instantNano)).IsEqualTo(instantNano);
      await Assert.That(() => c1.ConvertFromProviderExpression.Compile()("corrupt")).ThrowsExactly<FormatException>();

      var c2 = new InstantUnixTicksValueConverter();
      await Assert.That(RoundTripConverter(c2, instant)).IsEqualTo(instant);
      await Assert.That(() => c2.ConvertFromProviderExpression.Compile()(long.MaxValue)).ThrowsExactly<ArgumentOutOfRangeException>();

      var c3 = new InstantDateTimeUtcValueConverter();
      await Assert.That(RoundTripConverter(c3, instant)).IsEqualTo(instant);
      var unspecifiedDt = new DateTime(2026, 6, 15, 14, 30, 45, DateTimeKind.Unspecified);
      await Assert.That(c3.ConvertFromProviderExpression.Compile()(unspecifiedDt)).IsEqualTo(Instant.FromUtc(2026, 6, 15, 14, 30, 45));

      var c4 = new DurationIsoStringValueConverter();
      await Assert.That(RoundTripConverter(c4, duration)).IsEqualTo(duration);
      await Assert.That(() => c4.ConvertFromProviderExpression.Compile()("corrupt")).ThrowsExactly<FormatException>();

      var c5 = new DurationTicksValueConverter();
      await Assert.That(RoundTripConverter(c5, Duration.FromTicks(123456))).IsEqualTo(Duration.FromTicks(123456));

      var c6 = new LocalDateDateOnlyValueConverter();
      await Assert.That(RoundTripConverter(c6, localDate)).IsEqualTo(localDate);

      var c7 = new LocalTimeTimeOnlyValueConverter();
      await Assert.That(RoundTripConverter(c7, localTime)).IsEqualTo(localTime);

      var c8 = new LocalTimeIsoStringValueConverter();
      await Assert.That(RoundTripConverter(c8, localTime)).IsEqualTo(localTime);
      await Assert.That(() => c8.ConvertFromProviderExpression.Compile()("99:99:99")).ThrowsExactly<FormatException>();

      var c9 = new LocalDateTimeDateTimeValueConverter();
      await Assert.That(RoundTripConverter(c9, localDateTime)).IsEqualTo(localDateTime);

      var c10 = new LocalDateTimeIsoStringValueConverter();
      await Assert.That(RoundTripConverter(c10, localDateTime)).IsEqualTo(localDateTime);
      await Assert.That(() => c10.ConvertFromProviderExpression.Compile()("bad")).ThrowsExactly<FormatException>();

      var c11 = new UtcOffsetSecondsValueConverter();
      await Assert.That(RoundTripConverter(c11, offset)).IsEqualTo(offset);
      await Assert.That(() => c11.ConvertFromProviderExpression.Compile()(999_999)).ThrowsExactly<ArgumentOutOfRangeException>();

      var c12 = new OffsetDateTimeStringValueConverter();
      await Assert.That(RoundTripConverter(c12, offsetDateTime)).IsEqualTo(offsetDateTime);
      await Assert.That(() => c12.ConvertFromProviderExpression.Compile()("bad")).ThrowsExactly<FormatException>();

      var c13 = new OffsetDateStringValueConverter();
      await Assert.That(RoundTripConverter(c13, offsetDate)).IsEqualTo(offsetDate);
      await Assert.That(() => c13.ConvertFromProviderExpression.Compile()("bad")).ThrowsExactly<FormatException>();

      var c14 = new OffsetTimeStringValueConverter();
      await Assert.That(RoundTripConverter(c14, offsetTime)).IsEqualTo(offsetTime);
      await Assert.That(() => c14.ConvertFromProviderExpression.Compile()("bad")).ThrowsExactly<FormatException>();

      var c15 = new ZonedDateTimeStringValueConverter();
      await Assert.That(RoundTripConverter(c15, zdt)).IsEqualTo(zdt);
      await Assert.That(() => c15.ConvertFromProviderExpression.Compile()("2026-06-15T14:30:45+01:00[Europe/Berlin]")).ThrowsExactly<FormatException>();

      var customZone = new RuleDateTimeZone("Custom/Zone", [new ZoneInterval("CZ", null, null, UtcOffset.FromHours(3), UtcOffset.FromHours(3))]);
      var customConverter = new ZonedDateTimeStringValueConverter(new SingleZoneTestProvider(customZone));
      var customZdt = instant.InZone(customZone);
      await Assert.That(RoundTripConverter(customConverter, customZdt)).IsEqualTo(customZdt);

      var c16 = new YearMonthIntValueConverter();
      await Assert.That(RoundTripConverter(c16, yearMonth)).IsEqualTo(yearMonth);
      await Assert.That(() => c16.ConvertFromProviderExpression.Compile()(202613)).ThrowsExactly<ArgumentOutOfRangeException>();

      var c17 = new AnnualDateIntValueConverter();
      await Assert.That(RoundTripConverter(c17, annualDate)).IsEqualTo(annualDate);
      await Assert.That(() => c17.ConvertFromProviderExpression.Compile()(230)).ThrowsExactly<ArgumentOutOfRangeException>();

      var c18 = new TimeZoneIdStringValueConverter();
      await Assert.That(RoundTripConverter(c18, zoneId)).IsEqualTo(zoneId);
      await Assert.That(() => c18.ConvertFromProviderExpression.Compile()("../bad")).ThrowsExactly<ArgumentException>();

      var c19 = new PeriodStringValueConverter();
      await Assert.That(RoundTripConverter(c19, period)).IsEqualTo(period);
      await Assert.That(() => c19.ConvertFromProviderExpression.Compile()("bad")).ThrowsExactly<FormatException>();

      var c20 = new IntervalStringValueConverter();
      await Assert.That(RoundTripConverter(c20, interval)).IsEqualTo(interval);
      await Assert.That(() => c20.ConvertFromProviderExpression.Compile()("bad")).ThrowsExactly<FormatException>();

      var c21 = new DateIntervalStringValueConverter();
      await Assert.That(RoundTripConverter(c21, dateInterval)).IsEqualTo(dateInterval);
      await Assert.That(() => c21.ConvertFromProviderExpression.Compile()("bad")).ThrowsExactly<FormatException>();
   }

   [Test]
   public async Task EntityFrameworkCoreSqliteRoundTripsBothIsoStringAndTicksModesAndConfiguresNonUnicodeColumns()
   {
      await using var connection = new SqliteConnection("Data Source=:memory:");
      await connection.OpenAsync();

      var isoOptions = new DbContextOptionsBuilder<TestTimeDbContext>().UseSqlite(connection).Options;
      await using (var db = new TestTimeDbContext(isoOptions))
      {
         await db.Database.EnsureCreatedAsync();

         var entityType = db.Model.FindEntityType(typeof(TestTimeEntity));
         await Assert.That(entityType).IsNotNull();

         if (entityType is not null)
         {
            var createdProp = entityType.FindProperty(nameof(TestTimeEntity.CreatedUtc));
            var tzProp = entityType.FindProperty(nameof(TestTimeEntity.ZoneId));
            await Assert.That(createdProp?.IsUnicode()).IsFalse();
            await Assert.That(createdProp?.GetMaxLength()).IsEqualTo(32);
            await Assert.That(tzProp?.IsUnicode()).IsFalse();
            await Assert.That(tzProp?.GetMaxLength()).IsEqualTo(TimeZoneId.MaxLength);
         }

         var instant = Instant.FromUtc(2026, 8, 20, 15, 45, 12, 345, 678, 901);
         var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
         var entity = new TestTimeEntity
         {
            Id = 1,
            Label = "sqlite-test",
            CreatedUtc = instant,
            Elapsed = Duration.FromSeconds(125),
            CalendarDate = new LocalDate(2026, 8, 20),
            WallTime = new LocalTime(15, 45, 12),
            LocalTimestamp = new LocalDateTime(2026, 8, 20, 15, 45, 12),
            Offset = UtcOffset.FromHours(2),
            OffsetTimestamp = new OffsetDateTime(new LocalDateTime(2026, 8, 20, 17, 45, 12), UtcOffset.FromHours(2)),
            OffsetDay = new OffsetDate(new LocalDate(2026, 8, 20), UtcOffset.FromHours(2)),
            OffsetClockTime = new OffsetTime(new LocalTime(17, 45, 12), UtcOffset.FromHours(2)),
            ZonedTimestamp = instant.InZone(berlin),
            BillingMonth = new YearMonth(2026, 8),
            RenewalDay = new AnnualDate(8, 20),
            ZoneId = new TimeZoneId("Europe/Berlin"),
            RetentionPeriod = Period.FromYears(7),
            ActiveDates = new DateInterval(new LocalDate(2026, 8, 1), new LocalDate(2026, 8, 31)),
            ActiveWindow = new Interval(instant, instant + 1.Hours())
         };

         db.Entries.Add(entity);
         await db.SaveChangesAsync();

         var loaded = await db.Entries.AsNoTracking().SingleAsync(x => x.Id == 1);
         await Assert.That(loaded.CreatedUtc).IsEqualTo(instant);
         await Assert.That(loaded.ZonedTimestamp).IsEqualTo(instant.InZone(berlin));
         await Assert.That(loaded.BillingMonth).IsEqualTo(new YearMonth(2026, 8));
         await Assert.That(loaded.RenewalDay).IsEqualTo(new AnnualDate(8, 20));
         await Assert.That(loaded.RetentionPeriod).IsEqualTo(Period.FromYears(7));
      }
   }

   [Test]
   [Arguments("Europe/Berlin", false, 200, "Europe/Berlin")]
   [Arguments("Asia/Tokyo", true, 200, "Asia/Tokyo")]
   [Arguments("Mars/Bad", false, 200, "UTC")]
   [Arguments("Mars/Bad", true, 400, "UTC")]
   [Arguments("UTC\r\n", true, 400, "UTC")]
   [Arguments("UTC\0", true, 400, "UTC")]
   [Arguments("Europe/Berlin\u202E", true, 400, "UTC")]
   [Arguments("\r\n", true, 400, "UTC")]
   [Arguments("   ", true, 200, "UTC")]
   public async Task AspNetCoreMiddlewareHandlesValidInvalidAndHostileHeadersAcrossModes(
      string headerValue,
      bool rejectInvalid,
      int expectedStatus,
      string expectedZoneId)
   {
      var services = new ServiceCollection();
      services.AddBeskarTime().AddAspNetCore(opts =>
      {
         opts.DefaultTimeZoneId = "UTC";
         opts.RejectInvalidHeaderWithBadRequest = rejectInvalid;
      });

      using var sp = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
      var middleware = sp.GetRequiredService<BeskarRequestTimeZoneMiddleware>();

      using var scope = sp.CreateScope();
      var httpContext = new DefaultHttpContext
      {
         RequestServices = scope.ServiceProvider
      };

      httpContext.Request.Headers["X-Time-Zone"] = headerValue;

      var nextCalled = false;
      await middleware.InvokeAsync(httpContext, _ =>
      {
         nextCalled = true;
         return Task.CompletedTask;
      });

      var accessor = scope.ServiceProvider.GetRequiredService<IRequestTimeZoneAccessor>();
      await Assert.That(httpContext.Response.StatusCode).IsEqualTo(expectedStatus);
      await Assert.That(nextCalled).IsEqualTo(expectedStatus == 200);
      await Assert.That(accessor.TimeZone.Id).IsEqualTo(expectedZoneId);
      await Assert.That(accessor.Clock.Zone.Id).IsEqualTo(expectedZoneId);
   }

   [Test]
   public async Task AspNetCoreMiddlewareDuplicateHeadersQueryParamHttpDatesAndJsonWiringWork()
   {
      var services = new ServiceCollection();
      services.AddBeskarTime().AddAspNetCore(opts =>
      {
         opts.QueryParameterName = "tz";
         opts.RejectInvalidHeaderWithBadRequest = true;
      });

      using var sp = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
      var middleware = sp.GetRequiredService<BeskarRequestTimeZoneMiddleware>();

      using (var scope = sp.CreateScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
         ctx.Request.Headers["X-Time-Zone"] = new StringValues(["Europe/Berlin", "Europe/Berlin"]);
         await middleware.InvokeAsync(ctx, _ => Task.CompletedTask);
         await Assert.That(ctx.Response.StatusCode).IsEqualTo(400);
      }

      using (var scope = sp.CreateScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
         ctx.Request.Headers["X-Time-Zone"] = new StringValues(["Europe/Berlin", "Asia/Tokyo"]);
         await middleware.InvokeAsync(ctx, _ => Task.CompletedTask);
         await Assert.That(ctx.Response.StatusCode).IsEqualTo(400);
      }

      using (var scope = sp.CreateScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
         ctx.Request.QueryString = new QueryString("?tz=Asia/Tokyo");
         await middleware.InvokeAsync(ctx, _ => Task.CompletedTask);
         await Assert.That(ctx.Response.StatusCode).IsEqualTo(200);
         await Assert.That(scope.ServiceProvider.GetRequiredService<IRequestTimeZoneAccessor>().TimeZone.Id).IsEqualTo("Asia/Tokyo");
      }

      var httpJson = sp.GetRequiredService<IOptions<HttpJsonOptions>>().Value.SerializerOptions;
      var mvcJson = sp.GetRequiredService<IOptions<MvcJsonOptions>>().Value.JsonSerializerOptions;
      var sample = Instant.FromUtc(2026, 6, 15, 12, 0, 0).InZone("Europe/Berlin");
      await Assert.That(JsonSerializer.Deserialize<ZonedDateTime>(JsonSerializer.Serialize(sample, httpJson), httpJson)).IsEqualTo(sample);
      await Assert.That(JsonSerializer.Deserialize<ZonedDateTime>(JsonSerializer.Serialize(sample, mvcJson), mvcJson)).IsEqualTo(sample);

      var dateCtx = new DefaultHttpContext();
      var resourceTs = Instant.FromUtc(2026, 6, 15, 12, 0, 10, 999);
      dateCtx.Response.SetLastModified(resourceTs);
      dateCtx.Response.SetDate(resourceTs);
      dateCtx.Response.SetExpires(resourceTs + 1.Hours());

      var formattedLastMod = dateCtx.Response.Headers.LastModified.ToString();
      await Assert.That(formattedLastMod).IsEqualTo(HttpDateFormat.Format(resourceTs));

      dateCtx.Request.Headers["If-Modified-Since"] = formattedLastMod;
      dateCtx.Request.Headers["If-Unmodified-Since"] = formattedLastMod;

      await Assert.That(dateCtx.Request.TryGetIfModifiedSince(out var ims)).IsTrue();
      await Assert.That(dateCtx.Request.TryGetIfUnmodifiedSince(out var ius)).IsTrue();
      await Assert.That(ims).IsEqualTo(Instant.FromUtc(2026, 6, 15, 12, 0, 10));
      await Assert.That(ius).IsEqualTo(ims);
      await Assert.That(dateCtx.Request.IsNotModifiedSince(resourceTs)).IsTrue();
      await Assert.That(dateCtx.Request.IsNotModifiedSince(Instant.FromUtc(2026, 6, 15, 12, 0, 11))).IsFalse();

      dateCtx.Request.Headers["If-Modified-Since"] = formattedLastMod + "\r\n";
      await Assert.That(dateCtx.Request.TryGetIfModifiedSince(out _)).IsFalse();
      await Assert.That(dateCtx.Request.IsNotModifiedSince(resourceTs)).IsFalse();

      var badServices = new ServiceCollection();
      await Assert.That(() => badServices.AddBeskarTime().AddAspNetCore(o => o.DefaultTimeZoneId = "Bad\r\nZone")).ThrowsExactly<ArgumentException>();
      await Assert.That(() => badServices.AddBeskarTime().AddAspNetCore(o => o.HeaderName = "Bad Header")).ThrowsExactly<ArgumentException>();
   }

   [Test]
   [Arguments(TimeOperationKind.ZoneLookup, "time.zone_lookup")]
   [Arguments(TimeOperationKind.LocalMappingResolution, "time.local_mapping_resolution")]
   [Arguments(TimeOperationKind.CronEvaluation, "time.cron_evaluation")]
   [Arguments(TimeOperationKind.RecurrenceEvaluation, "time.recurrence_evaluation")]
   [Arguments(TimeOperationKind.BusinessDayCalculation, "time.business_day_calculation")]
   [Arguments(TimeOperationKind.ClockDriftCheck, "time.clock_drift_check")]
   [Arguments(TimeOperationKind.RequestTimeZoneResolution, "time.request_time_zone_resolution")]
   public async Task AuditObserverRoutesAllOperationEventCodesAndSeveritiesCorrectly(
      TimeOperationKind operation,
      string expectedEventCode)
   {
      var sink = new TestAuditCaptureSink();
      var services = new ServiceCollection();
      services.AddBeskarAudit().AddSink(sink);
      services.AddBeskarTime()
         .UseBeskarAudit(recordInfoEvents: true)
         .UseBeskarAudit(recordInfoEvents: true);

      using var sp = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
      var observers = sp.GetServices<ITimeObserver>().ToArray();
      await Assert.That(observers.Length).IsEqualTo(1);

      var observer = observers[0];
      await observer.OnEventAsync(new TimeEvent(operation, true, Instant.FromUtc(2026, 6, 15, 12, 0, 0), TimeZoneId: "UTC"));
      await observer.OnEventAsync(new TimeEvent(operation, false, Instant.FromUtc(2026, 6, 15, 12, 0, 1), TimeZoneId: "UTC", ErrorCode: TimeErrorCode.InvalidTimeZone, ErrorMessage: "bad"));
      await observer.OnEventAsync(new TimeEvent(operation, false, Instant.FromUtc(2026, 6, 15, 12, 0, 2), TimeZoneId: "UTC", ErrorCode: TimeErrorCode.ZoneMismatch, ErrorMessage: "mismatch"));

      await Assert.That(sink.Records.Length).IsEqualTo(3);
      await Assert.That(sink.Records[0].EventCode).IsEqualTo(expectedEventCode);
      await Assert.That(sink.Records[0].Severity).IsEqualTo(AuditSeverity.Info);
      await Assert.That(sink.Records[1].Severity).IsEqualTo(AuditSeverity.Warning);
      await Assert.That(sink.Records[2].Severity).IsEqualTo(AuditSeverity.Security);
   }

   [Test]
   public async Task AuditObserverSanitizesControlBidiSurrogatesSkipsInfoFastPathAndShieldsFailure()
   {
      var sink = new TestAuditCaptureSink();
      var services = new ServiceCollection();
      services.AddBeskarAudit().AddSink(sink);
      services.AddBeskarTime().UseBeskarAudit(recordInfoEvents: false);

      using var sp = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
      var observer = sp.GetRequiredService<BeskarAuditTimeObserver>();

      var skippedTask = observer.OnEventAsync(new TimeEvent(TimeOperationKind.ZoneLookup, true, Instant.UnixEpoch, TimeZoneId: "UTC"));
      await Assert.That(skippedTask.IsCompletedSuccessfully).IsTrue();
      await skippedTask;
      await Assert.That(sink.Records.Length).IsEqualTo(0);

      using var canceledCts = new CancellationTokenSource();
      await canceledCts.CancelAsync();

      var unpairedSurrogate = "zone\uD800bad\r\n\u202E";
      await observer.OnEventAsync(
         new TimeEvent(
            TimeOperationKind.ClockDriftCheck,
            false,
            Instant.FromUtc(2026, 6, 15, 12, 0, 0),
            TimeZoneId: "\r\n\u202E",
            ActorId: "\t\u200F",
            ErrorCode: TimeErrorCode.ClockDriftExceeded,
            ErrorMessage: unpairedSurrogate,
            Detail: "\r\n\0",
            DriftMilliseconds: 2500),
         canceledCts.Token);

      await Assert.That(sink.Records.Length).IsEqualTo(1);
      var record = sink.Records[0];
      await Assert.That(record.Severity).IsEqualTo(AuditSeverity.Security);
      await Assert.That(record.ScopeId).IsEqualTo("global");
      await Assert.That(record.ActorId).IsNull();

      var throwingObserver = new BeskarAuditTimeObserver(new ThrowingAuditRecorder(), recordInfoEvents: true);
      await throwingObserver.OnEventAsync(new TimeEvent(TimeOperationKind.ZoneLookup, false, Instant.UnixEpoch, ErrorCode: TimeErrorCode.InvalidTimeZone));
   }

   private delegate bool ValidationPredicate(ref ValidationContext context);

   private static (bool Returned, bool IsValid, string? FirstErrorCode) RunSingleValidation(ValidationPredicate action)
   {
      var ctx = new ValidationContext(options: ValidationOptions.Default);
      var returned = action(ref ctx);
      using var result = ctx.Complete();
      var code = result.Errors.Length > 0 ? result.Errors[0].Code : null;
      return (returned, result.IsValid, code);
   }

   private static (bool AllExpectedValidPassed, bool AllExpectedInvalidFailed, int ErrorCount) RunBatchValidationChecks(
      Instant t0,
      Instant t1,
      Instant t2,
      DateTimeZone berlin,
      FakeClock minClock,
      FakeClock maxClock,
      string hugeInvalid)
   {
      var ctx = new ValidationContext(options: ValidationOptions.Default);

      var allValid =
         ctx.ValidateInstantRange("At", t1, t0, t2)
         && ctx.ValidateLocalDateRange("Day", new LocalDate(2026, 6, 1), new LocalDate(2026, 1, 1), new LocalDate(2026, 12, 31))
         && ctx.ValidateLocalDateTimeRange("Stamp", new LocalDateTime(2026, 6, 1, 12, 0, 0), new LocalDateTime(2026, 1, 1, 0, 0, 0), new LocalDateTime(2026, 12, 31, 23, 59, 59))
         && ctx.ValidateMinimumAge("Dob", new LocalDate(2008, 6, 15), 18, new LocalDate(2026, 6, 15))
         && ctx.ValidateBusinessDay("TradeDay", new LocalDate(2026, 6, 15), BusinessCalendars.Target2)
         && ctx.ValidateWithinBusinessHours("OrderAt", new LocalDateTime(2026, 6, 15, 10, 0, 0).InZoneStrictly(berlin), BusinessCalendars.IsoWeekdays)
         && ctx.ValidateDateInterval("Range", new DateInterval(new LocalDate(2026, 1, 1), new LocalDate(2026, 1, 5)), 1, 10)
         && ctx.ValidateZonedDateTime("Event", t1.InZone(berlin), "Europe/Berlin", t0, t2)
         && ctx.ValidatePeriod("PDate", Period.FromDays(5), requireNonZero: true, requireDateOnly: true)
         && ctx.ValidateNotInPast("AtMin", Instant.MinValue, minClock, 10.Days())
         && ctx.ValidateNotInFuture("AtMax", Instant.MaxValue, maxClock, 10.Days());

      var allInvalid =
         !ctx.ValidateInstantRange("AtLow", t0 - 1.Seconds(), t0, t2)
         && !ctx.ValidateLocalDateRange("DayHigh", new LocalDate(2027, 1, 1), new LocalDate(2026, 1, 1), new LocalDate(2026, 12, 31))
         && !ctx.ValidateLocalDateTimeRange("StampLow", new LocalDateTime(2025, 12, 31, 23, 59, 59), new LocalDateTime(2026, 1, 1, 0, 0, 0), new LocalDateTime(2026, 12, 31, 23, 59, 59))
         && !ctx.ValidateMinimumAge("DobYoung", new LocalDate(2008, 6, 16), 18, new LocalDate(2026, 6, 15))
         && !ctx.ValidateBusinessDay("Holiday", new LocalDate(2026, 12, 25), BusinessCalendars.Target2)
         && !ctx.ValidateWithinBusinessHours("OrderLate", new LocalDateTime(2026, 6, 15, 22, 0, 0).InZoneStrictly(berlin), BusinessCalendars.IsoWeekdays)
         && !ctx.ValidateDateInterval("RangeShort", new DateInterval(new LocalDate(2026, 1, 1), new LocalDate(2026, 1, 1)), 2, 10)
         && !ctx.ValidateDateInterval("RangeLong", new DateInterval(new LocalDate(2026, 1, 1), new LocalDate(2026, 1, 20)), 2, 10)
         && !ctx.ValidateZonedDateTime("EventWrongZone", t1.InUtc(), "Europe/Berlin", t0, t2)
         && !ctx.ValidatePeriod("PZero", Period.Zero, requireNonZero: true)
         && !ctx.ValidatePeriod("PTime", Period.FromHours(1), requireDateOnly: true)
         && !ctx.ValidateTimeZoneId("OversizedTz", hugeInvalid.AsSpan())
         && !ctx.ValidateCronExpression("OversizedCron", hugeInvalid.AsSpan());

      using var result = ctx.Complete();
      return (allValid, allInvalid, result.Errors.Length);
   }

   private static TModel RoundTripConverter<TModel, TProvider>(ValueConverter<TModel, TProvider> converter, TModel value)
   {
      var toProvider = converter.ConvertToProviderExpression.Compile();
      var fromProvider = converter.ConvertFromProviderExpression.Compile();
      return fromProvider(toProvider(value));
   }

   private static void AssertValidationThrows(Action action, Type expectedExceptionType)
   {
      try
      {
         action();
      }
      catch (Exception ex) when (ex.GetType() == expectedExceptionType)
      {
         return;
      }

      throw new InvalidOperationException($"Expected {expectedExceptionType.Name} to be thrown.");
   }
}
