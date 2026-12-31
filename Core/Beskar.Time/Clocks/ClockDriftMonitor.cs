using System.Globalization;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Observers;

namespace Beskar.Time.Clocks;

/// <summary>
/// Detects wall-clock jumps, NTP step adjustments, or VM clock stalls by comparing <see cref="IClock"/> progression against monotonic ticks.
/// </summary>
public sealed class ClockDriftMonitor
{
   private readonly Lock _sync = new();
   private readonly IClock _clock;
   private readonly TimeProvider _monotonicProvider;
   private readonly Duration _maxAllowedDrift;
   private readonly TimeObserverDispatcher _observerDispatcher;

   private Instant _anchorWall;
   private MonotonicTimestamp _anchorMonotonic;

   /// <summary>Initializes a new <see cref="ClockDriftMonitor"/> anchored at the current instant and monotonic tick.</summary>
   public ClockDriftMonitor(
      IClock clock,
      TimeProvider monotonicProvider,
      Duration maxAllowedDrift,
      TimeObserverDispatcher? observerDispatcher = null)
   {
      ArgumentNullException.ThrowIfNull(clock);
      ArgumentNullException.ThrowIfNull(monotonicProvider);

      if (!maxAllowedDrift.IsPositive)
      {
         throw new ArgumentOutOfRangeException(nameof(maxAllowedDrift), "Max allowed drift must be strictly positive.");
      }

      _clock = clock;
      _monotonicProvider = monotonicProvider;
      _maxAllowedDrift = maxAllowedDrift;
      _observerDispatcher = observerDispatcher ?? TimeObserverDispatcher.Empty;
      _anchorWall = clock.GetCurrentInstant();
      _anchorMonotonic = MonotonicTimestamp.FromTimeProvider(monotonicProvider);
   }

   /// <summary>Measures wall-clock drift since the last anchor, notifies observers on breach, and optionally re-anchors.</summary>
   public Result<ClockDriftSample, TimeError> CheckDrift(bool reanchor = false)
   {
      Instant nowWall;
      MonotonicTimestamp nowMono;
      Duration wallElapsed;
      Duration monoElapsed;

      lock (_sync)
      {
         nowWall = _clock.GetCurrentInstant();
         nowMono = MonotonicTimestamp.FromTimeProvider(_monotonicProvider);
         wallElapsed = nowWall - _anchorWall;
         monoElapsed = _anchorMonotonic.GetElapsedDuration(nowMono, _monotonicProvider);

         if (reanchor)
         {
            _anchorWall = nowWall;
            _anchorMonotonic = nowMono;
         }
      }

      var drift = wallElapsed - monoElapsed;
      var absDrift = drift.Abs();
      var exceeded = absDrift > _maxAllowedDrift;
      var sample = new ClockDriftSample(nowWall, wallElapsed, monoElapsed, drift, exceeded);

      if (exceeded)
      {
         var driftMs = (long)Math.Round(drift.TotalMilliseconds, MidpointRounding.AwayFromZero);
         var message = $"Wall clock drifted by {driftMs.ToString(CultureInfo.InvariantCulture)} ms (threshold {((long)_maxAllowedDrift.TotalMilliseconds).ToString(CultureInfo.InvariantCulture)} ms).";

         _observerDispatcher.DispatchFireAndForget(new TimeEvent(
            Operation: TimeOperationKind.ClockDriftCheck,
            Succeeded: false,
            TimestampUtc: nowWall,
            ErrorCode: TimeErrorCode.ClockDriftExceeded,
            ErrorMessage: message,
            DriftMilliseconds: driftMs));

         return new Result<ClockDriftSample, TimeError>(TimeError.ClockDriftExceeded(message));
      }

      return new Result<ClockDriftSample, TimeError>(sample);
   }

   /// <summary>Resets the drift comparison anchor to the current wall and monotonic readings.</summary>
   public void Reanchor()
   {
      lock (_sync)
      {
         _anchorWall = _clock.GetCurrentInstant();
         _anchorMonotonic = MonotonicTimestamp.FromTimeProvider(_monotonicProvider);
      }
   }
}
