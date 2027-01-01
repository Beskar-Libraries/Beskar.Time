using System.Globalization;
using System.Text.Json.Serialization;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Validated canonical time zone identifier (for example <c>UTC</c>, <c>Europe/Berlin</c>, or <c>America/New_York</c>).
/// </summary>
[JsonConverter(typeof(TimeZoneIdJsonConverter))]
public readonly record struct TimeZoneId :
   IComparable<TimeZoneId>,
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<TimeZoneId>,
   IUtf8SpanParsable<TimeZoneId>
{
   /// <summary>Maximum allowed identifier length.</summary>
   public const int MaxLength = 128;

   private readonly string? _value;

   /// <summary>Canonical UTC time zone identifier.</summary>
   public static TimeZoneId Utc { get; } = new("UTC", validated: true);

   /// <summary>Initializes a validated <see cref="TimeZoneId"/>.</summary>
   public TimeZoneId(string value)
   {
      ArgumentNullException.ThrowIfNull(value);

      if (!IsValidIdentifier(value.AsSpan()))
      {
         throw new ArgumentException($"'{value}' is not a valid time zone identifier.", nameof(value));
      }

      _value = value;
   }

   private TimeZoneId(string value, bool validated)
   {
      _ = validated;
      _value = value;
   }

   /// <summary>Gets the canonical identifier string (defaults to <c>UTC</c> for <see langword="default"/>).</summary>
   public string Value => _value ?? "UTC";

   /// <summary>Gets whether this identifier explicitly specifies a value (as opposed to uninitialized default).</summary>
   public bool HasExplicitValue => _value is not null;

   /// <summary>Returns <see langword="true"/> if <paramref name="candidate"/> contains syntactically valid ASCII time zone characters.</summary>
   public static bool IsValidIdentifier(ReadOnlySpan<char> candidate)
   {
      if (candidate.IsEmpty || candidate.Length > MaxLength)
      {
         return false;
      }

      if (candidate[0] == '/' || candidate[^1] == '/' || candidate[0] == ' ' || candidate[^1] == ' ')
      {
         return false;
      }

      for (var i = 0; i < candidate.Length; i++)
      {
         var ch = candidate[i];

         var allowed = (ch is >= 'A' and <= 'Z')
            || (ch is >= 'a' and <= 'z')
            || (ch is >= '0' and <= '9')
            || ch is '/' or '_' or '-' or '+' or ':' or '.' or ' ';

         if (!allowed)
         {
            return false;
         }

         if ((ch == '.' && i + 1 < candidate.Length && candidate[i + 1] == '.')
             || (ch == '/' && i + 1 < candidate.Length && candidate[i + 1] == '/'))
         {
            return false;
         }

         if (ch == '.'
             && (i == 0 || candidate[i - 1] == '/')
             && (i + 1 == candidate.Length || candidate[i + 1] == '/'))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Attempts to create a <see cref="TimeZoneId"/> without throwing.</summary>
   public static Result<TimeZoneId, TimeError> TryCreate(ReadOnlySpan<char> candidate)
   {
      if (!IsValidIdentifier(candidate))
      {
         return new Result<TimeZoneId, TimeError>(TimeError.InvalidTimeZone("Time zone identifier is empty, exceeds 128 characters, or contains disallowed characters."));
      }

      if (candidate.SequenceEqual("UTC".AsSpan()))
      {
         return new Result<TimeZoneId, TimeError>(Utc);
      }

      return new Result<TimeZoneId, TimeError>(new TimeZoneId(new string(candidate), validated: true));
   }

   /// <inheritdoc />
   public int CompareTo(TimeZoneId other)
      => string.CompareOrdinal(Value, other.Value);

   /// <inheritdoc />
   public bool Equals(TimeZoneId other)
      => string.Equals(Value, other.Value, StringComparison.Ordinal);

   /// <inheritdoc />
   public override int GetHashCode()
      => StringComparer.Ordinal.GetHashCode(Value);

   /// <inheritdoc />
   public override string ToString() => Value;

   /// <inheritdoc />
   public string ToString(string? format, IFormatProvider? formatProvider) => Value;

   /// <inheritdoc />
   public bool TryFormat(
      Span<char> destination,
      out int charsWritten,
      ReadOnlySpan<char> format = default,
      IFormatProvider? provider = null)
   {
      var text = Value.AsSpan();

      if (destination.Length < text.Length)
      {
         charsWritten = 0;
         return false;
      }

      text.CopyTo(destination);
      charsWritten = text.Length;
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

      if (!TimeSpanFormatHelpers.TryWriteAscii(utf8Destination, ref pos, Value.AsSpan()))
      {
         bytesWritten = 0;
         return false;
      }

      bytesWritten = pos;
      return true;
   }

   /// <inheritdoc />
   public static TimeZoneId Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static TimeZoneId Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      var created = TryCreate(s);

      if (created.HasValue)
      {
         return created.Success;
      }

      throw new FormatException(created.Error.Message);
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out TimeZoneId result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TimeZoneId result)
   {
      var created = TryCreate(s);

      if (created.HasValue)
      {
         result = created.Success;
         return true;
      }

      result = default;
      return false;
   }

   /// <inheritdoc />
   public static TimeZoneId Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var value))
      {
         return value;
      }

      throw new FormatException("Invalid UTF-8 time zone identifier.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out TimeZoneId result)
   {
      result = default;

      if (utf8Text.IsEmpty || utf8Text.Length > MaxLength)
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
