using System.Globalization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Contiguous half-open interval <c>[Start, End)</c> during which a <see cref="DateTimeZone"/> maintains a constant UTC offset and name.
/// </summary>
public sealed record ZoneInterval
{
   /// <summary>Gets the zone abbreviation or interval name (for example <c>UTC</c>, <c>CET</c>, <c>CEST</c>).</summary>
   public string Name { get; }

   /// <summary>Gets the inclusive UTC start instant of this interval, or <see langword="null"/> if extending from the start of time.</summary>
   public Instant? Start { get; }

   /// <summary>Gets the exclusive UTC end instant of this interval, or <see langword="null"/> if extending to the end of time.</summary>
   public Instant? End { get; }

   /// <summary>Gets the total wall-clock UTC offset active during this interval (<see cref="StandardOffset"/> + <see cref="Savings"/>).</summary>
   public UtcOffset WallOffset { get; }

   /// <summary>Gets the base standard UTC offset without daylight saving time.</summary>
   public UtcOffset StandardOffset { get; }

   /// <summary>Gets the daylight saving adjustment offset active during this interval.</summary>
   public UtcOffset Savings { get; }

   /// <summary>Initializes a new <see cref="ZoneInterval"/>.</summary>
   public ZoneInterval(
      string name,
      Instant? start,
      Instant? end,
      UtcOffset wallOffset,
      UtcOffset savings)
   {
      ArgumentNullException.ThrowIfNull(name);

      if (start.HasValue && end.HasValue && start.Value >= end.Value)
      {
         throw new ArgumentException("ZoneInterval start must be strictly before end.", nameof(end));
      }

      Name = name;
      Start = start;
      End = end;
      WallOffset = wallOffset;
      Savings = savings;
      StandardOffset = wallOffset - savings;
   }

   /// <summary>Gets whether daylight saving time is active during this interval.</summary>
   public bool IsDaylightSavingTime => Savings.TotalSeconds != 0;

   /// <summary>Gets whether this interval has a finite start instant.</summary>
   public bool HasStart => Start.HasValue;

   /// <summary>Gets whether this interval has a finite end instant.</summary>
   public bool HasEnd => End.HasValue;

   /// <summary>Gets the inclusive local date and time at the start of this interval.</summary>
   public LocalDateTime IsoLocalStart
   {
      get
      {
         if (!Start.HasValue)
         {
            throw new InvalidOperationException("Unbounded ZoneInterval has no finite IsoLocalStart.");
         }

         return Start.Value.WithOffset(WallOffset).LocalDateTime;
      }
   }

   /// <summary>Gets the exclusive local date and time at the end of this interval.</summary>
   public LocalDateTime IsoLocalEnd
   {
      get
      {
         if (!End.HasValue)
         {
            throw new InvalidOperationException("Unbounded ZoneInterval has no finite IsoLocalEnd.");
         }

         return End.Value.WithOffset(WallOffset).LocalDateTime;
      }
   }

   /// <summary>Returns <see langword="true"/> when <paramref name="instant"/> falls inside <c>[Start, End)</c>.</summary>
   public bool Contains(Instant instant)
      => (!Start.HasValue || instant >= Start.Value) && (!End.HasValue || instant < End.Value);

   /// <inheritdoc />
   public override string ToString()
   {
      var startText = Start.HasValue ? Start.Value.ToString("G", CultureInfo.InvariantCulture) : "..";
      var endText = End.HasValue ? End.Value.ToString("G", CultureInfo.InvariantCulture) : "..";
      return string.Create(
         CultureInfo.InvariantCulture,
         $"{Name}: [{startText}, {endText}) {WallOffset.ToString("G", CultureInfo.InvariantCulture)} (DST {Savings.ToString("G", CultureInfo.InvariantCulture)})");
   }
}
