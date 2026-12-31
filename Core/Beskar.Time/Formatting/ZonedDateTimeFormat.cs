using System.Globalization;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Formatting;

/// <summary>
/// Strict RFC 9557 (IXDTF) parser and formatter for <see cref="ZonedDateTime"/> values
/// such as <c>2026-12-31T18:41:34+01:00[Europe/Berlin]</c>, failing closed if the wire offset disagrees with the time zone at that instant.
/// </summary>
public static class ZonedDateTimeFormat
{
   /// <summary>Formats <paramref name="value"/> using canonical RFC 9557 syntax.</summary>
   public static string Format(ZonedDateTime value, string? format = "G")
      => value.ToString(format, CultureInfo.InvariantCulture);

   /// <summary>Parses a strict RFC 9557 string into a <see cref="ZonedDateTime"/>.</summary>
   public static ZonedDateTime Parse(string input, ITimeZoneProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(input);
      return Parse(input.AsSpan(), provider);
   }

   /// <summary>Parses a strict RFC 9557 span into a <see cref="ZonedDateTime"/>.</summary>
   public static ZonedDateTime Parse(ReadOnlySpan<char> input, ITimeZoneProvider? provider = null)
   {
      var result = TryParseResult(input, provider);

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new FormatException(result.Error.Message);
   }

   /// <summary>Attempts to parse a strict RFC 9557 string into a <see cref="ZonedDateTime"/>.</summary>
   public static bool TryParse(ReadOnlySpan<char> input, out ZonedDateTime result, ITimeZoneProvider? provider = null)
   {
      var parsed = TryParseResult(input, provider);

      if (parsed.HasValue)
      {
         result = parsed.Success;
         return true;
      }

      result = default;
      return false;
   }

   /// <summary>Attempts to parse a UTF-8 RFC 9557 value into a <see cref="ZonedDateTime"/>.</summary>
   public static bool TryParse(ReadOnlySpan<byte> utf8Input, out ZonedDateTime result, ITimeZoneProvider? provider = null)
   {
      result = default;

      if (utf8Input.IsEmpty || utf8Input.Length > 200)
      {
         return false;
      }

      Span<char> chars = stackalloc char[utf8Input.Length];

      for (var i = 0; i < utf8Input.Length; i++)
      {
         if (utf8Input[i] >= 0x80)
         {
            return false;
         }

         chars[i] = (char)utf8Input[i];
      }

      return TryParse(chars, out result, provider);
   }

   /// <summary>Parses a strict RFC 9557 string returning detailed <see cref="TimeError"/> diagnostics on failure.</summary>
   public static Result<ZonedDateTime, TimeError> TryParseResult(
      ReadOnlySpan<char> input,
      ITimeZoneProvider? provider = null)
   {
      if (input.IsEmpty || input.Length > 200)
      {
         return new Result<ZonedDateTime, TimeError>(TimeError.InvalidFormat("RFC 9557 ZonedDateTime text is empty or oversized."));
      }

      var openBracket = input.IndexOf('[');

      if (openBracket <= 0 || input[^1] != ']')
      {
         return new Result<ZonedDateTime, TimeError>(TimeError.InvalidFormat("RFC 9557 ZonedDateTime must include a bracketed '[TimeZoneId]' suffix."));
      }

      var offsetPart = input[..openBracket];
      var zoneSpan = input[(openBracket + 1)..^1];

      if (zoneSpan.IsEmpty)
      {
         return new Result<ZonedDateTime, TimeError>(TimeError.InvalidTimeZone("Bracketed time zone identifier cannot be empty."));
      }

      var parsedOffset = OffsetDateTime.TryParseResult(offsetPart);

      if (parsedOffset.Failed)
      {
         return new Result<ZonedDateTime, TimeError>(parsedOffset.Error);
      }

      var instantResult = parsedOffset.Success.TryToInstant();

      if (instantResult.Failed)
      {
         return new Result<ZonedDateTime, TimeError>(instantResult.Error);
      }

      var activeProvider = provider ?? DateTimeZoneProviders.Default;
      var zoneResult = activeProvider.TryGetZone(zoneSpan);

      if (zoneResult.Failed)
      {
         return new Result<ZonedDateTime, TimeError>(zoneResult.Error);
      }

      var zone = zoneResult.Success;
      var instant = instantResult.Success;
      var expectedOffset = zone.GetUtcOffset(instant);

      if (expectedOffset != parsedOffset.Success.Offset)
      {
         return new Result<ZonedDateTime, TimeError>(TimeError.ZoneMismatch(
            $"Wire offset '{parsedOffset.Success.Offset.ToString("G", CultureInfo.InvariantCulture)}' disagrees with zone '{zone.Id}' offset '{expectedOffset.ToString("G", CultureInfo.InvariantCulture)}' at instant '{instant.ToString("G", CultureInfo.InvariantCulture)}'.",
            zone.Id));
      }

      return new Result<ZonedDateTime, TimeError>(new ZonedDateTime(instant, zone));
   }
}
