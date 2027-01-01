using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.DependencyInjection;
using Beskar.Time.Extensions;
using Beskar.Time.Observers;
using Beskar.Time.Tests.Support;
using Beskar.Time.TimeZones;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Time.Tests;

public sealed class ClocksTimersObserversAndDiTests
{
   [Test]
   [Arguments(1)]
   [Arguments(10)]
   [Arguments(50)]
   [Arguments(100)]
   [Arguments(250)]
   [Arguments(500)]
   [Arguments(1000)]
   public async Task CoarseClockCreateWithFrequencyRefreshesDeterministicallyOnFakeClock(int hz)
   {
      var fake = FakeClock.FromUtc(2026, 6, 15, 12, 0, 0);
      using var coarse = CoarseClock.CreateWithFrequency(hz, fake, fake);

      await Assert.That(coarse.IsDisposed).IsFalse();
      await Assert.That(coarse.RefreshCount).IsEqualTo(1L);
      await Assert.That(coarse.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 15, 12, 0, 0));

      fake.Advance(coarse.RefreshInterval * 3);

      await Assert.That(coarse.RefreshCount >= 4L).IsTrue();
      await Assert.That(coarse.GetCurrentInstant()).IsEqualTo(fake.GetCurrentInstant());
      await Assert.That(coarse.GetUtcNow()).IsEqualTo(fake.GetUtcNow());
      await Assert.That(coarse.CurrentUnixTimeTicks).IsEqualTo(fake.GetCurrentInstant().ToUnixTimeTicks());
      await Assert.That(coarse.CurrentUnixTimeMilliseconds).IsEqualTo(fake.GetCurrentInstant().ToUnixTimeMilliseconds());
   }

   [Test]
   [Arguments(0)]
   [Arguments(-1)]
   [Arguments(-100)]
   [Arguments(1001)]
   [Arguments(int.MaxValue)]
   public async Task CoarseClockCreateWithFrequencyRejectsOutOfRangeFrequencies(int invalidHz)
   {
      var fake = FakeClock.FromUtc(2026, 1, 1);
      await Assert.That(() => CoarseClock.CreateWithFrequency(invalidHz, fake, fake))
         .ThrowsExactly<ArgumentOutOfRangeException>();
   }

   [Test]
   [Arguments(-1L, -1L)]
   [Arguments(-9_999L, -1L)]
   [Arguments(-10_000L, -1L)]
   [Arguments(-10_001L, -2L)]
   [Arguments(0L, 0L)]
   [Arguments(9_999L, 0L)]
   [Arguments(10_000L, 1L)]
   public async Task CoarseClockCurrentUnixTimeMillisecondsFloorsPreAndPostEpochTicks(long unixTicks, long expectedMs)
   {
      var fake = new FakeClock(Instant.FromUnixTimeTicks(unixTicks));
      using var coarse = new CoarseClock(10.Milliseconds(), fake, fake);

      await Assert.That(coarse.CurrentUnixTimeTicks).IsEqualTo(unixTicks);
      await Assert.That(coarse.CurrentUnixTimeMilliseconds).IsEqualTo(expectedMs);
   }

   [Test]
   public async Task CoarseClockSharedDisposalProtectionIdempotentDisposeAndExceptionShieldingWork()
   {
      CoarseClock.Shared.Dispose();
      await CoarseClock.Shared.DisposeAsync();
      await Assert.That(CoarseClock.Shared.IsDisposed).IsFalse();

      var fake = FakeClock.FromUtc(2026, 1, 1);
      await Assert.That(() => new CoarseClock(Duration.FromMicroseconds(500), fake, fake))
         .ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new CoarseClock(25.Hours(), fake, fake))
         .ThrowsExactly<ArgumentOutOfRangeException>();

      var throwingClock = new ThrowingTestClock();
      using var shielded = new CoarseClock(10.Milliseconds(), throwingClock, fake);
      fake.Advance(50.Milliseconds());
      await Assert.That(shielded.GetCurrentInstant()).IsEqualTo(Instant.UnixEpoch);

      await shielded.DisposeAsync();
      shielded.Dispose();
      await shielded.DisposeAsync();
      await Assert.That(shielded.IsDisposed).IsTrue();

      var asyncFake = FakeClock.FromUtc(2026, 2, 1);
      var asyncCoarse = new CoarseClock(10.Milliseconds(), asyncFake, asyncFake);
      await asyncCoarse.DisposeAsync();
      await Assert.That(asyncCoarse.IsDisposed).IsTrue();
   }

   [Test]
   public async Task FakeClockAdvanceJumpAutoAdvanceTimersAndReentrantCallbacksAreDeterministic()
   {
      var start = Instant.FromUtc(2026, 6, 15, 10, 0, 0);
      var clock = new FakeClock(start);

      clock.AdvanceSeconds(30);
      clock.AdvanceMinutes(2);
      clock.AdvanceHours(1);
      clock.AdvanceDays(1);
      await Assert.That(clock.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 16, 11, 2, 30));

      var ticksBeforeJump = clock.GetTimestamp();
      clock.JumpWallClock(5.Hours());
      await Assert.That(clock.GetTimestamp()).IsEqualTo(ticksBeforeJump);
      await Assert.That(clock.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 16, 16, 2, 30));

      clock.AdvanceMonotonic(10.Seconds());
      await Assert.That(clock.GetTimestamp() > ticksBeforeJump).IsTrue();
      await Assert.That(() => clock.AdvanceMonotonic(Duration.FromSeconds(-1))).ThrowsExactly<ArgumentOutOfRangeException>();

      clock.Reset(start);
      clock.AutoAdvance = 1.Seconds();
      await Assert.That(clock.GetCurrentInstant()).IsEqualTo(start);
      await Assert.That(clock.GetCurrentInstant()).IsEqualTo(start + 1.Seconds());
      await Assert.That(clock.AutoAdvance).IsEqualTo(1.Seconds());
      clock.AutoAdvance = Duration.Zero;

      clock.SetLocalTimeZone(TimeZoneInfo.Utc);
      await Assert.That(clock.LocalTimeZone).IsEqualTo(TimeZoneInfo.Utc);

      var order = new List<string>();
      ITimer? spawned = null;
      ITimer? cancelled = null;

      using var tLate = clock.CreateTimer(_ => order.Add("late"), null, TimeSpan.FromSeconds(30), Timeout.InfiniteTimeSpan);
      cancelled = clock.CreateTimer(_ => order.Add("should-not-fire"), null, TimeSpan.FromSeconds(20), Timeout.InfiniteTimeSpan);
      using var tEarly = clock.CreateTimer(
         _ =>
         {
            order.Add("early");
            cancelled.Dispose();
            spawned = clock.CreateTimer(_ => order.Add("spawned"), null, TimeSpan.FromSeconds(5), Timeout.InfiniteTimeSpan);
         },
         null,
         TimeSpan.FromSeconds(10),
         Timeout.InfiniteTimeSpan);

      using var periodic = clock.CreateTimer(_ => order.Add("tick"), null, TimeSpan.FromSeconds(12), TimeSpan.FromSeconds(10));

      clock.Advance(35.Seconds());
      await Assert.That(order).IsEquivalentTo(["early", "tick", "tick", "late", "tick"]);

      clock.Advance(5.Seconds());
      spawned?.Dispose();
      cancelled.Dispose();

      await Assert.That(order).IsEquivalentTo(["early", "tick", "tick", "late", "tick", "spawned"]);

      var disabledTimer = clock.CreateTimer(_ => order.Add("disabled"), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
      var changed = disabledTimer.Change(TimeSpan.FromSeconds(5), Timeout.InfiniteTimeSpan);
      await Assert.That(changed).IsTrue();
      clock.Advance(5.Seconds());
      await Assert.That(order[^1]).IsEqualTo("disabled");
      await disabledTimer.DisposeAsync();
      await Assert.That(disabledTimer.Change(TimeSpan.FromSeconds(1), Timeout.InfiniteTimeSpan)).IsFalse();
   }

   [Test]
   [Arguments(0L, 1000L, false)]
   [Arguments(500L, 1000L, false)]
   [Arguments(-500L, 1000L, false)]
   [Arguments(1000L, 1000L, false)]
   [Arguments(-1000L, 1000L, false)]
   [Arguments(1001L, 1000L, true)]
   [Arguments(-1001L, 1000L, true)]
   [Arguments(60_000L, 5000L, true)]
   [Arguments(-60_000L, 5000L, true)]
   public async Task ClockDriftMonitorClassifiesPositiveNegativeAndBoundaryJumps(
      long wallJumpMs,
      long maxAllowedMs,
      bool shouldBreach)
   {
      var fake = FakeClock.FromUtc(2026, 6, 15, 12, 0, 0);
      var observer = new RecordingTimeObserver();
      var monitor = new ClockDriftMonitor(fake, fake, Duration.FromMilliseconds(maxAllowedMs), new TimeObserverDispatcher([observer]));

      fake.Advance(10.Seconds());
      fake.JumpWallClock(Duration.FromMilliseconds(wallJumpMs));

      var result = monitor.CheckDrift(reanchor: false);

      await Assert.That(result.Failed).IsEqualTo(shouldBreach);

      if (shouldBreach)
      {
         await Assert.That(result.Error.Code).IsEqualTo(TimeErrorCode.ClockDriftExceeded);
         await Assert.That(observer.Events.Length).IsEqualTo(1);
         await Assert.That(observer.Events[0].ErrorCode).IsEqualTo(TimeErrorCode.ClockDriftExceeded);

         monitor.Reanchor();
         await Assert.That(monitor.CheckDrift().HasValue).IsTrue();
      }
      else
      {
         await Assert.That(result.Success.Drift).IsEqualTo(Duration.FromMilliseconds(wallJumpMs));
         await Assert.That(result.Success.ExceededThreshold).IsFalse();
         await Assert.That(observer.Events.Length).IsEqualTo(0);
      }
   }

   [Test]
   public async Task ClockAdaptersZonedClockAndObserverDispatcherShieldingWork()
   {
      var fake = FakeClock.FromUtc(2026, 6, 15, 12, 0, 0);
      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var zonedClock = fake.InZone(berlin);

      await Assert.That(zonedClock.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 15, 12, 0, 0));
      await Assert.That(zonedClock.GetCurrentLocalDateTime()).IsEqualTo(new LocalDateTime(2026, 6, 15, 14, 0, 0));
      await Assert.That(zonedClock.GetCurrentDate()).IsEqualTo(new LocalDate(2026, 6, 15));
      await Assert.That(zonedClock.GetCurrentTimeOfDay()).IsEqualTo(new LocalTime(14, 0, 0));
      await Assert.That(zonedClock.GetCurrentOffsetDateTime().Offset).IsEqualTo(UtcOffset.FromHours(2));
      await Assert.That(zonedClock.InZone(DateTimeZone.Utc).GetCurrentTimeOfDay()).IsEqualTo(new LocalTime(12, 0, 0));

      var utcClock = fake.InUtc();
      await Assert.That(utcClock.Zone).IsSameReferenceAs(DateTimeZone.Utc);

      var customClock = new CustomFixedTestClock();
      var adaptedProvider = customClock.ToTimeProvider();
      await Assert.That(adaptedProvider.GetCurrentInstant()).IsEqualTo(CustomFixedTestClock.FixedInstant);

      var roundTrippedClock = adaptedProvider.ToBeskarClock();
      await Assert.That(roundTrippedClock.GetCurrentInstant()).IsEqualTo(CustomFixedTestClock.FixedInstant);
      await Assert.That(((TimeProvider)fake).ToBeskarClock()).IsSameReferenceAs(fake);
      await Assert.That(((IClock)fake).ToTimeProvider()).IsSameReferenceAs(fake);

      var recorder = new RecordingTimeObserver();
      var dispatcher = new TimeObserverDispatcher([new ThrowingTimeObserver(), new AsyncThrowingTimeObserver(), recorder]);
      var ev = new TimeEvent(TimeOperationKind.ZoneLookup, true, Instant.UnixEpoch, TimeZoneId: "UTC");
      await dispatcher.DispatchAsync(ev);

      await Assert.That(recorder.Events.Length).IsEqualTo(1);
      await Assert.That(recorder.Events[0].TimeZoneId).IsEqualTo("UTC");
      await Assert.That(() => new ClockDriftMonitor(fake, fake, Duration.Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
   }

   [Test]
   [Arguments(true, true)]
   [Arguments(true, false)]
   [Arguments(false, true)]
   [Arguments(false, false)]
   public async Task DependencyInjectionPassesStrictValidationAcrossCoarseClockAndToggleCombinations(
      bool startWithCoarseAsProvider,
      bool registerDefaultCalendars)
   {
      var services = new ServiceCollection();
      var builder = services.AddBeskarTime(opts =>
      {
         opts.DefaultTimeZoneId = "Europe/Berlin";
         opts.RegisterDefaultBusinessCalendars = registerDefaultCalendars;
         opts.UseCoarseClockFrequency(100, alsoRegisterAsTimeProvider: startWithCoarseAsProvider);
      });

      if (startWithCoarseAsProvider)
      {
         builder.UseCoarseClock(20.Milliseconds(), alsoRegisterAsTimeProvider: false);
      }

      var providerOptions = new ServiceProviderOptions
      {
         ValidateScopes = true,
         ValidateOnBuild = true
      };

      using var sp1 = services.BuildServiceProvider(providerOptions);
      using var sp2 = services.BuildServiceProvider(providerOptions);

      var clock1 = sp1.GetRequiredService<IClock>();
      var clock2 = sp2.GetRequiredService<IClock>();
      var zoned1 = sp1.GetRequiredService<ZonedClock>();
      var registry1 = sp1.GetRequiredService<IBusinessCalendarRegistry>();

      await Assert.That(clock1).IsNotSameReferenceAs(clock2);
      await Assert.That(zoned1.Zone.Id).IsEqualTo("Europe/Berlin");
      await Assert.That(registry1.TryGet("TARGET2", out _)).IsEqualTo(registerDefaultCalendars);
   }

   [Test]
   public async Task DependencyInjectionCustomClockRegistrationsAndOptionGuardsWork()
   {
      var fake = FakeClock.FromUtc(2026, 5, 1, 8, 0, 0);
      var services = new ServiceCollection();
      services.AddBeskarTime(opts => opts.UseClock(fake))
         .UseClock<CustomFixedTestClock>()
         .UseClock(_ => fake)
         .UseClock(fake);

      using var sp = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
      await Assert.That(sp.GetRequiredService<IClock>().GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 5, 1, 8, 0, 0));
      await Assert.That(sp.GetRequiredService<TimeProvider>()).IsSameReferenceAs(fake);

      var badServices = new ServiceCollection();
      await Assert.That(() => badServices.AddBeskarTime(opts => opts.DefaultTimeZoneId = "Bad\r\nZone")).ThrowsExactly<ArgumentException>();
      await Assert.That(() => badServices.AddBeskarTime(opts => opts.UseCoarseClockFrequency(0))).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => badServices.AddBeskarTime(opts => opts.UseCoarseClockFrequency(1001))).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => badServices.AddBeskarTime(opts => opts.UseCoarseClock(Duration.FromMicroseconds(100)))).ThrowsExactly<ArgumentOutOfRangeException>();
   }
}
