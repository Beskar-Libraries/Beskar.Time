using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Beskar.Time.AspNetCore;
using Beskar.Time.Calendars;
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.DependencyInjection;
using Beskar.Time.Extensions;
using Beskar.Time.Observers;
using Beskar.Time.Scheduling;
using Beskar.Time.Serialization;
using Beskar.Time.Tests.Support;
using Beskar.Time.TimeZones;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Time.Tests;

public sealed class PreReleaseAuditRegressionsTests
{
   [Test]
   public async Task DurationFromMillisecondsAndPeriodBetweenNanosecondsFailClosedOnOverflow()
   {
      await Assert.That(() => Duration.FromMilliseconds(long.MaxValue)).ThrowsExactly<OverflowException>();
      await Assert.That(() => Duration.FromMilliseconds(long.MinValue)).ThrowsExactly<OverflowException>();
      await Assert.That(() => Duration.FromMilliseconds(86_400_000L * (1L << 32))).ThrowsExactly<OverflowException>();
      await Assert.That(Duration.FromMilliseconds(86_400_000L * int.MaxValue).Days).IsEqualTo(int.MaxValue);

      var start = new LocalDateTime(1700, 1, 1, 0, 0, 0);
      var end = new LocalDateTime(2000, 1, 1, 0, 0, 0);
      await Assert.That(() => Period.Between(start, end, PeriodUnits.Nanoseconds)).ThrowsExactly<OverflowException>();
      await Assert.That(() => Period.Between(LocalDateTime.MinValue, LocalDateTime.MaxValue, PeriodUnits.Nanoseconds)).ThrowsExactly<OverflowException>();

      var withinBounds = Period.Between(new LocalDateTime(2026, 1, 1, 0, 0, 0), new LocalDateTime(2026, 1, 2, 0, 0, 0), PeriodUnits.Nanoseconds);
      await Assert.That(withinBounds.Nanoseconds).IsEqualTo(86_400_000_000_000L);
   }

   [Test]
   public async Task DateIntervalEnumeratorThrowsOnCurrentAfterExhaustion()
   {
      var interval = new DateInterval(new LocalDate(2026, 1, 1), new LocalDate(2026, 1, 1));
      var enumerator = interval.GetEnumerator();

      await Assert.That(() => _ = enumerator.Current).ThrowsExactly<InvalidOperationException>();
      await Assert.That(enumerator.MoveNext()).IsTrue();
      await Assert.That(enumerator.Current).IsEqualTo(new LocalDate(2026, 1, 1));
      await Assert.That(enumerator.MoveNext()).IsFalse();
      await Assert.That(() => _ = enumerator.Current).ThrowsExactly<InvalidOperationException>();

      enumerator.Reset();
      await Assert.That(enumerator.MoveNext()).IsTrue();
      await Assert.That(enumerator.Current).IsEqualTo(new LocalDate(2026, 1, 1));
   }

   [Test]
   public async Task TimeZoneIdRejectsStandaloneDotSegmentsWhileAllowingWindowsAbbreviations()
   {
      await Assert.That(TimeZoneId.IsValidIdentifier(".".AsSpan())).IsFalse();
      await Assert.That(TimeZoneId.IsValidIdentifier("./UTC".AsSpan())).IsFalse();
      await Assert.That(TimeZoneId.IsValidIdentifier("Europe/./Berlin".AsSpan())).IsFalse();
      await Assert.That(TimeZoneId.IsValidIdentifier("Europe/.".AsSpan())).IsFalse();
      await Assert.That(TimeZoneId.IsValidIdentifier("W. Europe Standard Time".AsSpan())).IsTrue();
      await Assert.That(TimeZoneId.IsValidIdentifier("U.S. Eastern Standard Time".AsSpan())).IsTrue();
   }

   [Test]
   public async Task ZoneIntervalToStringHandlesUnboundedEndpointsAndRuleZoneRejectsNullElements()
   {
      var utcInterval = DateTimeZone.Utc.GetZoneInterval(Instant.UnixEpoch);
      var formatted = utcInterval.ToString();
      await Assert.That(formatted).Contains("UTC");
      await Assert.That(formatted).Contains("..");

      var withNull = new ZoneInterval[2];
      withNull[0] = utcInterval;
      await Assert.That(() => new RuleDateTimeZone("Test/Null", withNull)).ThrowsExactly<ArgumentException>();
   }

   [Test]
   public async Task SystemDateTimeZoneHandlesExactYearBoundaryShiftAndOutOfWindowAdjustmentRules()
   {
      var rule2026 = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
         new DateTime(2026, 1, 1),
         new DateTime(2026, 12, 31),
         TimeSpan.FromHours(1),
         TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 29),
         TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 3, 0, 0), 10, 25));

      var rule2200 = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
         new DateTime(2200, 1, 1),
         new DateTime(9999, 12, 31),
         TimeSpan.Zero,
         TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 0, 0, 0), 1, 1),
         TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 0, 0, 0), 12, 31),
         TimeSpan.FromHours(1));

      var combinedTz = TimeZoneInfo.CreateCustomTimeZone("TestJan1Shift", TimeSpan.Zero, "Test", "Std", "Dst", [rule2026, rule2200]);
      var combinedZone = SystemDateTimeZone.FromTimeZoneInfo(combinedTz, "Test/Jan1Shift");

      var in2199 = combinedZone.GetZoneInterval(Instant.FromUtc(2199, 6, 1));
      var in2200 = combinedZone.GetZoneInterval(Instant.FromUtc(2200, 6, 1));
      await Assert.That(in2199.WallOffset).IsEqualTo(UtcOffset.Zero);
      await Assert.That(in2200.WallOffset).IsEqualTo(UtcOffset.FromHours(1));

      var outOfWindowOnlyTz = TimeZoneInfo.CreateCustomTimeZone("TestOutOfWindowOnly", TimeSpan.Zero, "Test", "Std", "Dst", [rule2200]);
      var outOfWindowZone = SystemDateTimeZone.FromTimeZoneInfo(outOfWindowOnlyTz, "Test/OutOfWindowOnly");

      await Assert.That(outOfWindowZone.IsFixed).IsFalse();
      await Assert.That(outOfWindowZone.GetUtcOffset(Instant.FromUtc(2026, 6, 1))).IsEqualTo(UtcOffset.Zero);
      await Assert.That(outOfWindowZone.GetUtcOffset(Instant.FromUtc(2200, 6, 1))).IsEqualTo(UtcOffset.FromHours(1));
   }

   [Test]
   public async Task CronSchedulePreventsStepOverflowHandlesOverlapReturnLaterAndYear9999Bounds()
   {
      var stepCronResult = CronSchedule.TryParse("1/2147483647 0 * * *".AsSpan());
      await Assert.That(stepCronResult.HasValue).IsTrue();

      if (stepCronResult.HasValue)
      {
         var next = stepCronResult.Success.GetNextOccurrence(Instant.FromUtc(2026, 1, 1, 23, 59, 0).InUtc());
         await Assert.That(next.HasValue).IsTrue();
         await Assert.That(next.GetValueOrDefault().Minute).IsEqualTo(1);
         await Assert.That(next.GetValueOrDefault().Hour).IsEqualTo(0);
      }

      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var overlapCron = CronSchedule.Parse("30 2 * * *".AsSpan());

      var subsecEarlier = new LocalDateTime(2026, 10, 25, 2, 30, 0, 500).InZone(berlin, TransitionResolveMode.ReturnEarlier);
      var nextSubsec = overlapCron.GetNextOccurrence(subsecEarlier, TransitionResolveMode.ReturnLater);
      await Assert.That(nextSubsec.HasValue).IsTrue();
      await Assert.That(nextSubsec.GetValueOrDefault().LocalDateTime).IsEqualTo(new LocalDateTime(2026, 10, 25, 2, 30, 0));
      await Assert.That(nextSubsec.GetValueOrDefault().Offset).IsEqualTo(UtcOffset.FromHours(1));

      var midOverlapEarlier = new LocalDateTime(2026, 10, 25, 2, 45, 0).InZone(berlin, TransitionResolveMode.ReturnEarlier);
      var nextMidOverlap = overlapCron.GetNextOccurrence(midOverlapEarlier, TransitionResolveMode.ReturnLater);
      await Assert.That(nextMidOverlap.HasValue).IsTrue();
      await Assert.That(nextMidOverlap.GetValueOrDefault().LocalDateTime).IsEqualTo(new LocalDateTime(2026, 10, 25, 2, 30, 0));
      await Assert.That(nextMidOverlap.GetValueOrDefault().Offset).IsEqualTo(UtcOffset.FromHours(1));

      var negZone = DateTimeZone.ForOffset(UtcOffset.FromHours(-5));
      var nearMaxNeg = Instant.FromUtc(9999, 12, 31, 23, 0, 0).InZone(negZone);
      var hourly = CronSchedule.Parse("0 * * * *".AsSpan());
      await Assert.That(hourly.GetNextOccurrence(nearMaxNeg)).IsNull();
   }

   [Test]
   public async Task RecurrenceRuleAndZoneLocalMappingTerminateCleanlyAtYear9999Boundaries()
   {
      var posZone = DateTimeZone.ForOffset(UtcOffset.FromHours(1));
      var nearMaxPos = Instant.FromUtc(9999, 12, 31, 21, 30, 0).InZone(posZone);
      var hourly = RecurrenceRule.Create(RecurrenceFrequency.Hourly).Every(2).Take(5).Build();
      var hourlyResults = hourly.EnumerateOccurrences(nearMaxPos).ToArray();
      await Assert.That(hourlyResults.Length).IsEqualTo(1);

      var negZone = DateTimeZone.ForOffset(UtcOffset.FromHours(-5));
      var nearMaxNeg = Instant.FromUtc(9999, 12, 31, 1, 0, 0).InZone(negZone);
      var daily = RecurrenceRule.Create(RecurrenceFrequency.Daily).Take(5).Build();
      var dailyResults = daily.EnumerateOccurrences(nearMaxNeg).ToArray();
      await Assert.That(dailyResults.Length).IsEqualTo(1);

      var overflowMapping = negZone.MapLocal(new LocalDateTime(9999, 12, 31, 20, 0, 0));
      var tryResolved = overflowMapping.TryResolve(TransitionResolveMode.Lenient);
      await Assert.That(tryResolved.Failed).IsTrue();
      await Assert.That(tryResolved.Error.Code).IsEqualTo(TimeErrorCode.OutOfRange);
      await Assert.That(() => overflowMapping.Single()).ThrowsExactly<OverflowException>();
   }

   [Test]
   public async Task HolidayRuleMissingFifthOccurrenceAndOutOfRangeYearValidationWorkSafely()
   {
      var fifthMondayFeb = HolidayRule.Floating("Fifth Mon Feb", 2, IsoDayOfWeek.Monday, 5);
      await Assert.That(fifthMondayFeb.ResolveForYear(2026)).IsNull();
      await Assert.That(fifthMondayFeb.ResolveForYear(2044)).IsEqualTo(new LocalDate(2044, 2, 29));

      var extremeEaster = HolidayRule.EasterOffset("ExtremeEarly", -200);
      await Assert.That(extremeEaster.ResolveForYear(1)).IsNull();

      var cal = BusinessCalendar.CreateBuilder("FifthTest")
         .AddRule(fifthMondayFeb)
         .Build();

      await Assert.That(cal.IsHoliday(new LocalDate(2026, 2, 15))).IsFalse();
      await Assert.That(cal.IsHoliday(new LocalDate(2044, 2, 29))).IsTrue();
      await Assert.That(() => cal.GetHolidaysInYear(0)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => cal.GetHolidaysInYear(10_000)).ThrowsExactly<ArgumentOutOfRangeException>();
   }

   [Test]
   public async Task CoarseClockSuppressFlowFakeClockMonotonicGuardAndDiCoarseOverrideWork()
   {
      using (ExecutionContext.SuppressFlow())
      {
         var fc = FakeClock.FromUtc(2026, 6, 1, 12, 0, 0);
         using var coarse = new CoarseClock(10.Milliseconds(), fc, fc);
         await Assert.That(coarse.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 1, 12, 0, 0));
      }

      var fakeNegAuto = new FakeClock(Instant.FromUtc(2026, 6, 1, 12, 0, 0), autoAdvance: Duration.FromSeconds(-1));
      var t0 = fakeNegAuto.GetTimestamp();
      _ = fakeNegAuto.GetCurrentInstant();
      var t1 = fakeNegAuto.GetTimestamp();
      await Assert.That(t1).IsEqualTo(t0);

      var hugeMono = FakeClock.FromUtc(2026, 6, 1);
      hugeMono.AdvanceMonotonic(Duration.FromDays(10_000_000));
      await Assert.That(() => hugeMono.AdvanceMonotonic(Duration.FromDays(10_000_000))).ThrowsExactly<OverflowException>();

      var services = new ServiceCollection();
      services.AddBeskarTime(o => o.UseCoarseClock(alsoRegisterAsTimeProvider: true))
         .UseCoarseClock(20.Milliseconds(), alsoRegisterAsTimeProvider: false);

      await using var sp = services.BuildServiceProvider(new ServiceProviderOptions
      {
         ValidateScopes = true,
         ValidateOnBuild = true
      });

      var resolvedClock = sp.GetRequiredService<IClock>();
      await Assert.That(resolvedClock.GetCurrentInstant() > Instant.UnixEpoch).IsTrue();
   }

   [Test]
   public async Task AspNetCoreRejectsCrlfHeadersAndSanitizesBidiInTelemetryAndHttpDates()
   {
      var fakeClock = FakeClock.FromUtc(2026, 8, 1, 12, 0, 0);
      var observer = new RecordingTimeObserver();
      var services = new ServiceCollection();
      services.AddSingleton<ITimeObserver>(observer);
      services.AddBeskarTime(o => o.UseClock(fakeClock))
         .AddAspNetCore(o =>
         {
            o.RejectInvalidHeaderWithBadRequest = true;
            o.QueryParameterName = "tz";
         });

      await using var sp = services.BuildServiceProvider(new ServiceProviderOptions
      {
         ValidateScopes = true,
         ValidateOnBuild = true
      });

      var middleware = sp.GetRequiredService<BeskarRequestTimeZoneMiddleware>();

      await using (var s1 = sp.CreateAsyncScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = s1.ServiceProvider };
         ctx.Request.Headers["X-Time-Zone"] = "\r\nEurope/Berlin\r\n";
         var nextCalled = false;
         await middleware.InvokeAsync(ctx, _ => { nextCalled = true; return Task.CompletedTask; });
         await Assert.That(ctx.Response.StatusCode).IsEqualTo(StatusCodes.Status400BadRequest);
         await Assert.That(nextCalled).IsFalse();
      }

      await using (var s2 = sp.CreateAsyncScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = s2.ServiceProvider };
         ctx.Request.Headers["X-Time-Zone"] = "\r\n";
         var nextCalled = false;
         await middleware.InvokeAsync(ctx, _ => { nextCalled = true; return Task.CompletedTask; });
         await Assert.That(ctx.Response.StatusCode).IsEqualTo(StatusCodes.Status400BadRequest);
         await Assert.That(nextCalled).IsFalse();
      }

      await using (var s3 = sp.CreateAsyncScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = s3.ServiceProvider };
         ctx.Request.Headers["X-Time-Zone"] = "Europe/\u202EBerlin";
         await middleware.InvokeAsync(ctx, _ => Task.CompletedTask);
         await Assert.That(ctx.Response.StatusCode).IsEqualTo(StatusCodes.Status400BadRequest);
      }

      var requestEvents = observer.Events
         .Where(e => e.Operation == TimeOperationKind.RequestTimeZoneResolution)
         .ToArray();

      var lookupEvents = observer.Events
         .Where(e => e.Operation == TimeOperationKind.ZoneLookup)
         .ToArray();

      await Assert.That(requestEvents.Length).IsEqualTo(3);
      await Assert.That(lookupEvents.Length).IsEqualTo(3);

      for (var i = 0; i < observer.Events.Length; i++)
      {
         await Assert.That(observer.Events[i].TimeZoneId).IsEqualTo("<invalid-control-chars>");
      }

      var httpCtx = new DefaultHttpContext();
      httpCtx.Request.Headers.IfModifiedSince = "\r\nThu, 31 Dec 2026 18:41:34 GMT\r\n";
      await Assert.That(httpCtx.Request.TryGetIfModifiedSince(out _)).IsFalse();
   }

   [Test]
   public async Task JsonConvertersRejectOversizedPayloadsAndHandleEscapedAndMultiSegmentInputs()
   {
      var options = new JsonSerializerOptions().AddBeskarTimeConverters();
      var hugeJson = Encoding.UTF8.GetBytes("\"" + new string('A', 100_000) + "\"");

      await Assert.That(() => JsonSerializer.Deserialize<Instant>(hugeJson, options)).Throws<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<ZonedDateTime>(hugeJson, options)).Throws<JsonException>();
      await Assert.That(() => JsonSerializer.Deserialize<Period>(hugeJson, options)).Throws<JsonException>();

      var escapedBytes = Encoding.UTF8.GetBytes("\"\\u0032026-12-31T19:41:34+01:00[\\u0045urope\\/Berlin]\"");
      var first = new TestSequenceSegment(escapedBytes.AsMemory(0, 10));
      var second = first.Append(escapedBytes.AsMemory(10, 15));
      var third = second.Append(escapedBytes.AsMemory(25));
      var sequence = new ReadOnlySequence<byte>(first, 0, third, third.Memory.Length);
      var reader = new Utf8JsonReader(sequence);
      var deserialized = JsonSerializer.Deserialize<ZonedDateTime>(ref reader, options);

      await Assert.That(deserialized.Zone.Id).IsEqualTo("Europe/Berlin");
      await Assert.That(deserialized.ToInstant()).IsEqualTo(Instant.FromUtc(2026, 12, 31, 18, 41, 34));

      var mismatchJson = Encoding.UTF8.GetBytes("\"2026-01-01T12:00:00+02:00[Europe/Berlin]\"");
      var ex = await Assert.That(() => JsonSerializer.Deserialize<ZonedDateTime>(mismatchJson, options)).Throws<JsonException>();
      await Assert.That(ex).IsNotNull();

      if (ex is not null)
      {
         await Assert.That(ex.Message).Contains("disagrees");
      }
   }
}
