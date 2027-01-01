using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.Observers;
using Beskar.Time.Tests.Support;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Tests;

public sealed class ClocksAndDriftTests
{
   [Test]
   public async Task FakeClockActsAsBothIClockAndTimeProviderDeterministically()
   {
      var clock = FakeClock.FromUtc(2026, 6, 1, 10, 0, 0);
      var start = clock.GetCurrentInstant();
      var startMono = MonotonicTimestamp.FromTimeProvider(clock);

      clock.Advance(45.Minutes());

      var after = clock.GetCurrentInstant();
      var elapsedMono = startMono.GetElapsedDuration(clock);

      await Assert.That(after - start).IsEqualTo(45.Minutes());
      await Assert.That(elapsedMono).IsEqualTo(45.Minutes());
      await Assert.That(clock.GetUtcNow()).IsEqualTo(after.ToDateTimeOffset());

      var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
      var zonedClock = clock.InZone(berlin);
      await Assert.That(zonedClock.GetCurrentLocalDateTime()).IsEqualTo(new LocalDateTime(2026, 6, 1, 12, 45, 0));
      await Assert.That(zonedClock.GetCurrentDate()).IsEqualTo(new LocalDate(2026, 6, 1));
   }

   [Test]
   public async Task FakeClockAutoAdvanceMovesDeterministicallyOnReads()
   {
      var clock = new FakeClock(Instant.FromUtc(2026, 1, 1, 0, 0, 0), autoAdvance: 1.Seconds());
      var first = clock.GetCurrentInstant();
      var second = clock.GetCurrentInstant();
      var third = clock.GetCurrentInstant();

      await Assert.That(second - first).IsEqualTo(1.Seconds());
      await Assert.That(third - second).IsEqualTo(1.Seconds());
   }

   [Test]
   public async Task ClockDriftMonitorDetectsWallClockJumpsAndShieldsThrowingObservers()
   {
      var clock = FakeClock.FromUtc(2026, 6, 1, 12, 0, 0);
      var recorder = new RecordingTimeObserver();
      var dispatcher = new TimeObserverDispatcher([new ThrowingTimeObserver(), recorder]);
      var monitor = new ClockDriftMonitor(clock, clock, maxAllowedDrift: 500.Milliseconds(), dispatcher);

      clock.Advance(10.Seconds());
      var normal = monitor.CheckDrift();
      await Assert.That(normal.HasValue).IsTrue();
      await Assert.That(normal.Success.ExceededThreshold).IsFalse();
      await Assert.That(normal.Success.Drift).IsEqualTo(Duration.Zero);

      clock.JumpWallClock(3.Seconds());
      var breached = monitor.CheckDrift(reanchor: true);
      await Assert.That(breached.Failed).IsTrue();
      await Assert.That(breached.Error.Code).IsEqualTo(TimeErrorCode.ClockDriftExceeded);
      await Assert.That(recorder.Events.Length).IsEqualTo(1);
      await Assert.That(recorder.Events[0].Operation).IsEqualTo(TimeOperationKind.ClockDriftCheck);
      await Assert.That(recorder.Events[0].DriftMilliseconds).IsEqualTo(3000L);

      clock.Advance(5.Seconds());
      var afterReanchor = monitor.CheckDrift();
      await Assert.That(afterReanchor.HasValue).IsTrue();
   }
}
