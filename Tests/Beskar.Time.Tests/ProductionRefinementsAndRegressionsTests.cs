using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Beskar.Audit.Contracts.Enums;
using Beskar.Audit.DependencyInjection;
using Beskar.Audit.Recording;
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
using Beskar.Time.Intervals;
using Beskar.Time.Observers;
using Beskar.Time.Scheduling;
using Beskar.Time.Serialization;
using Beskar.Time.Tests.Support;
using Beskar.Time.TimeZones;
using Beskar.Time.Validation;
using Beskar.Validation.Contracts.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Time.Tests;

public sealed class ProductionRefinementsAndRegressionsTests
{
   [Test]
   public async Task EasterSundayMatchesKnownHistoricalAndFutureDatesAcrossSevenCenturies()
   {
      (int Year, int Month, int Day)[] known =
      [
         (1583, 4, 10),
         (1900, 4, 15),
         (2000, 4, 23),
         (2020, 4, 12),
         (2024, 3, 31),
         (2025, 4, 20),
         (2026, 4, 5),
         (2027, 3, 28),
         (2028, 4, 16),
         (2038, 4, 25),
         (2100, 3, 28),
         (2500, 4, 18)
      ];

      for (var i = 0; i < known.Length; i++)
      {
         var (year, month, day) = known[i];
         var actual = LocalDate.EasterSunday(year);
         await Assert.That(actual).IsEqualTo(new LocalDate(year, month, day));
      }

      for (var year = 1583; year <= 2500; year++)
      {
         var easter = LocalDate.EasterSunday(year);
         await Assert.That(easter.Year).IsEqualTo(year);
         await Assert.That(easter.DayOfWeek).IsEqualTo(IsoDayOfWeek.Sunday);
         await Assert.That(easter >= new LocalDate(year, 3, 22)).IsTrue();
         await Assert.That(easter <= new LocalDate(year, 4, 25)).IsTrue();
      }
   }

   [Test]
   public async Task JsonConvertersRoundtripAllTemporalTypesAsDictionaryKeys()
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var options = new JsonSerializerOptions().AddBeskarTimeConverters();
      var instant = Instant.FromUtc(2026, 12, 31, 17, 41, 34, 123, 456, 789);
      var duration = 2.Hours() + 15.Minutes();
      var date = new LocalDate(2026, 12, 31);
      var time = new LocalTime(17, 41, 34, 123, 456, 789);
      var ldt = new LocalDateTime(date, time);
      var offset = UtcOffset.FromHours(1);
      var odt = new OffsetDateTime(ldt, offset);
      var od = new OffsetDate(date, offset);
      var ot = new OffsetTime(time, offset);
      var zoned = instant.InZone(berlin);
      var period = new Period(years: 1, months: 2, days: 3);
      var interval = Interval.FromStartAndDuration(instant, 1.Hours());
      var dateInterval = new DateInterval(date, date.PlusDays(5));
      var ym = new YearMonth(2026, 12);
      var annual = new AnnualDate(12, 31);
      var tzId = new TimeZoneId("Europe/Berlin");

      await AssertDictionaryKeyRoundtrip(instant, options);
      await AssertDictionaryKeyRoundtrip(duration, options);
      await AssertDictionaryKeyRoundtrip(date, options);
      await AssertDictionaryKeyRoundtrip(time, options);
      await AssertDictionaryKeyRoundtrip(ldt, options);
      await AssertDictionaryKeyRoundtrip(offset, options);
      await AssertDictionaryKeyRoundtrip(odt, options);
      await AssertDictionaryKeyRoundtrip(od, options);
      await AssertDictionaryKeyRoundtrip(ot, options);
      await AssertDictionaryKeyRoundtrip(zoned, options);
      await AssertDictionaryKeyRoundtrip(period, options);
      await AssertDictionaryKeyRoundtrip(interval, options);
      await AssertDictionaryKeyRoundtrip(dateInterval, options);
      await AssertDictionaryKeyRoundtrip(ym, options);
      await AssertDictionaryKeyRoundtrip(annual, options);
      await AssertDictionaryKeyRoundtrip(tzId, options);
   }

   [Test]
   public async Task ContractsBoundsOverflowAndEqualityInvariantsHold()
   {
      await Assert.That(() => Duration.MaxValue.TotalTicks).Throws<OverflowException>();
      await Assert.That(() => Duration.MinValue.TotalTicks).Throws<OverflowException>();
      await Assert.That(() => Duration.MaxValue.TotalMicroseconds).Throws<OverflowException>();
      await Assert.That(() => Duration.MinValue.TotalMicroseconds).Throws<OverflowException>();
      await Assert.That(Duration.FromTicks(long.MaxValue).TotalTicks).IsEqualTo(long.MaxValue);

      var hugePeriod = new Period(hours: 1_000_000_000L, seconds: long.MaxValue, nanoseconds: 999_999_999L);
      Span<char> buf = stackalloc char[128];
      await Assert.That(hugePeriod.TryFormat(buf, out var written, "G".AsSpan(), CultureInfo.InvariantCulture)).IsTrue();
      await Assert.That(written > 0).IsTrue();

      var enumerator = new DateInterval(new LocalDate(2026, 1, 1), new LocalDate(2026, 1, 2)).GetEnumerator();
      await Assert.That(() => _ = enumerator.Current).Throws<InvalidOperationException>();

      var zoneA = new RuleDateTimeZone("Custom/Zone", [new ZoneInterval("A", null, null, UtcOffset.FromHours(1), UtcOffset.Zero)]);
      var zoneB = new RuleDateTimeZone("Custom/Zone", [new ZoneInterval("B", null, null, UtcOffset.FromHours(2), UtcOffset.Zero)]);
      await Assert.That(zoneA.Equals(zoneB)).IsFalse();

      await Assert.That(() => HolidayRule.Floating("BadMonth", 0, IsoDayOfWeek.Monday, 1)).Throws<ArgumentOutOfRangeException>();
      await Assert.That(() => HolidayRule.Floating("BadMonthHigh", 13, IsoDayOfWeek.Monday, 1)).Throws<ArgumentOutOfRangeException>();
      await Assert.That(() => HolidayRule.Floating("BadOcc", 5, IsoDayOfWeek.Monday, 0)).Throws<ArgumentOutOfRangeException>();
      await Assert.That(() => HolidayRule.Floating("BadOccHigh", 5, IsoDayOfWeek.Monday, 6)).Throws<ArgumentOutOfRangeException>();
      await Assert.That(() => HolidayRule.Floating("BadDay", 5, IsoDayOfWeek.None, 1)).Throws<ArgumentOutOfRangeException>();

      await Assert.That(TimeZoneId.IsValidIdentifier("Europe//Berlin".AsSpan())).IsFalse();
      await Assert.That(TimeZoneId.IsValidIdentifier("/Europe/Berlin".AsSpan())).IsFalse();
      await Assert.That(TimeZoneId.IsValidIdentifier("Europe/Berlin/".AsSpan())).IsFalse();
   }

   [Test]
   public async Task CoarseClockSharedCannotBeDisposedAndPre1970MillisecondsFloorCorrectly()
   {
      CoarseClock.Shared.Dispose();
      await CoarseClock.Shared.DisposeAsync();
      await Assert.That(CoarseClock.Shared.IsDisposed).IsFalse();
      await Assert.That(CoarseClock.Shared.GetCurrentInstant() > Instant.UnixEpoch).IsTrue();

      var preEpochTick = new FakeClock(Instant.FromUnixTimeTicks(-1));
      using var coarse1 = new CoarseClock(10.Milliseconds(), preEpochTick, preEpochTick);
      await Assert.That(coarse1.CurrentUnixTimeTicks).IsEqualTo(-1L);
      await Assert.That(coarse1.CurrentUnixTimeMilliseconds).IsEqualTo(-1L);

      var exactNegMs = new FakeClock(Instant.FromUnixTimeTicks(-10_000));
      using var coarse2 = new CoarseClock(10.Milliseconds(), exactNegMs, exactNegMs);
      await Assert.That(coarse2.CurrentUnixTimeMilliseconds).IsEqualTo(-1L);

      var belowNegMs = new FakeClock(Instant.FromUnixTimeTicks(-10_001));
      using var coarse3 = new CoarseClock(10.Milliseconds(), belowNegMs, belowNegMs);
      await Assert.That(coarse3.CurrentUnixTimeMilliseconds).IsEqualTo(-2L);
   }

   [Test]
   public async Task EngineBoundedCachesPooledIntervalsAndTerminationGuardsHold()
   {
      var provider = DateTimeZoneProviders.System;
      var warm1 = provider.TryGetZone("Europe/Berlin".AsSpan());
      var warm2 = provider.TryGetZone("Europe/Berlin".AsSpan());
      await Assert.That(warm1.HasValue && warm2.HasValue).IsTrue();
      await Assert.That(ReferenceEquals(warm1.Success, warm2.Success)).IsTrue();

      var winNormalized = provider.TryGetZone("W. Europe Standard Time".AsSpan());
      await Assert.That(winNormalized.HasValue).IsTrue();

      if (winNormalized.HasValue)
      {
         await Assert.That(winNormalized.Success.Id).IsEqualTo("Europe/Berlin");
      }

      var de = BusinessCalendars.GermanyNational;

      for (var year = 1800; year <= 2120; year++)
      {
         _ = de.IsHoliday(new LocalDate(year, 1, 1));
      }

      await Assert.That(de.IsHoliday(new LocalDate(2026, 4, 3))).IsTrue();
      await Assert.That(de.IsHoliday(new LocalDate(2026, 4, 6))).IsTrue();

      var baseInstant = Instant.FromUtc(2026, 6, 1, 0, 0);
      var largeSet = new Interval[100];

      for (var i = 0; i < 100; i++)
      {
         var startOffset = (99 - i) * 30;
         largeSet[i] = Interval.FromStartAndDuration(baseInstant.PlusMinutes(startOffset), 60.Minutes());
      }

      var coalesced = IntervalAlgebra.Coalesce(largeSet);
      await Assert.That(coalesced.Length).IsEqualTo(1);
      await Assert.That(IntervalAlgebra.TotalCoveredDuration(largeSet)).IsEqualTo(Duration.FromMinutes((99 * 30) + 60));

      var impossibleCron = CronSchedule.Parse("0 0 31 2 *");
      var probe = Instant.FromUtc(2026, 1, 1, 0, 0).InUtc();
      await Assert.That(impossibleCron.GetNextOccurrence(probe)).IsNull();

      var farRule = RecurrenceRule.Create(RecurrenceFrequency.Yearly).Every(1000).Build();
      var farStart = new LocalDateTime(9500, 1, 1, 0, 0).InZoneStrictly(DateTimeZone.Utc);
      var farList = farRule.EnumerateOccurrences(farStart).ToArray();
      await Assert.That(farList.Length).IsEqualTo(1);
      await Assert.That(farList[0].Year).IsEqualTo(9500);

      await Assert.That(() => new RuleDateTimeZone("Custom/Empty", [])).Throws<ArgumentException>();
      object? nullObj = null;
      await Assert.That(() => new RuleDateTimeZone("Custom/Null", Unsafe.As<object?, IReadOnlyList<ZoneInterval>>(ref nullObj))).Throws<ArgumentNullException>();
   }

   [Test]
   public async Task ValidationAdapterHardeningAndNewRulesWorkCleanly()
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var de = BusinessCalendars.GermanyNational;
      var inHours = new LocalDateTime(2026, 4, 2, 10, 0).InZoneStrictly(berlin);
      var outHours = new LocalDateTime(2026, 4, 2, 20, 0).InZoneStrictly(berlin);

      var nearMaxClock = new FakeClock(Instant.MaxValue - 1.Seconds());
      var nearMinClock = new FakeClock(Instant.MinValue + 1.Seconds());

      var (openValid, closedValid, goodTzValid, badTzValid, clampedMaxValid, clampedMinValid, errorCodes) =
         RunValidationRules(inHours, outHours, de, nearMaxClock, nearMinClock);

      await Assert.That(openValid).IsTrue();
      await Assert.That(closedValid).IsFalse();
      await Assert.That(goodTzValid).IsTrue();
      await Assert.That(badTzValid).IsFalse();
      await Assert.That(clampedMaxValid).IsTrue();
      await Assert.That(clampedMinValid).IsTrue();
      await Assert.That(errorCodes.Length).IsEqualTo(2);
      await Assert.That(errorCodes[0]).IsEqualTo(TimeValidationErrorCodes.OutsideBusinessHours);
      await Assert.That(errorCodes[1]).IsEqualTo(TimeValidationErrorCodes.InvalidTimeZone);

      var (threwInstantBounds, threwNegSkew, threwNegAge) = RunValidationGuardChecks(nearMaxClock);

      await Assert.That(threwInstantBounds).IsTrue();
      await Assert.That(threwNegSkew).IsTrue();
      await Assert.That(threwNegAge).IsTrue();
   }

   private static (bool OpenValid, bool ClosedValid, bool GoodTzValid, bool BadTzValid, bool ClampedMaxValid, bool ClampedMinValid, string[] ErrorCodes)
      RunValidationRules(
         ZonedDateTime inHours,
         ZonedDateTime outHours,
         IBusinessCalendar calendar,
         IClock nearMaxClock,
         IClock nearMinClock)
   {
      var ctx = new ValidationContext(options: ValidationOptions.Default);
      var openValid = ctx.ValidateWithinBusinessHours("Open", inHours, calendar);
      var closedValid = ctx.ValidateWithinBusinessHours("Closed", outHours, calendar);
      var goodTzValid = ctx.ValidateTimeZoneId("GoodTz", new TimeZoneId("Europe/Berlin"), DateTimeZoneProviders.System);
      var badTzValid = ctx.ValidateTimeZoneId("BadTz", new TimeZoneId("Mars/Olympus_Mons"), DateTimeZoneProviders.System);
      var clampedMaxValid = ctx.ValidateNotInFuture("ClampedMax", Instant.MaxValue, nearMaxClock, 10.Seconds());
      var clampedMinValid = ctx.ValidateNotInPast("ClampedMin", Instant.MinValue, nearMinClock, 10.Seconds());

      using var result = ctx.Complete();
      var codes = new string[result.Errors.Length];

      for (var i = 0; i < result.Errors.Length; i++)
      {
         codes[i] = result.Errors[i].Code;
      }

      return (openValid, closedValid, goodTzValid, badTzValid, clampedMaxValid, clampedMinValid, codes);
   }

   private static (bool ThrewInstantBounds, bool ThrewNegSkew, bool ThrewNegAge) RunValidationGuardChecks(IClock clock)
   {
      var invalidBoundsCtx = new ValidationContext(options: ValidationOptions.Default);
      var threwInstantBounds = false;

      try
      {
         invalidBoundsCtx.ValidateInstantRange("R", Instant.UnixEpoch, Instant.UnixEpoch + 1.Seconds(), Instant.UnixEpoch);
      }
      catch (ArgumentException)
      {
         threwInstantBounds = true;
      }

      var threwNegSkew = false;

      try
      {
         invalidBoundsCtx.ValidateNotInFuture("F", Instant.UnixEpoch, clock, -1.Seconds());
      }
      catch (ArgumentOutOfRangeException)
      {
         threwNegSkew = true;
      }

      var threwNegAge = false;

      try
      {
         invalidBoundsCtx.ValidateMinimumAge("A", new LocalDate(2000, 1, 1), -1, new LocalDate(2026, 1, 1));
      }
      catch (ArgumentOutOfRangeException)
      {
         threwNegAge = true;
      }

      using var _ = invalidBoundsCtx.Complete();
      return (threwInstantBounds, threwNegSkew, threwNegAge);
   }

   [Test]
   public async Task EfCoreDateTimeUtcConverterUnicodeMetadataAndCustomZoneProviderWork()
   {
      var customZone = new RuleDateTimeZone("Custom/Alpha", [new ZoneInterval("ALP", null, null, UtcOffset.FromHours(3), UtcOffset.Zero)]);
      var customProvider = new SingleZoneTestProvider(customZone);

      var directConverter = new InstantDateTimeUtcValueConverter();
      var fromProvider = directConverter.ConvertFromProviderExpression.Compile();
      var unspecifiedDt = new DateTime(2026, 7, 15, 12, 30, 0, DateTimeKind.Unspecified);
      var normalizedInstant = fromProvider(unspecifiedDt);
      await Assert.That(normalizedInstant).IsEqualTo(Instant.FromUtc(2026, 7, 15, 12, 30, 0));

      await using var connection = new SqliteConnection("Data Source=:memory:");
      await connection.OpenAsync();

      var customOptions = new DbContextOptionsBuilder<TestUtcDateTimeDbContext>()
         .UseSqlite(connection)
         .Options;

      var sampleInstant = Instant.FromUtc(2026, 8, 10, 14, 25, 30, 500);
      var sampleZoned = sampleInstant.InZone(customZone);

      await using (var db = new TestUtcDateTimeDbContext(customOptions, customProvider))
      {
         await db.Database.EnsureCreatedAsync();
         db.Records.Add(new TestUtcDateTimeEntity { RecordedAtUtc = sampleInstant, CustomZonedAt = sampleZoned });
         await db.SaveChangesAsync();
      }

      await using (var verifyDb = new TestUtcDateTimeDbContext(customOptions, customProvider))
      {
         var loaded = await verifyDb.Records.AsNoTracking().SingleAsync();
         await Assert.That(loaded.RecordedAtUtc).IsEqualTo(sampleInstant);
         await Assert.That(loaded.CustomZonedAt).IsEqualTo(sampleZoned);
         await Assert.That(loaded.CustomZonedAt.Zone.Id).IsEqualTo("Custom/Alpha");
      }

      var isoOptions = new DbContextOptionsBuilder<TestTimeDbContext>()
         .UseSqlite("Data Source=:memory:")
         .Options;

      await using var isoDb = new TestTimeDbContext(isoOptions);
      var entityType = isoDb.Model.FindEntityType(typeof(TestTimeEntity));
      await Assert.That(entityType).IsNotNull();

      if (entityType is not null)
      {
         string[] asciiProps =
         [
            nameof(TestTimeEntity.CreatedUtc),
            nameof(TestTimeEntity.Elapsed),
            nameof(TestTimeEntity.OffsetTimestamp),
            nameof(TestTimeEntity.ZonedTimestamp),
            nameof(TestTimeEntity.ZoneId),
            nameof(TestTimeEntity.RetentionPeriod),
            nameof(TestTimeEntity.ActiveDates),
            nameof(TestTimeEntity.ActiveWindow)
         ];

         for (var i = 0; i < asciiProps.Length; i++)
         {
            var property = entityType.FindProperty(asciiProps[i]);
            await Assert.That(property).IsNotNull();

            if (property is not null)
            {
               await Assert.That(property.IsUnicode()).IsFalse();
            }
         }
      }
   }

   [Test]
   public async Task AspNetCoreHeadersSanitizationLazyClockAndAuditIdempotencyWork()
   {
      var instant = Instant.FromUtc(2026, 12, 31, 17, 41, 34);
      var httpContext = new DefaultHttpContext();
      httpContext.Response.SetExpires(instant);
      await Assert.That(httpContext.Response.Headers.Expires.ToString()).IsEqualTo("Thu, 31 Dec 2026 17:41:34 GMT");

      httpContext.Request.Headers["If-Unmodified-Since"] = "Thu, 31 Dec 2026 17:41:34 GMT";
      await Assert.That(httpContext.Request.TryGetIfUnmodifiedSince(out var parsedUnmod)).IsTrue();
      await Assert.That(parsedUnmod).IsEqualTo(instant);

      httpContext.Request.Headers["If-Unmodified-Since"] = "not-a-date";
      await Assert.That(httpContext.Request.TryGetIfUnmodifiedSince(out _)).IsFalse();

      var badHeaderServices = new ServiceCollection();
      await Assert.That(() => badHeaderServices.AddBeskarTime().AddAspNetCore(o => o.HeaderName = "Bad Header\r\n")).Throws<ArgumentException>();

      var fakeClock = FakeClock.FromUtc(2026, 12, 31, 12, 0, 0);
      var observer = new RecordingTimeObserver();
      var auditSink = new TestAuditCaptureSink();

      var services = new ServiceCollection();
      services.AddBeskarAudit().AddSink(auditSink);
      services.AddSingleton<ITimeObserver>(observer);
      services.AddBeskarTime(o => o.UseClock(fakeClock))
         .UseBeskarAudit(recordInfoEvents: false)
         .UseBeskarAudit(recordInfoEvents: false)
         .AddAspNetCore(o =>
         {
            o.HeaderName = "X-Time-Zone";
            o.DefaultTimeZoneId = "UTC";
         });

      await using var sp = services.BuildServiceProvider(new ServiceProviderOptions
      {
         ValidateOnBuild = true,
         ValidateScopes = true
      });

      var observers = sp.GetServices<ITimeObserver>().OfType<BeskarAuditTimeObserver>().ToArray();
      await Assert.That(observers.Length).IsEqualTo(1);

      var middleware = sp.GetRequiredService<BeskarRequestTimeZoneMiddleware>();

      await using (var scope = sp.CreateAsyncScope())
      {
         var reqCtx = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
         reqCtx.Request.Headers["X-Time-Zone"] = "Bad\r\nZone\t\x7F";

         await middleware.InvokeAsync(reqCtx, async inner =>
         {
            var accessor = inner.RequestServices.GetRequiredService<IRequestTimeZoneAccessor>();
            var c1 = accessor.Clock;
            var c2 = accessor.Clock;
            await Assert.That(ReferenceEquals(c1, c2)).IsTrue();
            await Assert.That(accessor.WasResolvedFromRequest).IsFalse();
         });
      }

      var middlewareEvents = observer.Events
         .Where(e => e.Operation == TimeOperationKind.RequestTimeZoneResolution)
         .ToArray();

      await Assert.That(middlewareEvents.Length).IsEqualTo(1);
      await Assert.That(middlewareEvents[0].TimeZoneId).IsEqualTo("<invalid-control-chars>");

      var middlewareAudits = auditSink.Records
         .Where(r => string.Equals(r.EventCode, "time.request_time_zone_resolution", StringComparison.Ordinal))
         .ToArray();

      await Assert.That(middlewareAudits.Length).IsEqualTo(1);

      var directAuditSink = new TestAuditCaptureSink();
      var auditObserver = new BeskarAuditTimeObserver(new AuditRecorder(directAuditSink), recordInfoEvents: false);

      var infoEvent = new TimeEvent(TimeOperationKind.ZoneLookup, Succeeded: true, instant, "Europe/Berlin");
      var fastTask = auditObserver.OnEventAsync(infoEvent);
      await Assert.That(fastTask.IsCompletedSuccessfully).IsTrue();
      await Assert.That(directAuditSink.Records.Length).IsEqualTo(0);

      var controlOnlyFailure = new TimeEvent(
         TimeOperationKind.RequestTimeZoneResolution,
         Succeeded: false,
         instant,
         TimeZoneId: "\r\n\u202E\t",
         ErrorCode: TimeErrorCode.InvalidTimeZone,
         ErrorMessage: "\r\n\u202A",
         ActorId: "\x00\x01",
         Detail: "\u2028\u2029");

      await auditObserver.OnEventAsync(controlOnlyFailure);
      await Assert.That(directAuditSink.Records.Length).IsEqualTo(1);
      await Assert.That(directAuditSink.Records[0].ScopeId).IsEqualTo("global");
      await Assert.That(directAuditSink.Records[0].ActorId).IsNull();
      await Assert.That(directAuditSink.Records[0].Severity).IsEqualTo(AuditSeverity.Warning);
   }

   private static async Task AssertDictionaryKeyRoundtrip<TKey>(TKey key, JsonSerializerOptions options)
      where TKey : notnull
   {
      var original = new Dictionary<TKey, int> { [key] = 42 };
      var json = JsonSerializer.Serialize(original, options);
      var deserialized = JsonSerializer.Deserialize<Dictionary<TKey, int>>(json, options);

      await Assert.That(deserialized).IsNotNull();

      if (deserialized is not null)
      {
         await Assert.That(deserialized.Count).IsEqualTo(1);
         await Assert.That(deserialized.TryGetValue(key, out var val)).IsTrue();
         await Assert.That(val).IsEqualTo(42);
      }
   }
}
