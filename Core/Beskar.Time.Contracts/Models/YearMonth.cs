using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Blittable 4-byte ISO-8601 year and month (<c>YYYY-MM</c>) suitable for billing cycles, card expirations, and monthly partitions.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(YearMonthJsonConverter))]
public readonly record struct YearMonth :
   IComparable<YearMonth>,
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<YearMonth>,
   IUtf8SpanParsable<YearMonth>
{
   private const int MaxEncoded = ((TimeConstants.MaxYear - 1) * 12) + 11;

   private readonly int _encoded;

   /// <summary>Minimum supported year-month (<c>0001-01</c>, equal to <see langword="default"/>).</summary>
   public static YearMonth MinValue => default;

   /// <summary>Maximum supported year-month (<c>9999-12</c>).</summary>
   public static YearMonth MaxValue { get; } = new(MaxEncoded);

   /// <summary>Initializes a <see cref="YearMonth"/> from validated year and month components.</summary>
   public YearMonth(int year, int month)
   {
      if (year < TimeConstants.MinYear || year > TimeConstants.MaxYear)
      {
         throw new ArgumentOutOfRangeException(nameof(year), year, "Year must be between 1 and 9999.");
      }

      if (month < 1 || month > 12)
      {
         throw new ArgumentOutOfRangeException(nameof(month), month, "Month must be between 1 and 12.");
      }

      _encoded = ((year - 1) * 12) + (month - 1);
   }

   /// <summary>Initializes a <see cref="YearMonth"/> from year and <see cref="IsoMonth"/>.</summary>
   public YearMonth(int year, IsoMonth month)
      : this(year, (int)month)
   {
   }

   private YearMonth(int encoded)
   {
      _encoded = encoded;
   }

   /// <summary>Gets the calendar year (1..9999).</summary>
   public int Year => (_encoded / 12) + 1;

   /// <summary>Gets the calendar month (1..12).</summary>
   public int Month => (_encoded % 12) + 1;

   /// <summary>Gets the strongly-typed <see cref="IsoMonth"/>.</summary>
   public IsoMonth IsoMonth => (IsoMonth)Month;

   /// <summary>Gets the number of days in this month.</summary>
   public int DaysInMonth => IsoCalendarMath.DaysInMonth(Year, Month);

   /// <summary>Gets the first calendar date of this month.</summary>
   public LocalDate StartDate => new(Year, Month, 1);

   /// <summary>Gets the last calendar date of this month.</summary>
   public LocalDate EndDate => new(Year, Month, DaysInMonth);

   /// <summary>Encodes this year-month as an integer <c>YYYYMM</c> (for example <c>202612</c>).</summary>
   public int ToYearMonthInt() => (Year * 100) + Month;

   /// <summary>Decodes an integer <c>YYYYMM</c> into a <see cref="YearMonth"/>.</summary>
   public static YearMonth FromYearMonthInt(int yyyyMm) => new(yyyyMm / 100, yyyyMm % 100);

   /// <summary>Returns a <see cref="LocalDate"/> on the specified <paramref name="day"/> of this month.</summary>
   public LocalDate OnDayOfMonth(int day) => new(Year, Month, day);

   /// <summary>Returns a <see cref="DateInterval"/> spanning all days of this month.</summary>
   public DateInterval ToDateInterval() => new(StartDate, EndDate);

   /// <summary>Adds calendar months.</summary>
   public YearMonth PlusMonths(int months)
   {
      var next = (long)_encoded + months;

      if (next < 0 || next > MaxEncoded)
      {
         throw new OverflowException("YearMonth addition exceeded 0001-01..9999-12.");
      }

      return new YearMonth((int)next);
   }

   /// <summary>Adds calendar years.</summary>
   public YearMonth PlusYears(int years) => PlusMonths(checked(years * 12));

   /// <summary>Returns the signed month difference between two <see cref="YearMonth"/> values.</summary>
   public static int operator -(YearMonth left, YearMonth right) => left._encoded - right._encoded;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> precedes <paramref name="right"/>.</summary>
   public static bool operator <(YearMonth left, YearMonth right) => left._encoded < right._encoded;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> precedes or equals <paramref name="right"/>.</summary>
   public static bool operator <=(YearMonth left, YearMonth right) => left._encoded <= right._encoded;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> follows <paramref name="right"/>.</summary>
   public static bool operator >(YearMonth left, YearMonth right) => left._encoded > right._encoded;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> follows or equals <paramref name="right"/>.</summary>
   public static bool operator >=(YearMonth left, YearMonth right) => left._encoded >= right._encoded;

   /// <inheritdoc />
   public int CompareTo(YearMonth other) => _encoded.CompareTo(other._encoded);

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

      throw new FormatException("YearMonth formatting exceeded buffer capacity.");
   }

   /// <inheritdoc />
   public bool TryFormat(
      Span<char> destination,
      out int charsWritten,
      ReadOnlySpan<char> format = default,
      IFormatProvider? provider = null)
   {
      var pos = 0;

      if (!TimeSpanFormatHelpers.TryWriteFourDigits(destination, ref pos, Year)
          || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, '-')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, Month))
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

      if (!TimeSpanFormatHelpers.TryWriteFourDigits(utf8Destination, ref pos, Year)
          || !TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)'-')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, Month))
      {
         bytesWritten = 0;
         return false;
      }

      bytesWritten = pos;
      return true;
   }

   /// <inheritdoc />
   public static YearMonth Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static YearMonth Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      if (TryParse(s, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid ISO-8601 YearMonth format (expected YYYY-MM).");
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out YearMonth result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out YearMonth result)
   {
      result = default;

      if (s.Length != 7 || s[4] != '-')
      {
         return false;
      }

      if (!TimeSpanFormatHelpers.TryParseFourDigits(s, 0, out var year)
          || !TimeSpanFormatHelpers.TryParseTwoDigits(s, 5, out var month))
      {
         return false;
      }

      if (year < TimeConstants.MinYear || year > TimeConstants.MaxYear || month < 1 || month > 12)
      {
         return false;
      }

      result = new YearMonth(year, month);
      return true;
   }

   /// <inheritdoc />
   public static YearMonth Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 YearMonth format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out YearMonth result)
   {
      result = default;

      if (utf8Text.Length != 7)
      {
         return false;
      }

      Span<char> chars = stackalloc char[7];

      if (!TimeSpanFormatHelpers.TryCopyAsciiToChars(utf8Text, chars))
      {
         return false;
      }

      return TryParse(chars, provider, out result);
   }
}
