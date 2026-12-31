using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Formatting;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Serialization;

/// <summary>
/// Reflection-free, zero-allocation UTF-8 JSON converter for <see cref="ZonedDateTime"/> using strict RFC 9557 IXDTF syntax.
/// </summary>
public sealed class ZonedDateTimeJsonConverter : JsonConverter<ZonedDateTime>
{
   private readonly ITimeZoneProvider _provider;

   /// <summary>Initializes a new <see cref="ZonedDateTimeJsonConverter"/> using the default system provider.</summary>
   public ZonedDateTimeJsonConverter()
      : this(DateTimeZoneProviders.Default)
   {
   }

   /// <summary>Initializes a new <see cref="ZonedDateTimeJsonConverter"/> using an explicit <see cref="ITimeZoneProvider"/>.</summary>
   public ZonedDateTimeJsonConverter(ITimeZoneProvider provider)
   {
      ArgumentNullException.ThrowIfNull(provider);
      _provider = provider;
   }

   /// <inheritdoc />
   public override ZonedDateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
   {
      if (reader.TokenType != JsonTokenType.String)
      {
         throw new JsonException("Expected JSON string for ZonedDateTime.");
      }

      return ParseCore(ref reader);
   }

   /// <inheritdoc />
   public override void Write(Utf8JsonWriter writer, ZonedDateTime value, JsonSerializerOptions options)
   {
      Span<byte> utf8 = stackalloc byte[200];

      if (!value.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new JsonException("Failed to format ZonedDateTime as UTF-8.");
      }

      writer.WriteStringValue(utf8[..written]);
   }

   /// <inheritdoc />
   public override ZonedDateTime ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
      => ParseCore(ref reader);

   /// <inheritdoc />
   public override void WriteAsPropertyName(Utf8JsonWriter writer, ZonedDateTime value, JsonSerializerOptions options)
   {
      Span<byte> utf8 = stackalloc byte[200];

      if (!value.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new JsonException("Failed to format ZonedDateTime property name as UTF-8.");
      }

      writer.WritePropertyName(utf8[..written]);
   }

   private ZonedDateTime ParseCore(ref Utf8JsonReader reader)
   {
      if (!reader.HasValueSequence
          && !reader.ValueIsEscaped
          && ZonedDateTimeFormat.TryParse(reader.ValueSpan, out var fastValue, _provider))
      {
         return fastValue;
      }

      var text = reader.GetString();

      if (text is not null)
      {
         var parsed = ZonedDateTimeFormat.TryParseResult(text.AsSpan(), _provider);

         if (parsed.HasValue)
         {
            return parsed.Success;
         }

         throw new JsonException(parsed.Error.Message);
      }

      throw new JsonException("Invalid RFC 9557 ZonedDateTime JSON value.");
   }
}
