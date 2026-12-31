using System.Runtime.CompilerServices;

namespace Beskar.Time.Contracts.Calendar;

/// <summary>
/// Allocation-free UTF-16 and UTF-8 digit parsing and formatting primitives shared by <c>Beskar.Time</c> value types.
/// </summary>
internal static class TimeSpanFormatHelpers
{
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteTwoDigits(Span<char> dest, ref int pos, int value)
   {
      if ((uint)(dest.Length - pos) < 2)
      {
         return false;
      }

      var tens = value / 10;
      dest[pos] = (char)('0' + tens);
      dest[pos + 1] = (char)('0' + (value - (tens * 10)));
      pos += 2;
      return true;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteTwoDigits(Span<byte> dest, ref int pos, int value)
   {
      if ((uint)(dest.Length - pos) < 2)
      {
         return false;
      }

      var tens = value / 10;
      dest[pos] = (byte)('0' + tens);
      dest[pos + 1] = (byte)('0' + (value - (tens * 10)));
      pos += 2;
      return true;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteFourDigits(Span<char> dest, ref int pos, int value)
   {
      if ((uint)(dest.Length - pos) < 4)
      {
         return false;
      }

      var hi = value / 100;
      var lo = value - (hi * 100);
      var h1 = hi / 10;
      var l1 = lo / 10;

      dest[pos] = (char)('0' + h1);
      dest[pos + 1] = (char)('0' + (hi - (h1 * 10)));
      dest[pos + 2] = (char)('0' + l1);
      dest[pos + 3] = (char)('0' + (lo - (l1 * 10)));
      pos += 4;
      return true;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteFourDigits(Span<byte> dest, ref int pos, int value)
   {
      if ((uint)(dest.Length - pos) < 4)
      {
         return false;
      }

      var hi = value / 100;
      var lo = value - (hi * 100);
      var h1 = hi / 10;
      var l1 = lo / 10;

      dest[pos] = (byte)('0' + h1);
      dest[pos + 1] = (byte)('0' + (hi - (h1 * 10)));
      dest[pos + 2] = (byte)('0' + l1);
      dest[pos + 3] = (byte)('0' + (lo - (l1 * 10)));
      pos += 4;
      return true;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteChar(Span<char> dest, ref int pos, char ch)
   {
      if (pos >= dest.Length)
      {
         return false;
      }

      dest[pos++] = ch;
      return true;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteByte(Span<byte> dest, ref int pos, byte b)
   {
      if (pos >= dest.Length)
      {
         return false;
      }

      dest[pos++] = b;
      return true;
   }

   public static bool TryWriteChars(Span<char> dest, ref int pos, ReadOnlySpan<char> text)
   {
      if (dest.Length - pos < text.Length)
      {
         return false;
      }

      text.CopyTo(dest[pos..]);
      pos += text.Length;
      return true;
   }

   public static bool TryWriteAscii(Span<byte> dest, ref int pos, ReadOnlySpan<char> text)
   {
      if (dest.Length - pos < text.Length)
      {
         return false;
      }

      for (var i = 0; i < text.Length; i++)
      {
         dest[pos + i] = (byte)text[i];
      }

      pos += text.Length;
      return true;
   }

   public static bool TryWriteFractionalNanoseconds(Span<char> dest, ref int pos, int nanoseconds, bool fixedNineDigits)
   {
      if (nanoseconds == 0 && !fixedNineDigits)
      {
         return true;
      }

      Span<char> digits = stackalloc char[9];
      var remaining = nanoseconds;

      for (var i = 8; i >= 0; i--)
      {
         var q = remaining / 10;
         digits[i] = (char)('0' + (remaining - (q * 10)));
         remaining = q;
      }

      var count = 9;

      if (!fixedNineDigits)
      {
         while (count > 1 && digits[count - 1] == '0')
         {
            count--;
         }
      }

      if (dest.Length - pos < count + 1)
      {
         return false;
      }

      dest[pos++] = '.';
      digits[..count].CopyTo(dest[pos..]);
      pos += count;
      return true;
   }

   public static bool TryWriteFractionalNanoseconds(Span<byte> dest, ref int pos, int nanoseconds, bool fixedNineDigits)
   {
      if (nanoseconds == 0 && !fixedNineDigits)
      {
         return true;
      }

      Span<byte> digits = stackalloc byte[9];
      var remaining = nanoseconds;

      for (var i = 8; i >= 0; i--)
      {
         var q = remaining / 10;
         digits[i] = (byte)('0' + (remaining - (q * 10)));
         remaining = q;
      }

      var count = 9;

      if (!fixedNineDigits)
      {
         while (count > 1 && digits[count - 1] == (byte)'0')
         {
            count--;
         }
      }

      if (dest.Length - pos < count + 1)
      {
         return false;
      }

      dest[pos++] = (byte)'.';
      digits[..count].CopyTo(dest[pos..]);
      pos += count;
      return true;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryParseTwoDigits(ReadOnlySpan<char> span, int offset, out int value)
   {
      value = 0;

      if (span.Length - offset < 2)
      {
         return false;
      }

      var d0 = (uint)(span[offset] - '0');
      var d1 = (uint)(span[offset + 1] - '0');

      if (d0 > 9 || d1 > 9)
      {
         return false;
      }

      value = (int)((d0 * 10) + d1);
      return true;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryParseFourDigits(ReadOnlySpan<char> span, int offset, out int value)
   {
      value = 0;

      if (span.Length - offset < 4)
      {
         return false;
      }

      var d0 = (uint)(span[offset] - '0');
      var d1 = (uint)(span[offset + 1] - '0');
      var d2 = (uint)(span[offset + 2] - '0');
      var d3 = (uint)(span[offset + 3] - '0');

      if (d0 > 9 || d1 > 9 || d2 > 9 || d3 > 9)
      {
         return false;
      }

      value = (int)((d0 * 1000) + (d1 * 100) + (d2 * 10) + d3);
      return true;
   }

   public static bool TryParseFractionalNanoseconds(ReadOnlySpan<char> span, ref int index, out int nanoseconds)
   {
      nanoseconds = 0;

      if (index >= span.Length || (span[index] != '.' && span[index] != ','))
      {
         return true;
      }

      index++;
      var start = index;
      var value = 0;
      var digits = 0;

      while (index < span.Length)
      {
         var d = (uint)(span[index] - '0');

         if (d > 9)
         {
            break;
         }

         if (digits < 9)
         {
            value = (value * 10) + (int)d;
         }
         else
         {
            return false;
         }

         digits++;
         index++;
      }

      if (index == start)
      {
         return false;
      }

      while (digits < 9)
      {
         value *= 10;
         digits++;
      }

      nanoseconds = value;
      return true;
   }

   public static bool TryCopyAsciiToChars(ReadOnlySpan<byte> utf8, Span<char> destination)
   {
      if (utf8.Length > destination.Length)
      {
         return false;
      }

      for (var i = 0; i < utf8.Length; i++)
      {
         var b = utf8[i];

         if (b >= 0x80)
         {
            return false;
         }

         destination[i] = (char)b;
      }

      return true;
   }
}
