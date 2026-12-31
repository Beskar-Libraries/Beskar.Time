using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Blittable 16-byte clock time of day paired with an explicit <see cref="UtcOffset"/>.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(OffsetTimeJsonConverter))]
public readonly record struct OffsetTime :
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<OffsetTime>,
   IUtf8SpanParsable<OffsetTime>
{
   /// <summary>Gets the clock time component.</summary>
   public LocalTime TimeOfDay { get; }

   /// <summary>Gets the UTC offset.</summary>
   public UtcOffset Offset { get; }

   /// <summary>Initializes a new <see cref="OffsetTime"/>.</summary>
   public OffsetTime(LocalTime timeOfDay, UtcOffset offset)
   {
      TimeOfDay = timeOfDay;
      Offset = offset;
   }

   /// <summary>Combines this offset time with <paramref name="date"/> into an <see cref="OffsetDateTime"/>.</summary>
   public OffsetDateTime On(LocalDate date) => new(date, TimeOfDay, Offset);

   /// <inheritdoc />
   public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

   /// <inheritdoc />
   public string ToString(string? format, IFormatProvider? formatProvider)
   {
      Span<char> buffer = stackalloc char[32];

      if (TryFormat(buffer, out var written, format.AsSpan(), formatProvider))
      {
         return new string(buffer[..written]);
      }

      throw new FormatException("OffsetTime formatting exceeded buffer capacity.");
   }

   /// <inheritdoc />
   public bool TryFormat(
      Span<char> destination,
      out int charsWritten,
      ReadOnlySpan<char> format = default,
      IFormatProvider? provider = null)
   {
      charsWritten = 0;

      if (!TimeOfDay.TryFormat(destination, out var timeWritten, format, provider)
          || !Offset.TryFormat(destination[timeWritten..], out var offWritten, "G".AsSpan(), provider))
      {
         return false;
      }

      charsWritten = timeWritten + offWritten;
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

      if (!TimeOfDay.TryFormat(utf8Destination, out var timeWritten, format, provider)
          || !Offset.TryFormat(utf8Destination[timeWritten..], out var offWritten, "G".AsSpan(), provider))
      {
         return false;
      }

      bytesWritten = timeWritten + offWritten;
      return true;
   }

   /// <inheritdoc />
   public static OffsetTime Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static OffsetTime Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      if (TryParse(s, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid ISO-8601 OffsetTime format.");
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out OffsetTime result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out OffsetTime result)
   {
      var index = 0;

      if (LocalTime.TryParsePrefix(s, ref index, out var time)
          && UtcOffset.TryParsePrefix(s, ref index, out var offset)
          && index == s.Length)
      {
         result = new OffsetTime(time, offset);
         return true;
      }

      result = default;
      return false;
   }

   /// <inheritdoc />
   public static OffsetTime Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 OffsetTime format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out OffsetTime result)
   {
      result = default;

      if (utf8Text.Length < 6 || utf8Text.Length > 32)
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
}
