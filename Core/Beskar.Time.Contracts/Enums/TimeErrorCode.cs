using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Time.Contracts.Enums;

/// <summary>
/// Categorized error codes returned by non-throwing <c>Beskar.Time</c> operations.
/// </summary>
[FastEnum]
public enum TimeErrorCode : byte
{
   /// <summary>No error occurred.</summary>
   None = 0,

   /// <summary>A date, time, instant, or numeric argument fell outside supported bounds.</summary>
   OutOfRange = 1,

   /// <summary>A temporal arithmetic operation overflowed supported bounds.</summary>
   Overflow = 2,

   /// <summary>A duration division or bucketing operation received a zero divisor.</summary>
   DivisionByZero = 3,

   /// <summary>Text or UTF-8 input could not be parsed in the expected temporal format.</summary>
   InvalidFormat = 4,

   /// <summary>Year, month, or day components did not form a valid ISO-8601 calendar date.</summary>
   InvalidDate = 5,

   /// <summary>Hour, minute, second, or sub-second components did not form a valid clock time.</summary>
   InvalidTime = 6,

   /// <summary>The UTC offset fell outside the valid range of -18:00:00 to +18:00:00.</summary>
   InvalidOffset = 7,

   /// <summary>The requested time zone identifier was malformed or not found in the active provider.</summary>
   InvalidTimeZone = 8,

   /// <summary>A local date and time fell inside a spring-forward daylight saving gap.</summary>
   SkippedTime = 9,

   /// <summary>A local date and time occurred twice during a fall-back daylight saving overlap.</summary>
   AmbiguousTime = 10,

   /// <summary>An interval start was strictly greater than its end or required bounded endpoints.</summary>
   InvalidInterval = 11,

   /// <summary>A calendar period specification or ISO-8601 period string was malformed.</summary>
   InvalidPeriod = 12,

   /// <summary>A recurrence rule configuration was invalid or yielded no further occurrences.</summary>
   InvalidRecurrence = 13,

   /// <summary>A Cron expression syntax or field range was invalid.</summary>
   InvalidCronExpression = 14,

   /// <summary>An operation required matching time zones or an offset consistent with the target zone.</summary>
   ZoneMismatch = 15,

   /// <summary>A general argument failed validation.</summary>
   InvalidArgument = 16,

   /// <summary>Observed wall-clock progression diverged from monotonic elapsed time beyond threshold.</summary>
   ClockDriftExceeded = 17
}
