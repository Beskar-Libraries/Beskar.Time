using Beskar.Time.Contracts.Enums;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Abstraction representing a geographic or fixed-offset time zone that maps between UTC <see cref="Instant"/> values and local wall-clock times.
/// </summary>
public abstract class DateTimeZone : IEquatable<DateTimeZone>
{
   /// <summary>Singleton UTC time zone (<c>UTC</c>, offset <c>+00:00</c>).</summary>
   public static DateTimeZone Utc => UtcDateTimeZone.Instance;

   /// <summary>Gets the canonical string identifier of this time zone.</summary>
   public string Id { get; }

   /// <summary>Gets the validated <see cref="TimeZoneId"/> of this time zone.</summary>
   public TimeZoneId TimeZoneId { get; }

   /// <summary>Gets whether this time zone has a single unchanging offset across all time.</summary>
   public bool IsFixed { get; }

   /// <summary>Gets the minimum UTC offset ever observed by this time zone.</summary>
   public UtcOffset MinOffset { get; }

   /// <summary>Gets the maximum UTC offset ever observed by this time zone.</summary>
   public UtcOffset MaxOffset { get; }

   /// <summary>Initializes a new <see cref="DateTimeZone"/>.</summary>
   protected DateTimeZone(string id, bool isFixed, UtcOffset minOffset, UtcOffset maxOffset)
   {
      TimeZoneId = new TimeZoneId(id);
      Id = TimeZoneId.Value;
      IsFixed = isFixed;

      if (minOffset > maxOffset)
      {
         throw new ArgumentException("MinOffset must not be greater than MaxOffset.", nameof(minOffset));
      }

      MinOffset = minOffset;
      MaxOffset = maxOffset;
   }

   /// <summary>Returns a fixed-offset <see cref="DateTimeZone"/> for <paramref name="offset"/> (returning <see cref="Utc"/> for zero).</summary>
   public static DateTimeZone ForOffset(UtcOffset offset)
      => offset.TotalSeconds == 0 ? Utc : FixedDateTimeZone.CreateOrCached(offset);

   /// <summary>Returns the <see cref="ZoneInterval"/> covering <paramref name="instant"/>.</summary>
   public abstract ZoneInterval GetZoneInterval(Instant instant);

   /// <summary>Returns the active <see cref="UtcOffset"/> at <paramref name="instant"/>.</summary>
   public virtual UtcOffset GetUtcOffset(Instant instant) => GetZoneInterval(instant).WallOffset;

   /// <summary>Maps a wall-clock <see cref="LocalDateTime"/> into this zone, classifying unambiguous, ambiguous, or skipped times.</summary>
   public virtual ZoneLocalMapping MapLocal(LocalDateTime localDateTime)
   {
      if (IsFixed)
      {
         var fixedInterval = GetZoneInterval(Instant.UnixEpoch);
         return ZoneLocalMapping.Unambiguous(this, localDateTime, fixedInterval);
      }

      var localAsUtc = localDateTime.WithOffset(UtcOffset.Zero).ToInstant();
      var earliestBound = SubtractOffsetClamped(localAsUtc, MaxOffset);
      var latestBound = SubtractOffsetClamped(localAsUtc, MinOffset);

      ZoneInterval? match1 = null;
      ZoneInterval? match2 = null;
      ZoneInterval? skippedBefore = null;
      ZoneInterval? skippedAfter = null;

      var current = GetZoneInterval(earliestBound);

      while (true)
      {
         var candidate = localDateTime.WithOffset(current.WallOffset).TryToInstant();

         if (candidate.HasValue && current.Contains(candidate.Success))
         {
            if (match1 is null)
            {
               match1 = current;
            }
            else if (!match1.Equals(current))
            {
               match2 = current;
            }
         }

         if (!current.End.HasValue || current.End.Value > latestBound)
         {
            break;
         }

         var next = GetZoneInterval(current.End.Value);

         if (next.Equals(current) || (next.End.HasValue && next.End.Value <= current.End.Value))
         {
            break;
         }

         if (match1 is null
             && current.End.HasValue
             && next.Start.HasValue
             && localDateTime >= current.IsoLocalEnd
             && localDateTime < next.IsoLocalStart)
         {
            skippedBefore = current;
            skippedAfter = next;
         }

         current = next;
      }

      if (match1 is not null && match2 is not null)
      {
         return ZoneLocalMapping.Ambiguous(this, localDateTime, match1, match2);
      }

      if (match1 is not null)
      {
         return ZoneLocalMapping.Unambiguous(this, localDateTime, match1);
      }

      if (skippedBefore is not null && skippedAfter is not null)
      {
         return ZoneLocalMapping.Skipped(this, localDateTime, skippedBefore, skippedAfter);
      }

      var fallback = GetZoneInterval(localAsUtc);
      return ZoneLocalMapping.Unambiguous(this, localDateTime, fallback);
   }

   /// <summary>Resolves <paramref name="localDateTime"/> strictly, throwing on skipped or ambiguous times.</summary>
   public ZonedDateTime AtStrictly(LocalDateTime localDateTime)
      => MapLocal(localDateTime).Single();

   /// <summary>Resolves <paramref name="localDateTime"/> leniently (earlier on overlap, transition start on gap).</summary>
   public ZonedDateTime AtLeniently(LocalDateTime localDateTime)
      => MapLocal(localDateTime).Resolve(TransitionResolveMode.Lenient);

   /// <summary>Resolves <paramref name="localDateTime"/> using an explicit <see cref="TransitionResolveMode"/>.</summary>
   public ZonedDateTime ResolveLocal(LocalDateTime localDateTime, TransitionResolveMode mode)
      => MapLocal(localDateTime).Resolve(mode);

   /// <summary>Returns the first valid zoned instant on calendar <paramref name="date"/> (handling midnight DST transitions safely).</summary>
   public ZonedDateTime AtStartOfDay(LocalDate date)
      => AtLeniently(date.AtMidnight());

   /// <inheritdoc />
   public virtual bool Equals(DateTimeZone? other)
      => other is not null
         && IsFixed == other.IsFixed
         && MinOffset == other.MinOffset
         && MaxOffset == other.MaxOffset
         && string.Equals(Id, other.Id, StringComparison.Ordinal);

   /// <inheritdoc />
   public override bool Equals(object? obj) => obj is DateTimeZone other && Equals(other);

   /// <inheritdoc />
   public override int GetHashCode()
      => HashCode.Combine(StringComparer.Ordinal.GetHashCode(Id), IsFixed, MinOffset, MaxOffset);

   /// <inheritdoc />
   public override string ToString() => Id;

   private static Instant SubtractOffsetClamped(Instant instant, UtcOffset offset)
   {
      var result = instant.TryMinus(offset.ToDuration());

      if (result.HasValue)
      {
         return result.Success;
      }

      return offset.TotalSeconds >= 0 ? Instant.MinValue : Instant.MaxValue;
   }
}
