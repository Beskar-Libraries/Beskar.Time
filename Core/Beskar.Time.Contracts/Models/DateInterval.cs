using System.Collections;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Blittable 8-byte inclusive calendar date range <c>[Start, End]</c> with zero-allocation enumeration.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(DateIntervalJsonConverter))]
public readonly record struct DateInterval :
   IEnumerable<LocalDate>,
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<DateInterval>,
   IUtf8SpanParsable<DateInterval>
{
   /// <summary>Gets the inclusive start date.</summary>
   public LocalDate Start { get; }

   /// <summary>Gets the inclusive end date.</summary>
   public LocalDate End { get; }

   /// <summary>Initializes an inclusive <see cref="DateInterval"/> where <paramref name="start"/> must not follow <paramref name="end"/>.</summary>
   public DateInterval(LocalDate start, LocalDate end)
   {
      if (start > end)
      {
         throw new ArgumentException("DateInterval start must not be after end.", nameof(end));
      }

      Start = start;
      End = end;
   }

   /// <summary>Gets the inclusive number of calendar days in this interval (always at least 1).</summary>
   public int Length => End.DayNumber - Start.DayNumber + 1;

   /// <summary>Returns <see langword="true"/> when <paramref name="date"/> lies within <c>[Start, End]</c>.</summary>
   public bool Contains(LocalDate date) => date >= Start && date <= End;

   /// <summary>Returns <see langword="true"/> when <paramref name="other"/> lies wholly within this interval.</summary>
   public bool Contains(DateInterval other) => other.Start >= Start && other.End <= End;

   /// <summary>Returns <see langword="true"/> when two date intervals share at least one calendar day.</summary>
   public bool Overlaps(DateInterval other) => Start <= other.End && other.Start <= End;

   /// <summary>Computes the overlapping date range, returning <see langword="false"/> if disjoint.</summary>
   public bool TryIntersect(DateInterval other, out DateInterval intersection)
   {
      var start = LocalDate.Max(Start, other.Start);
      var end = LocalDate.Min(End, other.End);

      if (start > end)
      {
         intersection = default;
         return false;
      }

      intersection = new DateInterval(start, end);
      return true;
   }

   /// <summary>Merges two overlapping or contiguous date intervals, returning <see langword="false"/> if separated by at least one day.</summary>
   public bool TryUnion(DateInterval other, out DateInterval union)
   {
      if (End.DayNumber + 1 < other.Start.DayNumber || other.End.DayNumber + 1 < Start.DayNumber)
      {
         union = default;
         return false;
      }

      union = new DateInterval(LocalDate.Min(Start, other.Start), LocalDate.Max(End, other.End));
      return true;
   }

   /// <summary>Returns a zero-allocation struct enumerator over every day in this interval.</summary>
   public DateIntervalEnumerator GetEnumerator() => new(Start, End);

   IEnumerator<LocalDate> IEnumerable<LocalDate>.GetEnumerator() => GetEnumerator();

   IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

   /// <inheritdoc />
   public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

   /// <inheritdoc />
   public string ToString(string? format, IFormatProvider? formatProvider)
   {
      Span<char> buffer = stackalloc char[24];

      if (TryFormat(buffer, out var written, format.AsSpan(), formatProvider))
      {
         return new string(buffer[..written]);
      }

      throw new FormatException("DateInterval formatting exceeded buffer capacity.");
   }

   /// <inheritdoc />
   public bool TryFormat(
      Span<char> destination,
      out int charsWritten,
      ReadOnlySpan<char> format = default,
      IFormatProvider? provider = null)
   {
      charsWritten = 0;

      if (!Start.TryFormat(destination, out var sw, format, provider))
      {
         return false;
      }

      var pos = sw;

      if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, '/')
          || !End.TryFormat(destination[pos..], out var ew, format, provider))
      {
         return false;
      }

      charsWritten = pos + ew;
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

      if (!Start.TryFormat(utf8Destination, out var sw, format, provider))
      {
         return false;
      }

      var pos = sw;

      if (!TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)'/')
          || !End.TryFormat(utf8Destination[pos..], out var ew, format, provider))
      {
         return false;
      }

      bytesWritten = pos + ew;
      return true;
   }

   /// <inheritdoc />
   public static DateInterval Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static DateInterval Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      if (TryParse(s, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid ISO-8601 DateInterval format (expected YYYY-MM-DD/YYYY-MM-DD).");
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out DateInterval result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out DateInterval result)
   {
      result = default;

      if (s.Length != 21 || s[10] != '/')
      {
         return false;
      }

      var idx = 0;

      if (!LocalDate.TryParsePrefix(s, ref idx, out var start))
      {
         return false;
      }

      idx++;

      if (!LocalDate.TryParsePrefix(s, ref idx, out var end) || idx != s.Length || start > end)
      {
         return false;
      }

      result = new DateInterval(start, end);
      return true;
   }

   /// <inheritdoc />
   public static DateInterval Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 DateInterval format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out DateInterval result)
   {
      result = default;

      if (utf8Text.Length != 21)
      {
         return false;
      }

      Span<char> chars = stackalloc char[21];

      if (!TimeSpanFormatHelpers.TryCopyAsciiToChars(utf8Text, chars))
      {
         return false;
      }

      return TryParse(chars, provider, out result);
   }
}
