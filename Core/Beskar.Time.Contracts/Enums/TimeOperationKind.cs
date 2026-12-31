using Beskar.Memory.Code.EnumGenerator.Attributes;
using Beskar.Time.Contracts.Interfaces;

namespace Beskar.Time.Contracts.Enums;

/// <summary>
/// Categorized temporal operations reported to <see cref="ITimeObserver"/> implementations.
/// </summary>
[FastEnum]
public enum TimeOperationKind : byte
{
   /// <summary>A time zone lookup against an <see cref="ITimeZoneProvider"/>.</summary>
   ZoneLookup = 0,

   /// <summary>Resolution of a local wall-clock date and time in a time zone.</summary>
   LocalMappingResolution = 1,

   /// <summary>Evaluation of a Cron schedule occurrence.</summary>
   CronEvaluation = 2,

   /// <summary>Evaluation of a calendar recurrence rule.</summary>
   RecurrenceEvaluation = 3,

   /// <summary>Business day or SLA working-hours calculation.</summary>
   BusinessDayCalculation = 4,

   /// <summary>Comparison of wall-clock progression against monotonic elapsed time.</summary>
   ClockDriftCheck = 5,

   /// <summary>Resolution of a client time zone header during an HTTP request.</summary>
   RequestTimeZoneResolution = 6
}
