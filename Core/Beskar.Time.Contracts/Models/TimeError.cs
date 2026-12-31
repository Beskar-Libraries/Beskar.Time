using Beskar.Time.Contracts.Enums;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Structured error value returned by non-throwing <c>Beskar.Time</c> operations.
/// </summary>
public readonly record struct TimeError(
   TimeErrorCode Code,
   string Message,
   string? Detail = null)
{
   /// <summary>Creates an out-of-range error.</summary>
   public static TimeError OutOfRange(string message, string? detail = null)
      => new(TimeErrorCode.OutOfRange, message, detail);

   /// <summary>Creates an overflow error.</summary>
   public static TimeError Overflow(string message, string? detail = null)
      => new(TimeErrorCode.Overflow, message, detail);

   /// <summary>Creates a division-by-zero error.</summary>
   public static TimeError DivisionByZero(string message, string? detail = null)
      => new(TimeErrorCode.DivisionByZero, message, detail);

   /// <summary>Creates an invalid-format error.</summary>
   public static TimeError InvalidFormat(string message, string? detail = null)
      => new(TimeErrorCode.InvalidFormat, message, detail);

   /// <summary>Creates an invalid-date error.</summary>
   public static TimeError InvalidDate(string message, string? detail = null)
      => new(TimeErrorCode.InvalidDate, message, detail);

   /// <summary>Creates an invalid-time error.</summary>
   public static TimeError InvalidTime(string message, string? detail = null)
      => new(TimeErrorCode.InvalidTime, message, detail);

   /// <summary>Creates an invalid-offset error.</summary>
   public static TimeError InvalidOffset(string message, string? detail = null)
      => new(TimeErrorCode.InvalidOffset, message, detail);

   /// <summary>Creates an invalid time zone error.</summary>
   public static TimeError InvalidTimeZone(string message, string? detail = null)
      => new(TimeErrorCode.InvalidTimeZone, message, detail);

   /// <summary>Creates a skipped-time error.</summary>
   public static TimeError SkippedTime(string message, string? detail = null)
      => new(TimeErrorCode.SkippedTime, message, detail);

   /// <summary>Creates an ambiguous-time error.</summary>
   public static TimeError AmbiguousTime(string message, string? detail = null)
      => new(TimeErrorCode.AmbiguousTime, message, detail);

   /// <summary>Creates an invalid-interval error.</summary>
   public static TimeError InvalidInterval(string message, string? detail = null)
      => new(TimeErrorCode.InvalidInterval, message, detail);

   /// <summary>Creates an invalid-period error.</summary>
   public static TimeError InvalidPeriod(string message, string? detail = null)
      => new(TimeErrorCode.InvalidPeriod, message, detail);

   /// <summary>Creates an invalid-recurrence error.</summary>
   public static TimeError InvalidRecurrence(string message, string? detail = null)
      => new(TimeErrorCode.InvalidRecurrence, message, detail);

   /// <summary>Creates an invalid Cron expression error.</summary>
   public static TimeError InvalidCronExpression(string message, string? detail = null)
      => new(TimeErrorCode.InvalidCronExpression, message, detail);

   /// <summary>Creates a zone-mismatch error.</summary>
   public static TimeError ZoneMismatch(string message, string? detail = null)
      => new(TimeErrorCode.ZoneMismatch, message, detail);

   /// <summary>Creates a general invalid-argument error.</summary>
   public static TimeError InvalidArgument(string message, string? detail = null)
      => new(TimeErrorCode.InvalidArgument, message, detail);

   /// <summary>Creates a clock-drift threshold exceeded error.</summary>
   public static TimeError ClockDriftExceeded(string message, string? detail = null)
      => new(TimeErrorCode.ClockDriftExceeded, message, detail);
}
