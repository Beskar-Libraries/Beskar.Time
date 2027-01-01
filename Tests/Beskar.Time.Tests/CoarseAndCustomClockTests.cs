using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.DependencyInjection;
using Beskar.Time.Extensions;
using Beskar.Time.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Time.Tests;

public sealed class CoarseAndCustomClockTests
{
   [Test]
   public async Task CoarseClockUpdatesOnlyOnTimerTicksAndStopsUpdatingAfterDispose()
   {
      var backing = FakeClock.FromUtc(2026, 6, 1, 12, 0, 0);
      using var coarse = new CoarseClock(50.Milliseconds(), backing, backing);

      await Assert.That(coarse.RefreshInterval).IsEqualTo(50.Milliseconds());
      await Assert.That(coarse.RefreshCount).IsEqualTo(1L);
      await Assert.That(coarse.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 1, 12, 0, 0));
      await Assert.That(coarse.CurrentUnixTimeTicks).IsEqualTo(Instant.FromUtc(2026, 6, 1, 12, 0, 0).ToUnixTimeTicks());
      await Assert.That(coarse.CurrentUnixTimeMilliseconds).IsEqualTo(Instant.FromUtc(2026, 6, 1, 12, 0, 0).ToUnixTimeMilliseconds());
      await Assert.That(coarse.GetUtcNow()).IsEqualTo(Instant.FromUtc(2026, 6, 1, 12, 0, 0).ToDateTimeOffset());
      await Assert.That(coarse.TimestampFrequency).IsEqualTo(backing.TimestampFrequency);
      await Assert.That(coarse.GetTimestamp()).IsEqualTo(0L);

      backing.Advance(25.Milliseconds());
      await Assert.That(coarse.RefreshCount).IsEqualTo(1L);
      await Assert.That(coarse.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 1, 12, 0, 0));

      backing.Advance(25.Milliseconds());
      await Assert.That(coarse.RefreshCount).IsEqualTo(2L);
      await Assert.That(coarse.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 1, 12, 0, 0, 50));

      backing.Advance(150.Milliseconds());
      await Assert.That(coarse.RefreshCount).IsEqualTo(5L);
      await Assert.That(coarse.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 1, 12, 0, 0, 200));

      backing.JumpWallClock(5.Seconds());
      await Assert.That(coarse.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 1, 12, 0, 0, 200));

      var refreshed = coarse.RefreshNow();
      await Assert.That(refreshed).IsEqualTo(Instant.FromUtc(2026, 6, 1, 12, 0, 5, 200));
      await Assert.That(coarse.RefreshCount).IsEqualTo(6L);

      coarse.Dispose();
      coarse.Dispose();
      await Assert.That(coarse.IsDisposed).IsTrue();

      backing.Advance(500.Milliseconds());
      await Assert.That(coarse.RefreshCount).IsEqualTo(6L);
      await Assert.That(coarse.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 6, 1, 12, 0, 5, 200));
   }

   [Test]
   public async Task CoarseClockFrequencyFactoryAsyncDisposeSystemSingletonAndShieldingWorkCorrectly()
   {
      var backing = FakeClock.FromUtc(2026, 1, 1, 0, 0, 0);
      await using (var hz20 = CoarseClock.CreateWithFrequency(20, backing, backing))
      {
         await Assert.That(hz20.RefreshInterval).IsEqualTo(50.Milliseconds());
         backing.Advance(200.Milliseconds());
         await Assert.That(hz20.RefreshCount).IsEqualTo(5L);
         await Assert.That(hz20.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 1, 1, 0, 0, 0, 200));
      }

      var countBeforeAfterDispose = backing.GetCurrentInstant();
      backing.Advance(200.Milliseconds());
      await Assert.That(backing.GetCurrentInstant()).IsGreaterThan(countBeforeAfterDispose);

      var throwingBacking = new ThrowingTestClock();
      var timerDriver = FakeClock.FromUtc(2026, 1, 1, 0, 0, 0);
      using (var shielded = new CoarseClock(10.Milliseconds(), throwingBacking, timerDriver))
      {
         timerDriver.Advance(50.Milliseconds());
         await Assert.That(shielded.GetCurrentInstant()).IsEqualTo(Instant.UnixEpoch);
         await Assert.That(shielded.RefreshCount).IsEqualTo(1L);
      }

      await Assert.That(CoarseClock.Shared.GetCurrentInstant()).IsGreaterThan(Instant.FromUtc(2020, 1, 1));
      await Assert.That(CoarseClock.Shared.RefreshInterval).IsEqualTo(10.Milliseconds());

      await Assert.That(() => new CoarseClock(Duration.FromMicroseconds(500))).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new CoarseClock(Duration.FromDays(2))).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => CoarseClock.CreateWithFrequency(0)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => CoarseClock.CreateWithFrequency(1_001)).ThrowsExactly<ArgumentOutOfRangeException>();
   }

   [Test]
   public async Task DiOptionsAndBuilderSupportCoarseClockCustomInstancesFactoriesAndGenericTypes()
   {
      var fakeBacking = FakeClock.FromUtc(2026, 7, 1, 10, 0, 0);
      var coarseViaOptions = new ServiceCollection();
      coarseViaOptions.AddSingleton<TimeProvider>(fakeBacking);
      coarseViaOptions.AddBeskarTime(o => o.UseCoarseClockFrequency(50));

      CoarseClock resolvedFromOptions;

      await using (var sp = coarseViaOptions.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }))
      {
         var clock = sp.GetRequiredService<IClock>();
         resolvedFromOptions = sp.GetRequiredService<CoarseClock>();
         await Assert.That(ReferenceEquals(clock, resolvedFromOptions)).IsTrue();
         await Assert.That(resolvedFromOptions.RefreshInterval).IsEqualTo(20.Milliseconds());

         fakeBacking.Advance(60.Milliseconds());
         await Assert.That(clock.GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 7, 1, 10, 0, 0, 60));
         await Assert.That(resolvedFromOptions.IsDisposed).IsFalse();
      }

      await Assert.That(resolvedFromOptions.IsDisposed).IsTrue();

      var coarseAsTpServices = new ServiceCollection();
      coarseAsTpServices.AddBeskarTime().UseCoarseClock(25.Milliseconds(), alsoRegisterAsTimeProvider: true);

      await using (var sp = coarseAsTpServices.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }))
      {
         var clock = sp.GetRequiredService<IClock>();
         var tp = sp.GetRequiredService<TimeProvider>();
         var coarse = sp.GetRequiredService<CoarseClock>();
         await Assert.That(ReferenceEquals(clock, coarse)).IsTrue();
         await Assert.That(ReferenceEquals(tp, coarse)).IsTrue();
         await Assert.That(coarse.RefreshInterval).IsEqualTo(25.Milliseconds());
      }

      var genericClockServices = new ServiceCollection();
      genericClockServices.AddBeskarTime().UseClock<CustomFixedTestClock>();

      await using (var sp = genericClockServices.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }))
      {
         var clock = sp.GetRequiredService<IClock>();
         var zoned = sp.GetRequiredService<ZonedClock>();
         await Assert.That(clock.GetCurrentInstant()).IsEqualTo(CustomFixedTestClock.FixedInstant);
         await Assert.That(zoned.GetCurrentInstant()).IsEqualTo(CustomFixedTestClock.FixedInstant);
      }

      var factoryClockServices = new ServiceCollection();
      factoryClockServices.AddBeskarTime(o => o.UseClock(_ => new CustomFixedTestClock()));

      await using (var sp = factoryClockServices.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }))
      {
         await Assert.That(sp.GetRequiredService<IClock>().GetCurrentInstant()).IsEqualTo(CustomFixedTestClock.FixedInstant);
      }

      var builderFactoryServices = new ServiceCollection();
      var manual = FakeClock.FromUtc(2026, 11, 1, 9, 0, 0);
      builderFactoryServices.AddBeskarTime().UseClock(manual);

      await using (var sp = builderFactoryServices.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }))
      {
         await Assert.That(sp.GetRequiredService<IClock>().GetCurrentInstant()).IsEqualTo(Instant.FromUtc(2026, 11, 1, 9, 0, 0));
         await Assert.That(ReferenceEquals(sp.GetRequiredService<TimeProvider>(), manual)).IsTrue();
      }

      var builderFreqServices = new ServiceCollection();
      builderFreqServices.AddBeskarTime().UseCoarseClockFrequency(100);

      await using (var sp1 = builderFreqServices.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }))
      await using (var sp2 = builderFreqServices.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }))
      {
         var c1 = sp1.GetRequiredService<CoarseClock>();
         var c2 = sp2.GetRequiredService<CoarseClock>();
         await Assert.That(ReferenceEquals(c1, c2)).IsFalse();
         await Assert.That(c1.RefreshInterval).IsEqualTo(10.Milliseconds());
      }

      await Assert.That(() => new BeskarTimeOptions().UseCoarseClock(Duration.FromMicroseconds(100))).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new BeskarTimeOptions().UseCoarseClockFrequency(0)).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new ServiceCollection().AddBeskarTime().UseCoarseClock(Duration.FromDays(5))).ThrowsExactly<ArgumentOutOfRangeException>();
      await Assert.That(() => new ServiceCollection().AddBeskarTime().UseCoarseClockFrequency(2_000)).ThrowsExactly<ArgumentOutOfRangeException>();
   }
}
