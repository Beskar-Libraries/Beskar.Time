using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Time.Contracts.Enums;

/// <summary>
/// ISO-8601 calendar month numbering from January (1) through December (12).
/// </summary>
[FastEnum]
public enum IsoMonth : byte
{
   /// <summary>No month specified.</summary>
   None = 0,

   /// <summary>January (month 1).</summary>
   January = 1,

   /// <summary>February (month 2).</summary>
   February = 2,

   /// <summary>March (month 3).</summary>
   March = 3,

   /// <summary>April (month 4).</summary>
   April = 4,

   /// <summary>May (month 5).</summary>
   May = 5,

   /// <summary>June (month 6).</summary>
   June = 6,

   /// <summary>July (month 7).</summary>
   July = 7,

   /// <summary>August (month 8).</summary>
   August = 8,

   /// <summary>September (month 9).</summary>
   September = 9,

   /// <summary>October (month 10).</summary>
   October = 10,

   /// <summary>November (month 11).</summary>
   November = 11,

   /// <summary>December (month 12).</summary>
   December = 12
}
