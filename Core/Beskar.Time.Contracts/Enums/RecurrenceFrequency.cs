using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Time.Contracts.Enums;

/// <summary>
/// Recurrence cadence used by calendar-aware recurrence rules.
/// </summary>
[FastEnum]
public enum RecurrenceFrequency : byte
{
   /// <summary>Repeats every N minutes.</summary>
   Minutely = 0,

   /// <summary>Repeats every N hours.</summary>
   Hourly = 1,

   /// <summary>Repeats every N days.</summary>
   Daily = 2,

   /// <summary>Repeats every N weeks.</summary>
   Weekly = 3,

   /// <summary>Repeats every N months.</summary>
   Monthly = 4,

   /// <summary>Repeats every N years.</summary>
   Yearly = 5
}
