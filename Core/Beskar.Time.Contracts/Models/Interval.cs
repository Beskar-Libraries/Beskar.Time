using System.Globalization;
using System.Text.Json.Serialization;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Half-open timeline interval <c>[Start, End)</c> of <see cref="Instant"/> values, supporting optionally unbounded start or end.
/// </summary>
[JsonConverter(typeof(IntervalJsonConverter))]
public readonly record struct Interval :
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<Interval>,
   IUtf8SpanParsable<Interval>
{
   private readonly Instant _start;
   private readonly Instant _end;
   private readonly bool _hasStart;
   private readonly bool _hasEnd;

   /// <summary>Unbounded interval covering the entire timeline.</summary>
   public static Interval Unbounded => default;

   /// <summary>Initializes a half-open <see cref="Interval"/> with optional start and end instants.</summary>
   public Interval(Instant? start, Instant? end)
   {
      if (start.HasValue && end.HasValue && start.Value > end.Value)
      {
         throw new ArgumentException("Interval start must not be after interval end.", nameof(end));
      }

      _hasStart = start.HasValue;
      _hasEnd = end.HasValue;
      _start = start.GetValueOrDefault();
      _end = end.GetValueOrDefault();
   }

   /// <summary>Creates a bounded interval starting at <paramref name="start"/> with non-negative <paramref name="duration"/>.</summary>
   public static Interval FromStartAndDuration(Instant start, Duration duration)
   {
      if (duration.IsNegative)
      {
         throw new ArgumentOutOfRangeException(nameof(duration), "Interval duration must be non-negative.");
      }

      return new Interval(start, start.Plus(duration));
   }

   /// <summary>Gets whether this interval has a finite inclusive start instant.</summary>
   public bool HasStart => _hasStart;

   /// <summary>Gets whether this interval has a finite exclusive end instant.</summary>
   public bool HasEnd => _hasEnd;

   /// <summary>Gets whether both start and end are finite.</summary>
   public bool IsBounded => _hasStart && _hasEnd;

   /// <summary>Gets whether this interval is bounded and zero-length (<c>Start == End</c>).</summary>
   public bool IsEmpty => _hasStart && _hasEnd && _start == _end;

   /// <summary>Gets the optional inclusive start instant.</summary>
   public Instant? Start => _hasStart ? _start : null;

   /// <summary>Gets the optional exclusive end instant.</summary>
   public Instant? End => _hasEnd ? _end : null;

   /// <summary>Gets the exact elapsed <see cref="Duration"/> of a bounded interval.</summary>
   public Duration Duration
   {
      get
      {
         if (!IsBounded)
         {
            throw new InvalidOperationException("Cannot compute Duration of an unbounded Interval.");
         }

         return _end - _start;
      }
   }

   /// <summary>Returns <see langword="true"/> when <paramref name="instant"/> lies inside <c>[Start, End)</c>.</summary>
   public bool Contains(Instant instant)
      => (!_hasStart || instant >= _start) && (!_hasEnd || instant < _end);

   /// <summary>Returns <see langword="true"/> when <paramref name="other"/> is wholly contained within this interval.</summary>
   public bool Contains(Interval other)
   {
      var startOk = !_hasStart || (other._hasStart && other._start >= _start);
      var endOk = !_hasEnd || (other._hasEnd && other._end <= _end);
      return startOk && endOk;
   }

   /// <summary>Returns <see langword="true"/> when two intervals share at least one instant.</summary>
   public bool Overlaps(Interval other)
   {
      if (IsEmpty || other.IsEmpty)
      {
         return false;
      }

      var leftBeforeRightEnd = !other._hasEnd || !_hasStart || _start < other._end;
      var rightBeforeLeftEnd = !_hasEnd || !other._hasStart || other._start < _end;
      return leftBeforeRightEnd && rightBeforeLeftEnd;
   }

   /// <summary>Returns <see langword="true"/> when two intervals overlap or abut directly without a gap.</summary>
   public bool OverlapsOrAbuts(Interval other)
   {
      var leftBeforeRightEnd = !other._hasEnd || !_hasStart || _start <= other._end;
      var rightBeforeLeftEnd = !_hasEnd || !other._hasStart || other._start <= _end;
      return leftBeforeRightEnd && rightBeforeLeftEnd;
   }

   /// <summary>Computes the overlapping intersection of two intervals, returning <see langword="false"/> if disjoint.</summary>
   public bool TryIntersect(Interval other, out Interval intersection)
   {
      var start = MaxStart(this, other);
      var end = MinEnd(this, other);

      if (start.HasValue && end.HasValue && start.Value >= end.Value)
      {
         intersection = default;
         return false;
      }

      intersection = new Interval(start, end);
      return true;
   }

   /// <summary>Merges two overlapping or abutting intervals, returning <see langword="false"/> if a gap separates them.</summary>
   public bool TryUnion(Interval other, out Interval union)
   {
      if (!OverlapsOrAbuts(other))
      {
         union = default;
         return false;
      }

      var start = MinStart(this, other);
      var end = MaxEnd(this, other);
      union = new Interval(start, end);
      return true;
   }

   /// <summary>Returns the strictly positive gap between two disjoint intervals, or <see langword="null"/> if they overlap or abut.</summary>
   public Interval? Gap(Interval other)
   {
      if (OverlapsOrAbuts(other))
      {
         return null;
      }

      if (_hasEnd && other._hasStart && _end < other._start)
      {
         return new Interval(_end, other._start);
      }

      if (other._hasEnd && _hasStart && other._end < _start)
      {
         return new Interval(other._end, _start);
      }

      return null;
   }

   /// <inheritdoc />
   public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

   /// <inheritdoc />
   public string ToString(string? format, IFormatProvider? formatProvider)
   {
      Span<char> buffer = stackalloc char[96];

      if (TryFormat(buffer, out var written, format.AsSpan(), formatProvider))
      {
         return new string(buffer[..written]);
      }

      throw new FormatException("Interval formatting exceeded buffer capacity.");
   }

   /// <inheritdoc />
   public bool TryFormat(
      Span<char> destination,
      out int charsWritten,
      ReadOnlySpan<char> format = default,
      IFormatProvider? provider = null)
   {
      charsWritten = 0;
      var pos = 0;

      if (_hasStart)
      {
         if (!_start.TryFormat(destination[pos..], out var sw, format, provider))
         {
            return false;
         }

         pos += sw;
      }
      else if (!TimeSpanFormatHelpers.TryWriteChars(destination, ref pos, "..".AsSpan()))
      {
         return false;
      }

      if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, '/'))
      {
         return false;
      }

      if (_hasEnd)
      {
         if (!_end.TryFormat(destination[pos..], out var ew, format, provider))
         {
            return false;
         }

         pos += ew;
      }
      else if (!TimeSpanFormatHelpers.TryWriteChars(destination, ref pos, "..".AsSpan()))
      {
         return false;
      }

      charsWritten = pos;
      return true;
   }

   /// <inheritdoc />
   public bool TryFormat(
      Span<byte> utf8Destination,
      out int bytesWritten,
      ReadOnlySpan<char> format = default,
      IFormatProvider? provider = null)
   {
      bytesWritten = 0;
      var pos = 0;

      if (_hasStart)
      {
         if (!_start.TryFormat(utf8Destination[pos..], out var sw, format, provider))
         {
            return false;
         }

         pos += sw;
      }
      else if (!TimeSpanFormatHelpers.TryWriteAscii(utf8Destination, ref pos, "..".AsSpan()))
      {
         return false;
      }

      if (!TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)'/'))
      {
         return false;
      }

      if (_hasEnd)
      {
         if (!_end.TryFormat(utf8Destination[pos..], out var ew, format, provider))
         {
            return false;
         }

         pos += ew;
      }
      else if (!TimeSpanFormatHelpers.TryWriteAscii(utf8Destination, ref pos, "..".AsSpan()))
      {
         return false;
      }

      bytesWritten = pos;
      return true;
   }

   /// <inheritdoc />
   public static Interval Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static Interval Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      var parsed = TryParseResult(s);

      if (parsed.HasValue)
      {
         return parsed.Success;
      }

      throw new FormatException(parsed.Error.Message);
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out Interval result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Interval result)
   {
      var parsed = TryParseResult(s);

      if (parsed.HasValue)
      {
         result = parsed.Success;
         return true;
      }

      result = default;
      return false;
   }

   /// <summary>Parses an ISO-8601 interval string (<c>&lt;start&gt;/&lt;end&gt;</c>, allowing <c>..</c> for unbounded endpoints).</summary>
   public static Result<Interval, TimeError> TryParseResult(ReadOnlySpan<char> input)
   {
      var slash = input.IndexOf('/');

      if (slash <= 0 || slash >= input.Length - 1)
      {
         return new Result<Interval, TimeError>(TimeError.InvalidInterval("Interval text must be formatted as '<start>/<end>'."));
      }

      var startSpan = input[..slash];
      var endSpan = input[(slash + 1)..];
      Instant? start = null;
      Instant? end = null;

      if (!startSpan.SequenceEqual("..".AsSpan()))
      {
         var parsedStart = Instant.TryParseResult(startSpan);

         if (parsedStart.Failed)
         {
            return new Result<Interval, TimeError>(parsedStart.Error);
         }

         start = parsedStart.Success;
      }

      if (!endSpan.SequenceEqual("..".AsSpan()))
      {
         var parsedEnd = Instant.TryParseResult(endSpan);

         if (parsedEnd.Failed)
         {
            return new Result<Interval, TimeError>(parsedEnd.Error);
         }

         end = parsedEnd.Success;
      }

      if (start.HasValue && end.HasValue && start.Value > end.Value)
      {
         return new Result<Interval, TimeError>(TimeError.InvalidInterval("Interval start must not be after interval end."));
      }

      return new Result<Interval, TimeError>(new Interval(start, end));
   }

   /// <inheritdoc />
   public static Interval Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 Interval format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Interval result)
   {
      result = default;

      if (utf8Text.Length < 5 || utf8Text.Length > 100)
      {
         return false;
      }

      Span<char> chars = stackalloc char[utf8Text.Length];

      if (!TimeSpanFormatHelpers.TryCopyAsciiToChars(utf8Text, chars))
      {
         return false;
      }

      return TryParse(chars, provider, out result);
   }

   private static Instant? MaxStart(Interval a, Interval b)
   {
      if (!a._hasStart)
      {
         return b.Start;
      }

      if (!b._hasStart)
      {
         return a.Start;
      }

      return Instant.Max(a._start, b._start);
   }

   private static Instant? MinStart(Interval a, Interval b)
      => !a._hasStart || !b._hasStart ? null : Instant.Min(a._start, b._start);

   private static Instant? MinEnd(Interval a, Interval b)
   {
      if (!a._hasEnd)
      {
         return b.End;
      }

      if (!b._hasEnd)
      {
         return a.End;
      }

      return Instant.Min(a._end, b._end);
   }

   private static Instant? MaxEnd(Interval a, Interval b)
      => !a._hasEnd || !b._hasEnd ? null : Instant.Max(a._end, b._end);
}
