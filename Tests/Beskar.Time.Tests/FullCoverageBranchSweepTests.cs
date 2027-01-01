using System.Globalization;
using Beskar.Audit.Contracts.Interfaces;
using Beskar.Audit.DependencyInjection;
using Beskar.Time.AspNetCore;
using Beskar.Time.Audit;
using Beskar.Time.Calendars;
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Exceptions;
using Beskar.Time.Contracts.Models;
using Beskar.Time.DependencyInjection;
using Beskar.Time.Extensions;
using Beskar.Time.Intervals;
using Beskar.Time.Scheduling;
using Beskar.Time.Tests.Support;
using Beskar.Time.TimeZones;
using Beskar.Time.Validation;
using Beskar.Validation.Contracts.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Time.Tests;

public sealed class FullCoverageBranchSweepTests
{
   [Test]
   public async Task ValidationAdapterHitsAllRemainingMinMaxAndPeriodFailureBranches()
   {
      var now = Instant.FromUtc(2026, 6, 15, 12, 0, 0);
      var count = RunRemainingValidationFailures(now);
      await Assert.That(count).IsEqualTo(7);
   }

   [Test]
   public async Task ZonedDateTimeZoneIntervalMappingUtcOffsetAndIntervalAlgebraCoverAllBranches()
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var start = Instant.FromUtc(2026, 6, 15, 12, 0, 0).InZone(berlin);

      await Assert.That(start.PlusHours(1).Hour).IsEqualTo(15);
      await Assert.That(start.PlusMinutes(30).Minute).IsEqualTo(30);
      await Assert.That(start.PlusSeconds(45).Second).IsEqualTo(45);
      await Assert.That(start.PlusMonths(1).Month).IsEqualTo(7);
      await Assert.That(start.PlusYears(1).Year).IsEqualTo(2027);
      await Assert.That(start.Minus(1.Hours()).Hour).IsEqualTo(13);
      await Assert.That(start.ToDateTimeUtc()).IsEqualTo(new DateTime(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc));
      await Assert.That(start.ToDateTimeOffset().Offset).IsEqualTo(TimeSpan.FromHours(2));
      await Assert.That(start.Year).IsEqualTo(2026);
      await Assert.That(start.Month).IsEqualTo(6);
      await Assert.That(start.Day).IsEqualTo(15);
      await Assert.That(start.DayOfWeek).IsEqualTo(IsoDayOfWeek.Monday);
      await Assert.That(start.Second).IsEqualTo(0);
      await Assert.That(start.NanosecondOfSecond).IsEqualTo(0);

      var gap = new LocalDateTime(2026, 3, 29, 2, 30, 0);
      var shifted = gap.InZone("Europe/Berlin", TransitionResolveMode.ShiftForward);
      await Assert.That(shifted.Hour).IsEqualTo(3);
      await Assert.That(shifted.Minute).IsEqualTo(30);

      var gapViaZone = gap.InZone(berlin, TransitionResolveMode.Lenient);
      await Assert.That(gapViaZone.Hour).IsEqualTo(3);
      await Assert.That(gap.TryInZone(berlin, TransitionResolveMode.Strict).Failed).IsTrue();

      var gapMapping = berlin.MapLocal(gap);
      await Assert.That(() => gapMapping.First()).ThrowsExactly<SkippedTimeException>();
      await Assert.That(() => gapMapping.Last()).ThrowsExactly<SkippedTimeException>();

      var unboundedInterval = new ZoneInterval("UTC", null, null, UtcOffset.Zero, UtcOffset.Zero);
      await Assert.That(() => unboundedInterval.IsoLocalStart).ThrowsExactly<InvalidOperationException>();
      await Assert.That(() => unboundedInterval.IsoLocalEnd).ThrowsExactly<InvalidOperationException>();
      await Assert.That(() => new ZoneInterval("BAD", Instant.UnixEpoch, Instant.UnixEpoch, UtcOffset.Zero, UtcOffset.Zero)).ThrowsExactly<ArgumentException>();

      await Assert.That(UtcOffset.MinValue < UtcOffset.MaxValue).IsTrue();
      await Assert.That(UtcOffset.MinValue <= UtcOffset.MaxValue).IsTrue();
      await Assert.That(UtcOffset.MaxValue > UtcOffset.MinValue).IsTrue();
      await Assert.That(UtcOffset.MaxValue >= UtcOffset.MinValue).IsTrue();
      await Assert.That(UtcOffset.FromHours(1).TotalTicks).IsEqualTo(TimeSpan.FromHours(1).Ticks);
      await Assert.That(+UtcOffset.FromHours(1)).IsEqualTo(UtcOffset.FromHours(1));
      await Assert.That(() => new UtcOffset(100_000)).ThrowsExactly<ArgumentOutOfRangeException>();

      var t0 = Instant.FromUtc(2026, 1, 1);
      var t1 = Instant.FromUtc(2026, 1, 2);
      var sortedUnbounded = IntervalAlgebra.Coalesce([
         new Interval(t1, null),
         new Interval(null, t0),
         new Interval(null, t0.PlusHours(1)),
         new Interval(t0.PlusHours(6), null)
      ]);
      await Assert.That(sortedUnbounded.Length).IsEqualTo(2);
      await Assert.That(IntervalAlgebra.Subtract(new Interval(t0, t1), []).Length).IsEqualTo(1);
   }

   [Test]
   public async Task AuditObserverClockDriftRegistryAndAspNetCoreEdgeBranchesAreCovered()
   {
      var clock = FakeClock.FromUtc(2026, 6, 1, 12, 0, 0);
      await Assert.That(() => new ClockDriftMonitor(clock, clock, Duration.Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
      var monitor = new ClockDriftMonitor(clock, clock, 1.Seconds());
      monitor.Reanchor();
      await Assert.That(monitor.CheckDrift().HasValue).IsTrue();

      var reg = new InMemoryBusinessCalendarRegistry(registerDefaults: false);
      await Assert.That(reg.TryGet("", out _)).IsFalse();

      var sink = new TestAuditCaptureSink();
      var services = new ServiceCollection();
      services.AddBeskarAudit().AddSink(sink);
      await using var sp = services.BuildServiceProvider();

      var observer = new BeskarAuditTimeObserver(sp.GetRequiredService<IAuditRecorder>(), recordInfoEvents: true);
      TimeOperationKind[] allOps =
      [
         TimeOperationKind.ZoneLookup,
         TimeOperationKind.LocalMappingResolution,
         TimeOperationKind.CronEvaluation,
         TimeOperationKind.RecurrenceEvaluation,
         TimeOperationKind.BusinessDayCalculation,
         TimeOperationKind.ClockDriftCheck,
         TimeOperationKind.RequestTimeZoneResolution
      ];

      for (var i = 0; i < allOps.Length; i++)
      {
         await observer.OnEventAsync(new TimeEvent(allOps[i], true, Instant.UnixEpoch, TimeZoneId: "UTC"));
      }

      var unpairedHigh = "Zone\uD800End";
      var unpairedLow = "Zone\uDC00End";
      await observer.OnEventAsync(new TimeEvent(TimeOperationKind.ZoneLookup, false, Instant.UnixEpoch, TimeZoneId: unpairedHigh, ErrorCode: TimeErrorCode.InvalidTimeZone, ErrorMessage: unpairedLow));

      await Assert.That(sink.Records.Length).IsEqualTo(allOps.Length + 1);

      var badDi = new ServiceCollection();
      await Assert.That(() => badDi.AddBeskarTime(o => o.DefaultTimeZoneId = "")).ThrowsExactly<ArgumentException>();
      await Assert.That(() => badDi.AddBeskarTime().AddAspNetCore(o => o.DefaultTimeZoneId = "")).ThrowsExactly<ArgumentException>();

      var appServices = new ServiceCollection();
      appServices.AddBeskarTime().AddAspNetCore();
      await using var appSp = appServices.BuildServiceProvider();
      var appBuilder = new ApplicationBuilder(appSp);
      appBuilder.UseBeskarRequestTimeZone();
      var pipeline = appBuilder.Build();
      await Assert.That(pipeline).IsNotNull();

      var httpCtx = new DefaultHttpContext();
      httpCtx.Request.Headers["If-Modified-Since"] = "not-a-valid-http-date";
      await Assert.That(httpCtx.Request.TryGetIfModifiedSince(out _)).IsFalse();
      await Assert.That(httpCtx.Request.IsNotModifiedSince(Instant.UnixEpoch)).IsFalse();
   }

   private static int RunRemainingValidationFailures(Instant now)
   {
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var ctx = new ValidationContext(options: ValidationOptions.Default);

      ctx.ValidateDuration("MinDur", 1.Seconds(), minInclusive: 10.Seconds());
      ctx.ValidateDuration("MaxDur", 2.Hours(), maxInclusive: 1.Hours());
      ctx.ValidateInterval("MaxInt", Interval.FromStartAndDuration(now, 5.Hours()), maxDuration: 1.Hours());
      ctx.ValidateDateInterval("MaxDi", new DateInterval(new LocalDate(2026, 1, 1), new LocalDate(2026, 1, 20)), maxDays: 5);
      ctx.ValidateZonedDateTime("MinZdt", now.Minus(2.Hours()).InZone(berlin), minInstant: now);
      ctx.ValidateZonedDateTime("MaxZdt", now.Plus(2.Hours()).InZone(berlin), maxInstant: now);
      ctx.ValidatePeriod("DateOnlyPer", Period.FromHours(2), requireDateOnly: true);

      using var result = ctx.Complete();
      return result.Errors.Length;
   }
}
