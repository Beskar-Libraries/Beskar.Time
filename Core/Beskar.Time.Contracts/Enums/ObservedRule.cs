using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Time.Contracts.Enums;

/// <summary>
/// Rule governing how a holiday falling on a non-working weekend day is observed on a business day.
/// </summary>
[FastEnum]
public enum ObservedRule : byte
{
   /// <summary>No observed-day shift is applied.</summary>
   None = 0,

   /// <summary>Saturday holidays shift to Friday; Sunday holidays shift to Monday.</summary>
   NearestWeekday = 1,

   /// <summary>Both Saturday and Sunday holidays shift to the following Monday.</summary>
   NextMonday = 2,

   /// <summary>Both Saturday and Sunday holidays shift to the preceding Friday.</summary>
   PreviousFriday = 3
}
