using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Time.Contracts.Enums;

/// <summary>
/// Classification of how a wall-clock local date and time maps into a time zone.
/// </summary>
[FastEnum]
public enum LocalMappingKind : byte
{
   /// <summary>The local time maps to exactly one instant in the time zone.</summary>
   Unambiguous = 0,

   /// <summary>The local time occurs twice due to a backward clock transition (fall-back).</summary>
   Ambiguous = 1,

   /// <summary>The local time does not exist due to a forward clock transition (spring-forward gap).</summary>
   Skipped = 2
}
