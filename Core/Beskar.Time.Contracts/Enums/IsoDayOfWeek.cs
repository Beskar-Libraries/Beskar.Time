using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Time.Contracts.Enums;

/// <summary>
/// ISO-8601 day of week numbering where Monday is 1 and Sunday is 7.
/// </summary>
[FastEnum]
public enum IsoDayOfWeek : byte
{
   /// <summary>No day of week specified.</summary>
   None = 0,

   /// <summary>Monday (ISO day 1).</summary>
   Monday = 1,

   /// <summary>Tuesday (ISO day 2).</summary>
   Tuesday = 2,

   /// <summary>Wednesday (ISO day 3).</summary>
   Wednesday = 3,

   /// <summary>Thursday (ISO day 4).</summary>
   Thursday = 4,

   /// <summary>Friday (ISO day 5).</summary>
   Friday = 5,

   /// <summary>Saturday (ISO day 6).</summary>
   Saturday = 6,

   /// <summary>Sunday (ISO day 7).</summary>
   Sunday = 7
}
