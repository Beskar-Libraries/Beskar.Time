using System.Runtime.CompilerServices;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Clocks;

/// <summary>
/// Lock-free, timer-refreshed coarse clock caching UTC ticks in an atomic field and refreshing at a configurable cadence
/// so hot-path reads avoid OS clock syscalls (modeled after <c>Beskar.Cache</c>'s <c>CoarseCacheClock</c>).
/// Implements both <see cref="IClock"/> and BCL <see cref="TimeProvider"/>.
/// </summary>
public sealed class CoarseClock : TimeProvider, IClock, IDisposable, IAsyncDisposable
{
   /// <summary>Default refresh interval (10 milliseconds, or 100 updates per second).</summary>
   public static Duration DefaultRefreshInterval { get; } = Duration.FromMilliseconds(10);

   /// <summary>Minimum supported refresh interval (1 millisecond, or 1,000 updates per second).</summary>
   public static Duration MinRefreshInterval { get; } = Duration.FromMilliseconds(1);

   /// <summary>Maximum supported refresh interval (24 hours).</summary>
   public static Duration MaxRefreshInterval { get; } = Duration.FromHours(24);

   /// <summary>Shared process-wide coarse system clock refreshing every 10 milliseconds (100 Hz).</summary>
   public static CoarseClock Shared { get; } = new(DefaultRefreshInterval, SystemClock.Instance, TimeProvider.System, allowDispose: false);

   private readonly IClock _backingClock;
   private readonly TimeProvider _timerProvider;
   private readonly ITimer _timer;
   private readonly bool _allowDispose;

   private long _cachedUnixTicks;
   private long _refreshCount;
   private int _disposed;

   /// <summary>Gets the configured refresh cadence between background timer updates.</summary>
   public Duration RefreshInterval { get; }

   /// <summary>Gets the total number of refresh samples performed since construction.</summary>
   public long RefreshCount => Volatile.Read(ref _refreshCount);

   /// <summary>Gets whether this coarse clock has been disposed.</summary>
   public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

   /// <summary>Initializes a new <see cref="CoarseClock"/> refreshing on <paramref name="refreshInterval"/>.</summary>
   public CoarseClock(
      Duration refreshInterval,
      IClock? backingClock = null,
      TimeProvider? timerProvider = null)
      : this(refreshInterval, backingClock, timerProvider, allowDispose: true)
   {
   }

   private CoarseClock(
      Duration refreshInterval,
      IClock? backingClock,
      TimeProvider? timerProvider,
      bool allowDispose)
   {
      if (refreshInterval < MinRefreshInterval || refreshInterval > MaxRefreshInterval)
      {
         throw new ArgumentOutOfRangeException(
            nameof(refreshInterval),
            refreshInterval,
            "CoarseClock refresh interval must be between 1 millisecond and 24 hours.");
      }

      _backingClock = backingClock ?? SystemClock.Instance;
      _timerProvider = timerProvider ?? TimeProvider.System;
      _allowDispose = allowDispose;
      RefreshInterval = refreshInterval;

      RefreshSample();

      var period = refreshInterval.ToTimeSpan();
      var restoreFlow = false;

      if (!ExecutionContext.IsFlowSuppressed())
      {
         ExecutionContext.SuppressFlow();
         restoreFlow = true;
      }

      try
      {
         _timer = _timerProvider.CreateTimer(
            static state =>
            {
               if (state is CoarseClock clock)
               {
                  clock.OnTimerTick();
               }
            },
            this,
            period,
            period);
      }
      finally
      {
         if (restoreFlow)
         {
            ExecutionContext.RestoreFlow();
         }
      }
   }

   /// <summary>Creates a <see cref="CoarseClock"/> updating approximately <paramref name="updatesPerSecond"/> times per second (1 to 1,000 Hz).</summary>
   public static CoarseClock CreateWithFrequency(
      int updatesPerSecond,
      IClock? backingClock = null,
      TimeProvider? timerProvider = null)
   {
      if (updatesPerSecond < 1 || updatesPerSecond > 1_000)
      {
         throw new ArgumentOutOfRangeException(
            nameof(updatesPerSecond),
            updatesPerSecond,
            "CoarseClock frequency must be between 1 and 1,000 updates per second.");
      }

      var intervalTicks = Math.Max(TimeConstants.TicksPerMillisecond, TimeConstants.TicksPerSecond / updatesPerSecond);
      return new CoarseClock(Duration.FromTicks(intervalTicks), backingClock, timerProvider);
   }

   /// <summary>Gets the latest cached UTC 100-nanosecond Unix ticks via a single atomic read.</summary>
   public long CurrentUnixTimeTicks
   {
      [MethodImpl(MethodImplOptions.AggressiveInlining)]
      get => Volatile.Read(ref _cachedUnixTicks);
   }

   /// <summary>Gets the latest cached UTC Unix milliseconds via a single atomic read.</summary>
   public long CurrentUnixTimeMilliseconds
   {
      [MethodImpl(MethodImplOptions.AggressiveInlining)]
      get
      {
         var ticks = Volatile.Read(ref _cachedUnixTicks);
         return ticks >= 0
            ? ticks / TimeConstants.TicksPerMillisecond
            : IsoCalendarMath.FloorDivRem(ticks, TimeConstants.TicksPerMillisecond, out _);
      }
   }

   /// <inheritdoc />
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public Instant GetCurrentInstant()
      => Instant.FromUnixTimeTicks(Volatile.Read(ref _cachedUnixTicks));

   /// <inheritdoc />
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public override DateTimeOffset GetUtcNow()
      => new(Volatile.Read(ref _cachedUnixTicks) + TimeConstants.UnixEpochBclTicks, TimeSpan.Zero);

   /// <inheritdoc />
   public override long TimestampFrequency => _timerProvider.TimestampFrequency;

   /// <inheritdoc />
   public override long GetTimestamp() => _timerProvider.GetTimestamp();

   /// <summary>Immediately samples the backing clock and updates the cached timestamp.</summary>
   public Instant RefreshNow()
   {
      RefreshSample();
      return GetCurrentInstant();
   }

   /// <inheritdoc />
   public void Dispose()
   {
      if (!_allowDispose || Interlocked.Exchange(ref _disposed, 1) != 0)
      {
         return;
      }

      _timer.Dispose();
   }

   /// <inheritdoc />
   public ValueTask DisposeAsync()
   {
      if (!_allowDispose || Interlocked.Exchange(ref _disposed, 1) != 0)
      {
         return ValueTask.CompletedTask;
      }

      return _timer.DisposeAsync();
   }

   private void OnTimerTick()
   {
      if (Volatile.Read(ref _disposed) != 0)
      {
         return;
      }

      try
      {
         RefreshSample();
      }
      catch
      {
         // ignored
      }
   }

   private void RefreshSample()
   {
      var ticks = _backingClock.GetCurrentInstant().ToUnixTimeTicks();
      Volatile.Write(ref _cachedUnixTicks, ticks);
      Interlocked.Increment(ref _refreshCount);
   }
}
