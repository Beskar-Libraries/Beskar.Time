using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Contracts.Serialization;

/// <summary>
/// Reflection-free, zero-allocation UTF-8 JSON converter for <see cref="LocalDateTime"/>.
/// </summary>
public sealed class LocalDateTimeJsonConverter : JsonConverter<LocalDateTime>
{
   /// <inheritdoc />
   public override LocalDateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
   {
      if (reader.TokenType != JsonTokenType.String)
      {
         throw new JsonException("Expected JSON string for LocalDateTime.");
      }

      return ParseCore(ref reader);
   }

   /// <inheritdoc />
   public override void Write(Utf8JsonWriter writer, LocalDateTime value, JsonSerializerOptions options)
   {
      Span<byte> utf8 = stackalloc byte[40];

      if (!value.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new JsonException("Failed to format LocalDateTime as UTF-8.");
      }

      writer.WriteStringValue(utf8[..written]);
   }

   /// <inheritdoc />
   public override LocalDateTime ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
      => ParseCore(ref reader);

   /// <inheritdoc />
   public override void WriteAsPropertyName(Utf8JsonWriter writer, LocalDateTime value, JsonSerializerOptions options)
   {
      Span<byte> utf8 = stackalloc byte[40];

      if (!value.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new JsonException("Failed to format LocalDateTime property name as UTF-8.");
      }

      writer.WritePropertyName(utf8[..written]);
   }

   private static LocalDateTime ParseCore(ref Utf8JsonReader reader)
   {
      if (!reader.HasValueSequence && !reader.ValueIsEscaped)
      {
         if (LocalDateTime.TryParse(reader.ValueSpan, CultureInfo.InvariantCulture, out var fastValue))
         {
            return fastValue;
         }

         throw new JsonException("Invalid ISO-8601 LocalDateTime JSON value.");
      }

      var rawLength = reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length;

      if (rawLength > 40 * 6)
      {
         throw new JsonException("Invalid ISO-8601 LocalDateTime JSON value.");
      }

      var text = reader.GetString();

      if (text is not null && LocalDateTime.TryParse(text, CultureInfo.InvariantCulture, out var value))
      {
         return value;
      }

      throw new JsonException("Invalid ISO-8601 LocalDateTime JSON value.");
   }
}
