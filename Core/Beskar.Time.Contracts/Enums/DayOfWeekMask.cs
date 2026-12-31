namespace Beskar.Time.Contracts.Enums;

/// <summary>
/// Bitmask representing a subset of ISO-8601 days of the week.
/// </summary>
[Flags]
public enum DayOfWeekMask : byte
{
   /// <summary>No days selected.</summary>
   None = 0,

   /// <summary>Monday bit.</summary>
   Monday = 1 << 0,

   /// <summary>Tuesday bit.</summary>
   Tuesday = 1 << 1,

   /// <summary>Wednesday bit.</summary>
   Wednesday = 1 << 2,

   /// <summary>Thursday bit.</summary>
   Thursday = 1 << 3,

   /// <summary>Friday bit.</summary>
   Friday = 1 << 4,

   /// <summary>Saturday bit.</summary>
   Saturday = 1 << 5,

   /// <summary>Sunday bit.</summary>
   Sunday = 1 << 6,

   /// <summary>Standard Monday through Friday working week.</summary>
   Weekdays = Monday | Tuesday | Wednesday | Thursday | Friday,

   /// <summary>Standard Saturday and Sunday weekend.</summary>
   Weekend = Saturday | Sunday,

   /// <summary>All seven days of the week.</summary>
   All = Weekdays | Weekend
}
