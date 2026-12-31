using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Blittable 2-byte recurring annual month and day (for example <c>--12-25</c> or <c>--02-29</c>) without a specific year.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(AnnualDateJsonConverter))]
public readonly record struct AnnualDate :
   IComparable<AnnualDate>,
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<AnnualDate>,
   IUtf8SpanParsable<AnnualDate>
{
   private readonly byte _monthMinusOne;
   private readonly byte _dayMinusOne;

   /// <summary>Initializes an <see cref="AnnualDate"/> from validated month (1..12) and day (1..31, allowing Feb 29).</summary>
   public AnnualDate(int month, int day)
   {
      if (month < 1 || month > 12)
      {
         throw new ArgumentOutOfRangeException(nameof(month), month, "Month must be between 1 and 12.");
      }

      var maxDay = IsoCalendarMath.DaysInMonth(2000, month);

      if (day < 1 || day > maxDay)
      {
         throw new ArgumentOutOfRangeException(nameof(day), day, $"Day must be between 1 and {maxDay.ToString(CultureInfo.InvariantCulture)} for month {month.ToString(CultureInfo.InvariantCulture)}.");
      }

      _monthMinusOne = (byte)(month - 1);
      _dayMinusOne = (byte)(day - 1);
   }

   /// <summary>Initializes an <see cref="AnnualDate"/> from <see cref="IsoMonth"/> and day.</summary>
   public AnnualDate(IsoMonth month, int day)
      : this((int)month, day)
   {
   }

   /// <summary>Gets the month (1..12).</summary>
   public int Month => _monthMinusOne + 1;

   /// <summary>Gets the strongly-typed <see cref="IsoMonth"/>.</summary>
   public IsoMonth IsoMonth => (IsoMonth)Month;

   /// <summary>Gets the day of month (1..31).</summary>
   public int Day => _dayMinusOne + 1;

   /// <summary>Encodes this annual date as <c>MMDD</c> (for example <c>1225</c>).</summary>
   public int ToMonthDayInt() => (Month * 100) + Day;

   /// <summary>Decodes an integer <c>MMDD</c> into an <see cref="AnnualDate"/>.</summary>
   public static AnnualDate FromMonthDayInt(int mmDd) => new(mmDd / 100, mmDd % 100);

   /// <summary>Returns <see langword="true"/> when this annual date occurs in <paramref name="year"/> (false only for Feb 29 in non-leap years).</summary>
   public bool IsValidYear(int year)
      => year >= TimeConstants.MinYear
         && year <= TimeConstants.MaxYear
         && (Month != 2 || Day != 29 || IsoCalendarMath.IsLeapYear(year));

   /// <summary>Materializes this annual date in <paramref name="year"/>, throwing if February 29 is requested for a common year.</summary>
   public LocalDate InYear(int year) => new(year, Month, Day);

   /// <summary>Materializes this annual date in <paramref name="year"/>, clamping February 29 to February 28 in non-leap years.</summary>
   public LocalDate InYearClamped(int year)
   {
      var day = Month == 2 && Day == 29 && !IsoCalendarMath.IsLeapYear(year) ? 28 : Day;
      return new LocalDate(year, Month, day);
   }

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> occurs earlier in the year than <paramref name="right"/>.</summary>
   public static bool operator <(AnnualDate left, AnnualDate right) => left.CompareTo(right) < 0;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> occurs earlier than or on <paramref name="right"/>.</summary>
   public static bool operator <=(AnnualDate left, AnnualDate right) => left.CompareTo(right) <= 0;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> occurs later in the year than <paramref name="right"/>.</summary>
   public static bool operator >(AnnualDate left, AnnualDate right) => left.CompareTo(right) > 0;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> occurs later than or on <paramref name="right"/>.</summary>
   public static bool operator >=(AnnualDate left, AnnualDate right) => left.CompareTo(right) >= 0;

   /// <inheritdoc />
   public int CompareTo(AnnualDate other)
   {
      var monthCmp = _monthMinusOne.CompareTo(other._monthMinusOne);
      return monthCmp != 0 ? monthCmp : _dayMinusOne.CompareTo(other._dayMinusOne);
   }

   /// <inheritdoc />
   public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

   /// <inheritdoc />
   public string ToString(string? format, IFormatProvider? formatProvider)
   {
      Span<char> buffer = stackalloc char[8];

      if (TryFormat(buffer, out var written, format.AsSpan(), formatProvider))
      {
         return new string(buffer[..written]);
      }

      throw new FormatException("AnnualDate formatting exceeded buffer capacity.");
   }

   /// <inheritdoc />
   public bool TryFormat(
      Span<char> destination,
      out int charsWritten,
      ReadOnlySpan<char> format = default,
      IFormatProvider? provider = null)
   {
      var pos = 0;

      if (!TimeSpanFormatHelpers.TryWriteChars(destination, ref pos, "--".AsSpan())
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, Month)
          || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, '-')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, Day))
      {
         charsWritten = 0;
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
      var pos = 0;

      if (!TimeSpanFormatHelpers.TryWriteAscii(utf8Destination, ref pos, "--".AsSpan())
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, Month)
          || !TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)'-')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, Day))
      {
         bytesWritten = 0;
         return false;
      }

      bytesWritten = pos;
      return true;
   }

   /// <inheritdoc />
   public static AnnualDate Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static AnnualDate Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      if (TryParse(s, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid ISO-8601 AnnualDate format (expected --MM-DD or MM-DD).");
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out AnnualDate result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out AnnualDate result)
   {
      result = default;
      var offset = 0;

      if (s.Length == 7 && s[0] == '-' && s[1] == '-')
      {
         offset = 2;
      }
      else if (s.Length != 5)
      {
         return false;
      }

      if (s[offset + 2] != '-'
          || !TimeSpanFormatHelpers.TryParseTwoDigits(s, offset, out var month)
          || !TimeSpanFormatHelpers.TryParseTwoDigits(s, offset + 3, out var day))
      {
         return false;
      }

      if (month < 1 || month > 12 || day < 1 || day > IsoCalendarMath.DaysInMonth(2000, month))
      {
         return false;
      }

      result = new AnnualDate(month, day);
      return true;
   }

   /// <inheritdoc />
   public static AnnualDate Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 AnnualDate format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out AnnualDate result)
   {
      result = default;

      if (utf8Text.Length is not (5 or 7))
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
