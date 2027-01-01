using System.Globalization;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Exceptions;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Result of mapping a wall-clock <see cref="LocalDateTime"/> into a <see cref="DateTimeZone"/>,
/// exposing exact unambiguous, ambiguous (overlap), or skipped (gap) transition details.
/// </summary>
public sealed class ZoneLocalMapping
{
   /// <summary>Gets the target time zone.</summary>
   public DateTimeZone Zone { get; }

   /// <summary>Gets the input local date and time.</summary>
   public LocalDateTime LocalDateTime { get; }

   /// <summary>Gets the number of valid UTC instants matching <see cref="LocalDateTime"/> (0 = skipped, 1 = unambiguous, 2 = ambiguous).</summary>
   public int Count { get; }

   /// <summary>Gets the classification of this mapping.</summary>
   public LocalMappingKind Kind { get; }

   /// <summary>Gets the earlier <see cref="ZoneInterval"/> (the unique interval for unambiguous mappings, or interval before gap/overlap).</summary>
   public ZoneInterval EarlierInterval { get; }

   /// <summary>Gets the later <see cref="ZoneInterval"/> (the unique interval for unambiguous mappings, or interval after gap/overlap).</summary>
   public ZoneInterval LaterInterval { get; }

   private ZoneLocalMapping(
      DateTimeZone zone,
      LocalDateTime localDateTime,
      int count,
      LocalMappingKind kind,
      ZoneInterval earlierInterval,
      ZoneInterval laterInterval)
   {
      Zone = zone;
      LocalDateTime = localDateTime;
      Count = count;
      Kind = kind;
      EarlierInterval = earlierInterval;
      LaterInterval = laterInterval;
   }

   internal static ZoneLocalMapping Unambiguous(DateTimeZone zone, LocalDateTime localDateTime, ZoneInterval interval)
      => new(zone, localDateTime, 1, LocalMappingKind.Unambiguous, interval, interval);

   internal static ZoneLocalMapping Ambiguous(DateTimeZone zone, LocalDateTime localDateTime, ZoneInterval earlier, ZoneInterval later)
      => new(zone, localDateTime, 2, LocalMappingKind.Ambiguous, earlier, later);

   internal static ZoneLocalMapping Skipped(DateTimeZone zone, LocalDateTime localDateTime, ZoneInterval before, ZoneInterval after)
      => new(zone, localDateTime, 0, LocalMappingKind.Skipped, before, after);

   /// <summary>Returns the single unambiguous <see cref="ZonedDateTime"/>, throwing <see cref="SkippedTimeException"/> or <see cref="AmbiguousTimeException"/> otherwise.</summary>
   public ZonedDateTime Single()
   {
      if (Count == 1)
      {
         return CreateValidatedZoned(LocalDateTime.WithOffset(EarlierInterval.WallOffset));
      }

      if (Count == 0)
      {
         throw new SkippedTimeException(LocalDateTime, Zone, EarlierInterval, LaterInterval);
      }

      throw new AmbiguousTimeException(LocalDateTime, Zone, First(), Last());
   }

   /// <summary>Returns the earlier matching <see cref="ZonedDateTime"/> for unambiguous or ambiguous mappings; throws on skipped times.</summary>
   public ZonedDateTime First()
   {
      if (Count == 0)
      {
         throw new SkippedTimeException(LocalDateTime, Zone, EarlierInterval, LaterInterval);
      }

      return CreateValidatedZoned(LocalDateTime.WithOffset(EarlierInterval.WallOffset));
   }

   /// <summary>Returns the later matching <see cref="ZonedDateTime"/> for unambiguous or ambiguous mappings; throws on skipped times.</summary>
   public ZonedDateTime Last()
   {
      if (Count == 0)
      {
         throw new SkippedTimeException(LocalDateTime, Zone, EarlierInterval, LaterInterval);
      }

      return CreateValidatedZoned(LocalDateTime.WithOffset(LaterInterval.WallOffset));
   }

   /// <summary>Resolves this mapping according to <paramref name="mode"/>, throwing when the mode rejects skipped or ambiguous times.</summary>
   public ZonedDateTime Resolve(TransitionResolveMode mode)
   {
      if (Count == 1)
      {
         return CreateValidatedZoned(LocalDateTime.WithOffset(EarlierInterval.WallOffset));
      }

      if (Count == 2)
      {
         return mode switch
         {
            TransitionResolveMode.Strict => throw new AmbiguousTimeException(LocalDateTime, Zone, First(), Last()),
            TransitionResolveMode.Lenient or TransitionResolveMode.ReturnEarlier or TransitionResolveMode.ShiftForward => First(),
            TransitionResolveMode.ReturnLater or TransitionResolveMode.ReturnEndOfIntervalBefore => Last(),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown TransitionResolveMode.")
         };
      }

      return mode switch
      {
         TransitionResolveMode.Strict or TransitionResolveMode.ReturnEarlier or TransitionResolveMode.ReturnLater
            => throw new SkippedTimeException(LocalDateTime, Zone, EarlierInterval, LaterInterval),
         TransitionResolveMode.Lenient => ResolveStartOfIntervalAfter(),
         TransitionResolveMode.ShiftForward => ResolveShiftedForward(),
         TransitionResolveMode.ReturnEndOfIntervalBefore => ResolveEndOfIntervalBefore(),
         _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown TransitionResolveMode.")
      };
   }

   /// <summary>Attempts to resolve this mapping according to <paramref name="mode"/> without throwing.</summary>
   public Result<ZonedDateTime, TimeError> TryResolve(TransitionResolveMode mode)
   {
      if (Count == 1)
      {
         return TryCreateValidatedZoned(LocalDateTime.WithOffset(EarlierInterval.WallOffset));
      }

      if (Count == 2)
      {
         return mode switch
         {
            TransitionResolveMode.Strict => new Result<ZonedDateTime, TimeError>(TimeError.AmbiguousTime(
               $"Local time '{LocalDateTime.ToString("G", CultureInfo.InvariantCulture)}' is ambiguous in zone '{Zone.Id}'.",
               Zone.Id)),
            TransitionResolveMode.Lenient or TransitionResolveMode.ReturnEarlier or TransitionResolveMode.ShiftForward
               => TryCreateValidatedZoned(LocalDateTime.WithOffset(EarlierInterval.WallOffset)),
            TransitionResolveMode.ReturnLater or TransitionResolveMode.ReturnEndOfIntervalBefore
               => TryCreateValidatedZoned(LocalDateTime.WithOffset(LaterInterval.WallOffset)),
            _ => new Result<ZonedDateTime, TimeError>(TimeError.InvalidArgument("Unknown TransitionResolveMode."))
         };
      }

      return mode switch
      {
         TransitionResolveMode.Strict or TransitionResolveMode.ReturnEarlier or TransitionResolveMode.ReturnLater
            => new Result<ZonedDateTime, TimeError>(TimeError.SkippedTime(
               $"Local time '{LocalDateTime.ToString("G", CultureInfo.InvariantCulture)}' does not exist in zone '{Zone.Id}'.",
               Zone.Id)),
         TransitionResolveMode.Lenient => TryResolveStartOfIntervalAfter(),
         TransitionResolveMode.ShiftForward => TryResolveShiftedForward(),
         TransitionResolveMode.ReturnEndOfIntervalBefore => TryResolveEndOfIntervalBefore(),
         _ => new Result<ZonedDateTime, TimeError>(TimeError.InvalidArgument("Unknown TransitionResolveMode."))
      };
   }

   private ZonedDateTime CreateValidatedZoned(OffsetDateTime offsetDateTime)
   {
      _ = offsetDateTime.ToInstant();
      return new ZonedDateTime(offsetDateTime, Zone);
   }

   private Result<ZonedDateTime, TimeError> TryCreateValidatedZoned(OffsetDateTime offsetDateTime)
   {
      var instantResult = offsetDateTime.TryToInstant();

      if (instantResult.Failed)
      {
         return new Result<ZonedDateTime, TimeError>(instantResult.Error);
      }

      return new Result<ZonedDateTime, TimeError>(new ZonedDateTime(offsetDateTime, Zone));
   }

   private ZonedDateTime ResolveStartOfIntervalAfter()
   {
      var result = TryResolveStartOfIntervalAfter();

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new OverflowException(result.Error.Message);
   }

   private Result<ZonedDateTime, TimeError> TryResolveStartOfIntervalAfter()
   {
      if (LaterInterval.Start.HasValue)
      {
         return LaterInterval.Start.Value.TryInZone(Zone);
      }

      return TryCreateValidatedZoned(LocalDateTime.WithOffset(LaterInterval.WallOffset));
   }

   private ZonedDateTime ResolveShiftedForward()
   {
      var result = TryResolveShiftedForward();

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new OverflowException(result.Error.Message);
   }

   private Result<ZonedDateTime, TimeError> TryResolveShiftedForward()
   {
      var instantResult = LocalDateTime.WithOffset(EarlierInterval.WallOffset).TryToInstant();

      if (instantResult.Failed)
      {
         return new Result<ZonedDateTime, TimeError>(instantResult.Error);
      }

      return instantResult.Success.TryInZone(Zone);
   }

   private ZonedDateTime ResolveEndOfIntervalBefore()
   {
      var result = TryResolveEndOfIntervalBefore();

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new OverflowException(result.Error.Message);
   }

   private Result<ZonedDateTime, TimeError> TryResolveEndOfIntervalBefore()
   {
      if (EarlierInterval.End.HasValue)
      {
         var beforeResult = EarlierInterval.End.Value.TryMinus(Duration.Epsilon);

         if (beforeResult.Failed)
         {
            return new Result<ZonedDateTime, TimeError>(beforeResult.Error);
         }

         return beforeResult.Success.TryInZone(Zone);
      }

      return TryCreateValidatedZoned(LocalDateTime.WithOffset(EarlierInterval.WallOffset));
   }
}
