using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Blittable 8-byte high-resolution monotonic timestamp immune to wall-clock NTP adjustments and DST transitions.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct MonotonicTimestamp : IComparable<MonotonicTimestamp>
{
   /// <summary>Gets the raw monotonic tick value from <see cref="Stopwatch"/> or <see cref="TimeProvider"/>.</summary>
   public long RawTimestamp { get; }

   /// <summary>Initializes a <see cref="MonotonicTimestamp"/> from a raw monotonic tick value.</summary>
   public MonotonicTimestamp(long rawTimestamp)
   {
      RawTimestamp = rawTimestamp;
   }

   /// <summary>Captures the current monotonic timestamp using <see cref="Stopwatch.GetTimestamp"/>.</summary>
   public static MonotonicTimestamp Now() => new(Stopwatch.GetTimestamp());

   /// <summary>Captures the current monotonic timestamp from <paramref name="timeProvider"/>.</summary>
   public static MonotonicTimestamp FromTimeProvider(TimeProvider timeProvider)
   {
      ArgumentNullException.ThrowIfNull(timeProvider);
      return new MonotonicTimestamp(timeProvider.GetTimestamp());
   }

   /// <summary>Computes the elapsed <see cref="Duration"/> from this timestamp to <paramref name="end"/> using <paramref name="timeProvider"/>.</summary>
   public Duration GetElapsedDuration(MonotonicTimestamp end, TimeProvider? timeProvider = null)
   {
      var elapsed = (timeProvider ?? TimeProvider.System).GetElapsedTime(RawTimestamp, end.RawTimestamp);
      return Duration.FromTimeSpan(elapsed);
   }

   /// <summary>Computes the elapsed <see cref="Duration"/> from this timestamp until now using <paramref name="timeProvider"/>.</summary>
   public Duration GetElapsedDuration(TimeProvider? timeProvider = null)
   {
      var provider = timeProvider ?? TimeProvider.System;
      var elapsed = provider.GetElapsedTime(RawTimestamp, provider.GetTimestamp());
      return Duration.FromTimeSpan(elapsed);
   }

   /// <inheritdoc />
   public int CompareTo(MonotonicTimestamp other) => RawTimestamp.CompareTo(other.RawTimestamp);

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> precedes <paramref name="right"/>.</summary>
   public static bool operator <(MonotonicTimestamp left, MonotonicTimestamp right) => left.RawTimestamp < right.RawTimestamp;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> precedes or equals <paramref name="right"/>.</summary>
   public static bool operator <=(MonotonicTimestamp left, MonotonicTimestamp right) => left.RawTimestamp <= right.RawTimestamp;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> follows <paramref name="right"/>.</summary>
   public static bool operator >(MonotonicTimestamp left, MonotonicTimestamp right) => left.RawTimestamp > right.RawTimestamp;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> follows or equals <paramref name="right"/>.</summary>
   public static bool operator >=(MonotonicTimestamp left, MonotonicTimestamp right) => left.RawTimestamp >= right.RawTimestamp;
}
