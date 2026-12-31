using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Formatting;

/// <summary>
/// Allocation-free RFC 9110 / RFC 1123 IMF-fixdate (<c>Thu, 31 Dec 2026 18:41:34 GMT</c>) formatter and parser for <see cref="Instant"/>.
/// </summary>
public static class HttpDateFormat
{
   /// <summary>Exact length in ASCII characters/bytes of an IMF-fixdate header value.</summary>
   public const int ImfFixdateLength = 29;

   private static ReadOnlySpan<byte> DayNamesUtf8 => "MonTueWedThuFriSatSun"u8;

   private static ReadOnlySpan<byte> MonthNamesUtf8 => "JanFebMarAprMayJunJulAugSepOctNovDec"u8;

   /// <summary>Formats <paramref name="instant"/> as an RFC 9110 IMF-fixdate string.</summary>
   public static string Format(Instant instant)
   {
      Span<char> buffer = stackalloc char[ImfFixdateLength];

      if (TryFormat(instant, buffer, out var written))
      {
         return new string(buffer[..written]);
      }

      throw new FormatException("Failed to format HTTP IMF-fixdate.");
   }

   /// <summary>Formats <paramref name="instant"/> into a UTF-16 span without allocating.</summary>
   public static bool TryFormat(Instant instant, Span<char> destination, out int charsWritten)
   {
      if (destination.Length < ImfFixdateLength)
      {
         charsWritten = 0;
         return false;
      }

      var utcDate = instant.ToUtcDate();
      var utcTime = instant.ToUtcTime();
      utcDate.Deconstruct(out var year, out var month, out var day);

      var dayOffset = ((int)utcDate.DayOfWeek - 1) * 3;
      var monthOffset = (month - 1) * 3;
      var dayNames = DayNamesUtf8;
      var monthNames = MonthNamesUtf8;

      destination[0] = (char)dayNames[dayOffset];
      destination[1] = (char)dayNames[dayOffset + 1];
      destination[2] = (char)dayNames[dayOffset + 2];
      destination[3] = ',';
      destination[4] = ' ';
      WriteTwoDigits(destination, 5, day);
      destination[7] = ' ';
      destination[8] = (char)monthNames[monthOffset];
      destination[9] = (char)monthNames[monthOffset + 1];
      destination[10] = (char)monthNames[monthOffset + 2];
      destination[11] = ' ';
      WriteFourDigits(destination, 12, year);
      destination[16] = ' ';
      WriteTwoDigits(destination, 17, utcTime.Hour);
      destination[19] = ':';
      WriteTwoDigits(destination, 20, utcTime.Minute);
      destination[22] = ':';
      WriteTwoDigits(destination, 23, utcTime.Second);
      destination[25] = ' ';
      destination[26] = 'G';
      destination[27] = 'M';
      destination[28] = 'T';

      charsWritten = ImfFixdateLength;
      return true;
   }

   /// <summary>Formats <paramref name="instant"/> into a UTF-8 byte span without allocating.</summary>
   public static bool TryFormat(Instant instant, Span<byte> utf8Destination, out int bytesWritten)
   {
      if (utf8Destination.Length < ImfFixdateLength)
      {
         bytesWritten = 0;
         return false;
      }

      var utcDate = instant.ToUtcDate();
      var utcTime = instant.ToUtcTime();
      utcDate.Deconstruct(out var year, out var month, out var day);

      var dayOffset = ((int)utcDate.DayOfWeek - 1) * 3;
      var monthOffset = (month - 1) * 3;
      var dayNames = DayNamesUtf8;
      var monthNames = MonthNamesUtf8;

      utf8Destination[0] = dayNames[dayOffset];
      utf8Destination[1] = dayNames[dayOffset + 1];
      utf8Destination[2] = dayNames[dayOffset + 2];
      utf8Destination[3] = (byte)',';
      utf8Destination[4] = (byte)' ';
      WriteTwoDigitsUtf8(utf8Destination, 5, day);
      utf8Destination[7] = (byte)' ';
      utf8Destination[8] = monthNames[monthOffset];
      utf8Destination[9] = monthNames[monthOffset + 1];
      utf8Destination[10] = monthNames[monthOffset + 2];
      utf8Destination[11] = (byte)' ';
      WriteFourDigitsUtf8(utf8Destination, 12, year);
      utf8Destination[16] = (byte)' ';
      WriteTwoDigitsUtf8(utf8Destination, 17, utcTime.Hour);
      utf8Destination[19] = (byte)':';
      WriteTwoDigitsUtf8(utf8Destination, 20, utcTime.Minute);
      utf8Destination[22] = (byte)':';
      WriteTwoDigitsUtf8(utf8Destination, 23, utcTime.Second);
      utf8Destination[25] = (byte)' ';
      utf8Destination[26] = (byte)'G';
      utf8Destination[27] = (byte)'M';
      utf8Destination[28] = (byte)'T';

      bytesWritten = ImfFixdateLength;
      return true;
   }

   /// <summary>Parses a strict RFC 9110 IMF-fixdate (<c>ddd, dd MMM yyyy HH:mm:ss GMT</c>) into an <see cref="Instant"/>.</summary>
   public static bool TryParse(ReadOnlySpan<char> input, out Instant instant)
   {
      instant = default;

      if (input.Length != ImfFixdateLength)
      {
         return false;
      }

      if (input[3] != ','
          || input[4] != ' '
          || input[7] != ' '
          || input[11] != ' '
          || input[16] != ' '
          || input[19] != ':'
          || input[22] != ':'
          || input[25] != ' '
          || input[26] != 'G'
          || input[27] != 'M'
          || input[28] != 'T')
      {
         return false;
      }

      if (!TryParseDayOfWeek(input[..3], out var expectedDow)
          || !TryParseTwoDigits(input, 5, out var day)
          || !TryParseMonth(input[8..11], out var month)
          || !TryParseFourDigits(input, 12, out var year)
          || !TryParseTwoDigits(input, 17, out var hour)
          || !TryParseTwoDigits(input, 20, out var minute)
          || !TryParseTwoDigits(input, 23, out var second))
      {
         return false;
      }

      if (!IsoCalendarMath.IsValidDate(year, month, day) || hour > 23 || minute > 59 || second > 59)
      {
         return false;
      }

      var date = new LocalDate(year, month, day);

      if (date.DayOfWeek != expectedDow)
      {
         return false;
      }

      instant = Instant.FromUtc(year, month, day, hour, minute, second);
      return true;
   }

   /// <summary>Parses a UTF-8 IMF-fixdate header value into an <see cref="Instant"/>.</summary>
   public static bool TryParse(ReadOnlySpan<byte> utf8Input, out Instant instant)
   {
      instant = default;

      if (utf8Input.Length != ImfFixdateLength)
      {
         return false;
      }

      if (utf8Input[3] != (byte)','
          || utf8Input[4] != (byte)' '
          || utf8Input[7] != (byte)' '
          || utf8Input[11] != (byte)' '
          || utf8Input[16] != (byte)' '
          || utf8Input[19] != (byte)':'
          || utf8Input[22] != (byte)':'
          || utf8Input[25] != (byte)' '
          || utf8Input[26] != (byte)'G'
          || utf8Input[27] != (byte)'M'
          || utf8Input[28] != (byte)'T')
      {
         return false;
      }

      if (!TryParseDayOfWeekUtf8(utf8Input[..3], out var expectedDow)
          || !TryParseTwoDigitsUtf8(utf8Input, 5, out var day)
          || !TryParseMonthUtf8(utf8Input[8..11], out var month)
          || !TryParseFourDigitsUtf8(utf8Input, 12, out var year)
          || !TryParseTwoDigitsUtf8(utf8Input, 17, out var hour)
          || !TryParseTwoDigitsUtf8(utf8Input, 20, out var minute)
          || !TryParseTwoDigitsUtf8(utf8Input, 23, out var second))
      {
         return false;
      }

      if (!IsoCalendarMath.IsValidDate(year, month, day) || hour > 23 || minute > 59 || second > 59)
      {
         return false;
      }

      var date = new LocalDate(year, month, day);

      if (date.DayOfWeek != expectedDow)
      {
         return false;
      }

      instant = Instant.FromUtc(year, month, day, hour, minute, second);
      return true;
   }

   private static void WriteTwoDigits(Span<char> dest, int pos, int value)
   {
      var tens = value / 10;
      dest[pos] = (char)('0' + tens);
      dest[pos + 1] = (char)('0' + (value - (tens * 10)));
   }

   private static void WriteFourDigits(Span<char> dest, int pos, int value)
   {
      var hi = value / 100;
      var lo = value - (hi * 100);
      WriteTwoDigits(dest, pos, hi);
      WriteTwoDigits(dest, pos + 2, lo);
   }

   private static void WriteTwoDigitsUtf8(Span<byte> dest, int pos, int value)
   {
      var tens = value / 10;
      dest[pos] = (byte)('0' + tens);
      dest[pos + 1] = (byte)('0' + (value - (tens * 10)));
   }

   private static void WriteFourDigitsUtf8(Span<byte> dest, int pos, int value)
   {
      var hi = value / 100;
      var lo = value - (hi * 100);
      WriteTwoDigitsUtf8(dest, pos, hi);
      WriteTwoDigitsUtf8(dest, pos + 2, lo);
   }

   private static bool TryParseTwoDigits(ReadOnlySpan<char> s, int pos, out int value)
   {
      var d0 = (uint)(s[pos] - '0');
      var d1 = (uint)(s[pos + 1] - '0');

      if (d0 > 9 || d1 > 9)
      {
         value = 0;
         return false;
      }

      value = (int)((d0 * 10) + d1);
      return true;
   }

   private static bool TryParseFourDigits(ReadOnlySpan<char> s, int pos, out int value)
   {
      if (!TryParseTwoDigits(s, pos, out var hi) || !TryParseTwoDigits(s, pos + 2, out var lo))
      {
         value = 0;
         return false;
      }

      value = (hi * 100) + lo;
      return true;
   }

   private static bool TryParseTwoDigitsUtf8(ReadOnlySpan<byte> s, int pos, out int value)
   {
      var d0 = (uint)(s[pos] - (byte)'0');
      var d1 = (uint)(s[pos + 1] - (byte)'0');

      if (d0 > 9 || d1 > 9)
      {
         value = 0;
         return false;
      }

      value = (int)((d0 * 10) + d1);
      return true;
   }

   private static bool TryParseFourDigitsUtf8(ReadOnlySpan<byte> s, int pos, out int value)
   {
      if (!TryParseTwoDigitsUtf8(s, pos, out var hi) || !TryParseTwoDigitsUtf8(s, pos + 2, out var lo))
      {
         value = 0;
         return false;
      }

      value = (hi * 100) + lo;
      return true;
   }

   private static bool TryParseDayOfWeek(ReadOnlySpan<char> s, out IsoDayOfWeek dow)
   {
      var table = DayNamesUtf8;

      for (var i = 0; i < 7; i++)
      {
         var off = i * 3;

         if (s[0] == table[off] && s[1] == table[off + 1] && s[2] == table[off + 2])
         {
            dow = (IsoDayOfWeek)(i + 1);
            return true;
         }
      }

      dow = IsoDayOfWeek.None;
      return false;
   }

   private static bool TryParseDayOfWeekUtf8(ReadOnlySpan<byte> s, out IsoDayOfWeek dow)
   {
      var table = DayNamesUtf8;

      for (var i = 0; i < 7; i++)
      {
         var off = i * 3;

         if (s[0] == table[off] && s[1] == table[off + 1] && s[2] == table[off + 2])
         {
            dow = (IsoDayOfWeek)(i + 1);
            return true;
         }
      }

      dow = IsoDayOfWeek.None;
      return false;
   }

   private static bool TryParseMonth(ReadOnlySpan<char> s, out int month)
   {
      var table = MonthNamesUtf8;

      for (var i = 0; i < 12; i++)
      {
         var off = i * 3;

         if (s[0] == table[off] && s[1] == table[off + 1] && s[2] == table[off + 2])
         {
            month = i + 1;
            return true;
         }
      }

      month = 0;
      return false;
   }

   private static bool TryParseMonthUtf8(ReadOnlySpan<byte> s, out int month)
   {
      var table = MonthNamesUtf8;

      for (var i = 0; i < 12; i++)
      {
         var off = i * 3;

         if (s[0] == table[off] && s[1] == table[off + 1] && s[2] == table[off + 2])
         {
            month = i + 1;
            return true;
         }
      }

      month = 0;
      return false;
   }
}
