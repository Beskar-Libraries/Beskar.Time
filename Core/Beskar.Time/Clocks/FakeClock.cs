using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Clocks;

/// <summary>
/// Thread-safe, deterministic manual clock implementing both <see cref="IClock"/> and BCL <see cref="TimeProvider"/>
/// with independent monotonic timestamp progression for testing drift, expiry, and scheduling.
/// </summary>
public sealed class FakeClock : TimeProvider, IClock
{
   private readonly Lock _sync = new();
   private readonly List<FakeClockTimer> _timers = [];
   private Instant _currentInstant;
   private long _monotonicTicks;
   private Duration _autoAdvance;
   private TimeZoneInfo _localTimeZone;

   internal Lock SyncRoot => _sync;

   internal long CurrentMonotonicTicksUnsafe => _monotonicTicks;

   /// <summary>Initializes a <see cref="FakeClock"/> positioned at <paramref name="initialInstant"/>.</summary>
   public FakeClock(Instant initialInstant, Duration autoAdvance = default, TimeZoneInfo? localTimeZone = null)
   {
      _currentInstant = initialInstant;
      _monotonicTicks = 0L;
      _autoAdvance = autoAdvance;
      _localTimeZone = localTimeZone ?? TimeZoneInfo.Utc;
   }

   /// <summary>Creates a <see cref="FakeClock"/> initialized to a UTC calendar date and time.</summary>
   public static FakeClock FromUtc(
      int year,
      int month,
      int day,
      int hour = 0,
      int minute = 0,
      int second = 0)
      => new(Instant.FromUtc(year, month, day, hour, minute, second));

   /// <inheritdoc />
   public override long TimestampFrequency => TimeConstants.TicksPerSecond;

   /// <inheritdoc />
   public override TimeZoneInfo LocalTimeZone => Volatile.Read(ref _localTimeZone);

   /// <summary>Gets or sets the automatic duration added after each <see cref="GetCurrentInstant"/> read.</summary>
   public Duration AutoAdvance
   {
      get
      {
         lock (_sync)
         {
            return _autoAdvance;
         }
      }
      set
      {
         lock (_sync)
         {
            _autoAdvance = value;
         }
      }
   }

   /// <inheritdoc />
   public Instant GetCurrentInstant()
   {
      lock (_sync)
      {
         var value = _currentInstant;

         if (!_autoAdvance.IsZero)
         {
            var nextInstant = _currentInstant.Plus(_autoAdvance);

            if (_autoAdvance.IsPositive)
            {
               _monotonicTicks = checked(_monotonicTicks + _autoAdvance.TotalTicks);
            }

            _currentInstant = nextInstant;
         }

         return value;
      }
   }

   /// <inheritdoc />
   public override DateTimeOffset GetUtcNow() => GetCurrentInstant().ToDateTimeOffset();

   /// <inheritdoc />
   public override long GetTimestamp()
   {
      lock (_sync)
      {
         return _monotonicTicks;
      }
   }

   /// <inheritdoc />
   public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
   {
      ArgumentNullException.ThrowIfNull(callback);

      lock (_sync)
      {
         var timer = new FakeClockTimer(this, callback, state, dueTime, period);
         _timers.Add(timer);
         return timer;
      }
   }

   /// <summary>Advances both wall-clock time and monotonic ticks by <paramref name="duration"/>, firing any due timers deterministically.</summary>
   public void Advance(Duration duration)
   {
      long targetMonotonicTicks;

      lock (_sync)
      {
         var nextInstant = _currentInstant.Plus(duration);

         if (duration.IsPositive)
         {
            _monotonicTicks = checked(_monotonicTicks + duration.TotalTicks);
         }

         _currentInstant = nextInstant;
         targetMonotonicTicks = _monotonicTicks;
      }

      if (duration.IsPositive)
      {
         FireDueTimers(targetMonotonicTicks);
      }
   }

   /// <summary>Advances only the wall-clock instant without moving monotonic ticks (simulates NTP clock jump or drift).</summary>
   public void JumpWallClock(Duration delta)
   {
      lock (_sync)
      {
         _currentInstant = _currentInstant.Plus(delta);
      }
   }

   /// <summary>Advances only the monotonic timestamp without changing wall-clock time, firing any due timers deterministically.</summary>
   public void AdvanceMonotonic(Duration duration)
   {
      if (duration.IsNegative)
      {
         throw new ArgumentOutOfRangeException(nameof(duration), "Monotonic time cannot move backward.");
      }

      long targetMonotonicTicks;

      lock (_sync)
      {
         _monotonicTicks = checked(_monotonicTicks + duration.TotalTicks);
         targetMonotonicTicks = _monotonicTicks;
      }

      if (duration.IsPositive)
      {
         FireDueTimers(targetMonotonicTicks);
      }
   }

   internal void RemoveTimerUnsafe(FakeClockTimer timer) => _timers.Remove(timer);

   private void FireDueTimers(long targetMonotonicTicks)
   {
      while (true)
      {
         TimerCallback? callback = null;
         object? state = null;

         lock (_sync)
         {
            FakeClockTimer? earliest = null;

            for (var i = 0; i < _timers.Count; i++)
            {
               var candidate = _timers[i];

               if (!candidate.IsDisposed
                   && candidate.NextFireTicks <= targetMonotonicTicks
                   && (earliest is null || candidate.NextFireTicks < earliest.NextFireTicks))
               {
                  earliest = candidate;
               }
            }

            if (earliest is null || !earliest.TryDequeueDueCallback(targetMonotonicTicks, out callback, out state))
            {
               break;
            }
         }

         callback?.Invoke(state);
      }
   }

   /// <summary>Advances clock by <paramref name="seconds"/>.</summary>
   public void AdvanceSeconds(long seconds) => Advance(Duration.FromSeconds(seconds));

   /// <summary>Advances clock by <paramref name="minutes"/>.</summary>
   public void AdvanceMinutes(long minutes) => Advance(Duration.FromMinutes(minutes));

   /// <summary>Advances clock by <paramref name="hours"/>.</summary>
   public void AdvanceHours(long hours) => Advance(Duration.FromHours(hours));

   /// <summary>Advances clock by <paramref name="days"/> standard 24-hour days.</summary>
   public void AdvanceDays(int days) => Advance(Duration.FromDays(days));

   /// <summary>Resets the wall-clock instant to <paramref name="instant"/>.</summary>
   public void Reset(Instant instant)
   {
      lock (_sync)
      {
         _currentInstant = instant;
      }
   }

   /// <summary>Sets the <see cref="LocalTimeZone"/> reported through <see cref="TimeProvider"/>.</summary>
   public void SetLocalTimeZone(TimeZoneInfo timeZone)
   {
      ArgumentNullException.ThrowIfNull(timeZone);

      lock (_sync)
      {
         Volatile.Write(ref _localTimeZone, timeZone);
      }
   }
}
