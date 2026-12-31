using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Time.Contracts.Enums;

/// <summary>
/// Policy governing how skipped (gap) and ambiguous (overlap) local wall-clock times are resolved in a time zone.
/// </summary>
[FastEnum]
public enum TransitionResolveMode : byte
{
   /// <summary>Fail closed on both skipped and ambiguous local times.</summary>
   Strict = 0,

   /// <summary>Resolve ambiguous times to the earlier instant and skipped times to the start of the transition interval after the gap.</summary>
   Lenient = 1,

   /// <summary>Resolve ambiguous times to the earlier occurrence and fail on skipped times.</summary>
   ReturnEarlier = 2,

   /// <summary>Resolve ambiguous times to the later occurrence and fail on skipped times.</summary>
   ReturnLater = 3,

   /// <summary>Resolve ambiguous times to the earlier occurrence and shift skipped times forward by the gap duration.</summary>
   ShiftForward = 4,

   /// <summary>Resolve ambiguous times to the later occurrence and map skipped times to the instant immediately before the gap.</summary>
   ReturnEndOfIntervalBefore = 5
}
