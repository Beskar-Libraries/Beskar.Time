namespace Beskar.Time.Contracts.Calendar;

/// <summary>
/// Exact SI and ISO-8601 temporal unit constants shared across <c>Beskar.Time</c>.
/// </summary>
public static class TimeConstants
{
   /// <summary>Nanoseconds in one tick (100 ns).</summary>
   public const long NanosecondsPerTick = 100L;

   /// <summary>Nanoseconds in one microsecond.</summary>
   public const long NanosecondsPerMicrosecond = 1_000L;

   /// <summary>Nanoseconds in one millisecond.</summary>
   public const long NanosecondsPerMillisecond = 1_000_000L;

   /// <summary>Nanoseconds in one second.</summary>
   public const long NanosecondsPerSecond = 1_000_000_000L;

   /// <summary>Nanoseconds in one minute.</summary>
   public const long NanosecondsPerMinute = 60L * NanosecondsPerSecond;

   /// <summary>Nanoseconds in one hour.</summary>
   public const long NanosecondsPerHour = 60L * NanosecondsPerMinute;

   /// <summary>Nanoseconds in one standard 24-hour day.</summary>
   public const long NanosecondsPerDay = 24L * NanosecondsPerHour;

   /// <summary>Ticks (100 ns) in one millisecond.</summary>
   public const long TicksPerMillisecond = 10_000L;

   /// <summary>Ticks (100 ns) in one second.</summary>
   public const long TicksPerSecond = 10_000_000L;

   /// <summary>Ticks (100 ns) in one minute.</summary>
   public const long TicksPerMinute = 60L * TicksPerSecond;

   /// <summary>Ticks (100 ns) in one hour.</summary>
   public const long TicksPerHour = 60L * TicksPerMinute;

   /// <summary>Ticks (100 ns) in one standard 24-hour day.</summary>
   public const long TicksPerDay = 24L * TicksPerHour;

   /// <summary>Microseconds in one second.</summary>
   public const long MicrosecondsPerSecond = 1_000_000L;

   /// <summary>Microseconds in one standard 24-hour day.</summary>
   public const long MicrosecondsPerDay = 86_400_000_000L;

   /// <summary>Milliseconds in one second.</summary>
   public const long MillisecondsPerSecond = 1_000L;

   /// <summary>Milliseconds in one minute.</summary>
   public const long MillisecondsPerMinute = 60_000L;

   /// <summary>Milliseconds in one hour.</summary>
   public const long MillisecondsPerHour = 3_600_000L;

   /// <summary>Milliseconds in one standard 24-hour day.</summary>
   public const long MillisecondsPerDay = 86_400_000L;

   /// <summary>Seconds in one minute.</summary>
   public const int SecondsPerMinute = 60;

   /// <summary>Seconds in one hour.</summary>
   public const int SecondsPerHour = 3_600;

   /// <summary>Seconds in one standard 24-hour day.</summary>
   public const int SecondsPerDay = 86_400;

   /// <summary>Minutes in one hour.</summary>
   public const int MinutesPerHour = 60;

   /// <summary>Minutes in one standard 24-hour day.</summary>
   public const int MinutesPerDay = 1_440;

   /// <summary>Hours in one standard day.</summary>
   public const int HoursPerDay = 24;

   /// <summary>Days in one ISO week.</summary>
   public const int DaysPerWeek = 7;

   /// <summary>Minimum supported proleptic Gregorian year (0001).</summary>
   public const int MinYear = 1;

   /// <summary>Maximum supported proleptic Gregorian year (9999).</summary>
   public const int MaxYear = 9999;

   /// <summary>Day number of 0001-01-01.</summary>
   public const int MinDayNumber = 0;

   /// <summary>Day number of 9999-12-31.</summary>
   public const int MaxDayNumber = 3_652_058;

   /// <summary>Day number of 1970-01-01 relative to 0001-01-01.</summary>
   public const int UnixEpochDayNumber = 719_162;

   /// <summary>Minimum days since Unix epoch (0001-01-01).</summary>
   public const int MinUnixEpochDay = -UnixEpochDayNumber;

   /// <summary>Maximum days since Unix epoch (9999-12-31).</summary>
   public const int MaxUnixEpochDay = MaxDayNumber - UnixEpochDayNumber;

   /// <summary>Minimum UTC offset in seconds (-18:00:00).</summary>
   public const int MinOffsetSeconds = -18 * SecondsPerHour;

   /// <summary>Maximum UTC offset in seconds (+18:00:00).</summary>
   public const int MaxOffsetSeconds = 18 * SecondsPerHour;

   /// <summary>Unix epoch ticks relative to 0001-01-01T00:00:00Z (matching BCL DateTime ticks).</summary>
   public const long UnixEpochBclTicks = UnixEpochDayNumber * TicksPerDay;
}
