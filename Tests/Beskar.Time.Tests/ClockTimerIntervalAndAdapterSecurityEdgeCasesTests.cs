using Beskar.Audit.Contracts.Enums;
using Beskar.Audit.Contracts.Interfaces;
using Beskar.Audit.DependencyInjection;
using Beskar.Time.AspNetCore;
using Beskar.Time.Audit;
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.DependencyInjection;
using Beskar.Time.Extensions;
using Beskar.Time.Intervals;
using Beskar.Time.Observers;
using Beskar.Time.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Time.Tests;

public sealed class ClockTimerIntervalAndAdapterSecurityEdgeCasesTests
{
   [Test]
   public async Task FakeClockTimersFireInChronologicalOrderHandleOneShotPauseRescheduleAndReentrancy()
   {
      var clock = FakeClock.FromUtc(2026, 6, 1, 0, 0, 0);
      var log = new List<string>();

      using var tFast = clock.CreateTimer(_ => log.Add("fast"), null, TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(20));
      using var tSlow = clock.CreateTimer(_ => log.Add("slow"), null, TimeSpan.FromMilliseconds(25), TimeSpan.FromMilliseconds(25));
      using var tOneShot = clock.CreateTimer(_ => log.Add("once"), null, TimeSpan.FromMilliseconds(15), Timeout.InfiniteTimeSpan);

      clock.Advance(60.Milliseconds());
      await Assert.That(log).IsEquivalentTo(["fast", "once", "slow", "fast", "fast", "slow"]);

      var paused = tFast.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
      await Assert.That(paused).IsTrue();
      log.Clear();

      clock.Advance(50.Milliseconds());
      await Assert.That(log).IsEquivalentTo(["slow", "slow"]);

      ITimer? selfDisposing = null;
      var selfFired = 0;
      selfDisposing = clock.CreateTimer(_ =>
      {
         selfFired++;
         _ = clock.GetCurrentInstant();
         selfDisposing?.Dispose();
      }, null, TimeSpan.FromMilliseconds(5), TimeSpan.FromMilliseconds(5));

      clock.Advance(50.Milliseconds());
      await Assert.That(selfFired).IsEqualTo(1);
      await Assert.That(selfDisposing.Change(TimeSpan.FromMilliseconds(5), TimeSpan.FromMilliseconds(5))).IsFalse();
   }

   [Test]
   public async Task CoarseClockSupportsHighConcurrencyAndDriftMonitorHandlesBackwardJumpsAndWithinThreshold()
   {
      var clock = FakeClock.FromUtc(2026, 6, 1, 12, 0, 0);
      await using var coarse = CoarseClock.CreateWithFrequency(1_000, clock, clock);
      await Assert.That(coarse.RefreshInterval).IsEqualTo(1.Milliseconds());

      var writer = Task.Run(() =>
      {
         for (var i = 0; i < 200; i++)
         {
            clock.Advance(1.Milliseconds());
         }
      });

      var readers = new Task<bool>[8];

      for (var r = 0; r < readers.Length; r++)
      {
         readers[r] = Task.Run(() =>
         {
            var prev = Instant.MinValue;

            for (var i = 0; i < 500; i++)
            {
               var cur = coarse.GetCurrentInstant();

               if (cur < prev)
               {
                  return false;
               }

               prev = cur;
            }

            return true;
         });
      }

      await writer;
      var results = await Task.WhenAll(readers);
      await Assert.That(results.All(ok => ok)).IsTrue();
      await Assert.That(coarse.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 1, 12, 0, 0, 200));

      await coarse.DisposeAsync();
      await coarse.DisposeAsync();
      await Assert.That(coarse.IsDisposed).IsTrue();

      var driftClock = FakeClock.FromUtc(2026, 6, 1, 12, 0, 0);
      var recorder = new RecordingTimeObserver();
      var monitor = new ClockDriftMonitor(driftClock, driftClock, 500.Milliseconds(), new TimeObserverDispatcher([recorder]));

      driftClock.JumpWallClock(100.Milliseconds());
      var smallDrift = monitor.CheckDrift();
      await Assert.That(smallDrift.HasValue).IsTrue();
      await Assert.That(smallDrift.Success.Drift).IsEqualTo(100.Milliseconds());
      await Assert.That(smallDrift.Success.ExceededThreshold).IsFalse();

      driftClock.JumpWallClock(Duration.FromSeconds(-2));
      var backwardJump = monitor.CheckDrift();
      await Assert.That(backwardJump.Failed).IsTrue();
      await Assert.That(backwardJump.Error.Code).IsEqualTo(TimeErrorCode.ClockDriftExceeded);
      await Assert.That(recorder.Events.Length).IsEqualTo(1);
      await Assert.That(recorder.Events[0].DriftMilliseconds).IsEqualTo(-1900L);
   }

   [Test]
   public async Task IntervalAlgebraHandlesAbuttingDuplicatesNestedAndFullUnboundedMerges()
   {
      var t0 = Instant.FromUtc(2026, 6, 1, 8, 0);

      var abutAndDup = IntervalAlgebra.Coalesce([
         new Interval(t0.PlusHours(2), t0.PlusHours(4)),
         new Interval(t0, t0.PlusHours(2)),
         new Interval(t0, t0.PlusHours(2)),
         new Interval(t0.PlusHours(1), t0.PlusHours(3))
      ]);
      await Assert.That(abutAndDup.Length).IsEqualTo(1);
      await Assert.That(abutAndDup[0]).IsEqualTo(new Interval(t0, t0.PlusHours(4)));

      var becomesUnbounded = IntervalAlgebra.Coalesce([
         new Interval(null, t0.PlusHours(2)),
         new Interval(t0.PlusHours(1), null)
      ]);
      await Assert.That(becomesUnbounded.Length).IsEqualTo(1);
      await Assert.That(becomesUnbounded[0]).IsEqualTo(Interval.Unbounded);

      var exactPrefixCut = IntervalAlgebra.Subtract(
         new Interval(t0, t0.PlusHours(4)),
         [new Interval(t0, t0.PlusHours(1)), new Interval(t0.PlusHours(3), t0.PlusHours(4))]);
      await Assert.That(exactPrefixCut.Length).IsEqualTo(1);
      await Assert.That(exactPrefixCut[0]).IsEqualTo(new Interval(t0.PlusHours(1), t0.PlusHours(3)));

      var disjointCut = IntervalAlgebra.Subtract(
         new Interval(t0, t0.PlusHours(2)),
         [new Interval(t0.PlusHours(5), t0.PlusHours(6))]);
      await Assert.That(disjointCut.Length).IsEqualTo(1);
      await Assert.That(disjointCut[0]).IsEqualTo(new Interval(t0, t0.PlusHours(2)));
   }

   [Test]
   public async Task AspNetCoreAndAuditAdaptersHandleOversizedHeadersWhitespaceSurrogateSplitAndDuplicateQueryParams()
   {
      var fakeClock = FakeClock.FromUtc(2026, 7, 1, 12, 0, 0);
      var auditSink = new TestAuditCaptureSink();

      var services = new ServiceCollection();
      services.AddBeskarAudit().AddSink(auditSink);
      services.AddBeskarTime(o => o.UseClock(fakeClock))
         .UseBeskarAudit()
         .AddAspNetCore(o =>
         {
            o.HeaderName = "X-Time-Zone";
            o.QueryParameterName = "tz";
            o.DefaultTimeZoneId = "UTC";
            o.RejectInvalidHeaderWithBadRequest = true;
         });

      await using var sp = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
      var middleware = sp.GetRequiredService<BeskarRequestTimeZoneMiddleware>();

      await using (var s1 = sp.CreateAsyncScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = s1.ServiceProvider };
         ctx.Request.Headers["X-Time-Zone"] = "   Europe/Berlin   ";
         string? resolved = null;

         await middleware.InvokeAsync(ctx, c =>
         {
            resolved = c.RequestServices.GetRequiredService<IRequestTimeZoneAccessor>().TimeZone.Id;
            return Task.CompletedTask;
         });

         await Assert.That(resolved).IsEqualTo("Europe/Berlin");
      }

      await using (var s2 = sp.CreateAsyncScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = s2.ServiceProvider };
         ctx.Request.Headers["X-Time-Zone"] = "   ";
         var fromReq = true;

         await middleware.InvokeAsync(ctx, c =>
         {
            fromReq = c.RequestServices.GetRequiredService<IRequestTimeZoneAccessor>().WasResolvedFromRequest;
            return Task.CompletedTask;
         });

         await Assert.That(ctx.Response.StatusCode).IsEqualTo(StatusCodes.Status200OK);
         await Assert.That(fromReq).IsFalse();
      }

      await using (var s3 = sp.CreateAsyncScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = s3.ServiceProvider };
         ctx.Request.Headers["X-Time-Zone"] = new string('Z', 500);
         await middleware.InvokeAsync(ctx, _ => Task.CompletedTask);
         await Assert.That(ctx.Response.StatusCode).IsEqualTo(StatusCodes.Status400BadRequest);
      }

      await using (var s4 = sp.CreateAsyncScope())
      {
         var ctx = new DefaultHttpContext { RequestServices = s4.ServiceProvider };
         ctx.Request.QueryString = new QueryString("?tz=UTC&tz=Europe/Berlin");
         await middleware.InvokeAsync(ctx, _ => Task.CompletedTask);
         await Assert.That(ctx.Response.StatusCode).IsEqualTo(StatusCodes.Status400BadRequest);
      }

      var multiIfMod = new DefaultHttpContext();
      multiIfMod.Request.Headers.Append("If-Modified-Since", "Wed, 01 Jul 2026 12:00:00 GMT");
      multiIfMod.Request.Headers.Append("If-Modified-Since", "Thu, 02 Jul 2026 12:00:00 GMT");
      await Assert.That(multiIfMod.Request.TryGetIfModifiedSince(out _)).IsFalse();

      var observer = new BeskarAuditTimeObserver(sp.GetRequiredService<IAuditRecorder>(), recordInfoEvents: true);
      var surrogateBoundaryDetail = new string('A', 511) + "\uD83D\uDE00";
      await observer.OnEventAsync(new TimeEvent(TimeOperationKind.ZoneLookup, true, fakeClock.GetCurrentInstant(), TimeZoneId: "UTC", Detail: surrogateBoundaryDetail));

      await Assert.That(auditSink.Records.Length).IsGreaterThanOrEqualTo(3);
      await Assert.That(auditSink.Records.Any(r => r.ScopeId == "<oversized>" && r.Severity == AuditSeverity.Warning)).IsTrue();
   }
}
