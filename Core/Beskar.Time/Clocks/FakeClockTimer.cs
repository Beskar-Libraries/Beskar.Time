namespace Beskar.Time.Clocks;

internal sealed class FakeClockTimer : ITimer
{
   private readonly FakeClock _owner;
   private readonly TimerCallback _callback;
   private readonly object? _state;

   private long _nextFireTicks;
   private long _periodTicks;
   private bool _disposed;

   public FakeClockTimer(FakeClock owner, TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
   {
      _owner = owner;
      _callback = callback;
      _state = state;
      Change(dueTime, period);
   }

   public bool IsDisposed => _disposed;

   public long NextFireTicks => _nextFireTicks;

   public bool Change(TimeSpan dueTime, TimeSpan period)
   {
      lock (_owner.SyncRoot)
      {
         if (_disposed)
         {
            return false;
         }

         _nextFireTicks = dueTime == Timeout.InfiniteTimeSpan
            ? long.MaxValue
            : checked(_owner.CurrentMonotonicTicksUnsafe + Math.Max(0L, dueTime.Ticks));

         _periodTicks = period == Timeout.InfiniteTimeSpan || period <= TimeSpan.Zero
            ? 0L
            : period.Ticks;

         return true;
      }
   }

   internal bool TryDequeueDueCallback(long nowMonotonicTicks, out TimerCallback? callback, out object? state)
   {
      if (_disposed || nowMonotonicTicks < _nextFireTicks)
      {
         callback = null;
         state = null;
         return false;
      }

      if (_periodTicks > 0)
      {
         _nextFireTicks = checked(_nextFireTicks + _periodTicks);
      }
      else
      {
         _nextFireTicks = long.MaxValue;
      }

      callback = _callback;
      state = _state;
      return true;
   }

   public void Dispose()
   {
      lock (_owner.SyncRoot)
      {
         if (_disposed)
         {
            return;
         }

         _disposed = true;
         _nextFireTicks = long.MaxValue;
         _owner.RemoveTimerUnsafe(this);
      }
   }

   public ValueTask DisposeAsync()
   {
      Dispose();
      return ValueTask.CompletedTask;
   }
}
