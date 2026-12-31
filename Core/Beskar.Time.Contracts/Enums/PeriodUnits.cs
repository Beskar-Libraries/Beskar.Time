using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Contracts.Enums;

/// <summary>
/// Bitmask of calendar and clock units used when computing or filtering a <see cref="Period"/>.
/// </summary>
[Flags]
public enum PeriodUnits : ushort
{
   /// <summary>No units selected.</summary>
   None = 0,

   /// <summary>Calendar years.</summary>
   Years = 1 << 0,

   /// <summary>Calendar months.</summary>
   Months = 1 << 1,

   /// <summary>Calendar weeks (7 days).</summary>
   Weeks = 1 << 2,

   /// <summary>Calendar days.</summary>
   Days = 1 << 3,

   /// <summary>Clock hours.</summary>
   Hours = 1 << 4,

   /// <summary>Clock minutes.</summary>
   Minutes = 1 << 5,

   /// <summary>Clock seconds.</summary>
   Seconds = 1 << 6,

   /// <summary>Clock milliseconds.</summary>
   Milliseconds = 1 << 7,

   /// <summary>Clock microseconds.</summary>
   Microseconds = 1 << 8,

   /// <summary>Clock nanoseconds.</summary>
   Nanoseconds = 1 << 9,

   /// <summary>Years, months, and days.</summary>
   YearMonthDay = Years | Months | Days,

   /// <summary>All date units (years, months, weeks, and days).</summary>
   AllDateUnits = Years | Months | Weeks | Days,

   /// <summary>All time units (hours through nanoseconds).</summary>
   AllTimeUnits = Hours | Minutes | Seconds | Milliseconds | Microseconds | Nanoseconds,

   /// <summary>All date and time units.</summary>
   AllUnits = AllDateUnits | AllTimeUnits
}
