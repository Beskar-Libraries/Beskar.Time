using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Contracts.Serialization;

/// <summary>
/// Reflection-free, zero-allocation UTF-8 JSON converter for <see cref="OffsetDateTime"/> using RFC 3339 format.
/// </summary>
public sealed class OffsetDateTimeJsonConverter : JsonConverter<OffsetDateTime>
{
   /// <inheritdoc />
   public override OffsetDateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
   {
      if (reader.TokenType != JsonTokenType.String)
      {
         throw new JsonException("Expected JSON string for OffsetDateTime.");
      }

      return ParseCore(ref reader);
   }

   /// <inheritdoc />
   public override void Write(Utf8JsonWriter writer, OffsetDateTime value, JsonSerializerOptions options)
   {
      Span<byte> utf8 = stackalloc byte[48];

      if (!value.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new JsonException("Failed to format OffsetDateTime as UTF-8.");
      }

      writer.WriteStringValue(utf8[..written]);
   }

   /// <inheritdoc />
   public override OffsetDateTime ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
      => ParseCore(ref reader);

   /// <inheritdoc />
   public override void WriteAsPropertyName(Utf8JsonWriter writer, OffsetDateTime value, JsonSerializerOptions options)
   {
      Span<byte> utf8 = stackalloc byte[48];

      if (!value.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new JsonException("Failed to format OffsetDateTime property name as UTF-8.");
      }

      writer.WritePropertyName(utf8[..written]);
   }

   private static OffsetDateTime ParseCore(ref Utf8JsonReader reader)
   {
      if (!reader.HasValueSequence && !reader.ValueIsEscaped)
      {
         if (OffsetDateTime.TryParse(reader.ValueSpan, CultureInfo.InvariantCulture, out var fastValue))
         {
            return fastValue;
         }

         throw new JsonException("Invalid RFC 3339 OffsetDateTime JSON value.");
      }

      var rawLength = reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length;

      if (rawLength > 48 * 6)
      {
         throw new JsonException("Invalid RFC 3339 OffsetDateTime JSON value.");
      }

      var text = reader.GetString();

      if (text is not null && OffsetDateTime.TryParse(text, CultureInfo.InvariantCulture, out var value))
      {
         return value;
      }

      throw new JsonException("Invalid RFC 3339 OffsetDateTime JSON value.");
   }
}
