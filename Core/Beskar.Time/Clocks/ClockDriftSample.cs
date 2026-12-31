using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Clocks;

/// <summary>
/// Measurement returned by <see cref="ClockDriftMonitor"/> comparing wall-clock progression against monotonic elapsed time.
/// </summary>
public readonly record struct ClockDriftSample(
   Instant WallTimestampUtc,
   Duration WallElapsed,
   Duration MonotonicElapsed,
   Duration Drift,
   bool ExceededThreshold);
