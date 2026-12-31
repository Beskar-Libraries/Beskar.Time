using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Blittable 8-byte calendar date paired with an explicit <see cref="UtcOffset"/>.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(OffsetDateJsonConverter))]
public readonly record struct OffsetDate :
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<OffsetDate>,
   IUtf8SpanParsable<OffsetDate>
{
   /// <summary>Gets the calendar date component.</summary>
   public LocalDate Date { get; }

   /// <summary>Gets the UTC offset.</summary>
   public UtcOffset Offset { get; }

   /// <summary>Initializes a new <see cref="OffsetDate"/>.</summary>
   public OffsetDate(LocalDate date, UtcOffset offset)
   {
      Date = date;
      Offset = offset;
   }

   /// <summary>Combines this offset date with <paramref name="time"/> into an <see cref="OffsetDateTime"/>.</summary>
   public OffsetDateTime At(LocalTime time) => new(Date, time, Offset);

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

      throw new FormatException("OffsetDate formatting exceeded buffer capacity.");
   }

   /// <inheritdoc />
   public bool TryFormat(
      Span<char> destination,
      out int charsWritten,
      ReadOnlySpan<char> format = default,
      IFormatProvider? provider = null)
   {
      charsWritten = 0;

      if (!Date.TryFormat(destination, out var dateWritten, "G".AsSpan(), provider)
          || !Offset.TryFormat(destination[dateWritten..], out var offWritten, format, provider))
      {
         return false;
      }

      charsWritten = dateWritten + offWritten;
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

      if (!Date.TryFormat(utf8Destination, out var dateWritten, "G".AsSpan(), provider)
          || !Offset.TryFormat(utf8Destination[dateWritten..], out var offWritten, format, provider))
      {
         return false;
      }

      bytesWritten = dateWritten + offWritten;
      return true;
   }

   /// <inheritdoc />
   public static OffsetDate Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static OffsetDate Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      if (TryParse(s, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid ISO-8601 OffsetDate format.");
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out OffsetDate result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out OffsetDate result)
   {
      var index = 0;

      if (LocalDate.TryParsePrefix(s, ref index, out var date)
          && UtcOffset.TryParsePrefix(s, ref index, out var offset)
          && index == s.Length)
      {
         result = new OffsetDate(date, offset);
         return true;
      }

      result = default;
      return false;
   }

   /// <inheritdoc />
   public static OffsetDate Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 OffsetDate format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out OffsetDate result)
   {
      result = default;

      if (utf8Text.Length < 11 || utf8Text.Length > 24)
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
