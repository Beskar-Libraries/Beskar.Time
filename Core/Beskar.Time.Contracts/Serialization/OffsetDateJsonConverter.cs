using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Contracts.Serialization;

/// <summary>
/// Reflection-free, zero-allocation UTF-8 JSON converter for <see cref="OffsetDate"/>.
/// </summary>
public sealed class OffsetDateJsonConverter : JsonConverter<OffsetDate>
{
   /// <inheritdoc />
   public override OffsetDate Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
   {
      if (reader.TokenType != JsonTokenType.String)
      {
         throw new JsonException("Expected JSON string for OffsetDate.");
      }

      return ParseCore(ref reader);
   }

   /// <inheritdoc />
   public override void Write(Utf8JsonWriter writer, OffsetDate value, JsonSerializerOptions options)
   {
      Span<byte> utf8 = stackalloc byte[24];

      if (!value.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new JsonException("Failed to format OffsetDate as UTF-8.");
      }

      writer.WriteStringValue(utf8[..written]);
   }

   /// <inheritdoc />
   public override OffsetDate ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
      => ParseCore(ref reader);

   /// <inheritdoc />
   public override void WriteAsPropertyName(Utf8JsonWriter writer, OffsetDate value, JsonSerializerOptions options)
   {
      Span<byte> utf8 = stackalloc byte[24];

      if (!value.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new JsonException("Failed to format OffsetDate property name as UTF-8.");
      }

      writer.WritePropertyName(utf8[..written]);
   }

   private static OffsetDate ParseCore(ref Utf8JsonReader reader)
   {
      if (!reader.HasValueSequence && !reader.ValueIsEscaped)
      {
         if (OffsetDate.TryParse(reader.ValueSpan, CultureInfo.InvariantCulture, out var fastValue))
         {
            return fastValue;
         }

         throw new JsonException("Invalid OffsetDate JSON value.");
      }

      var rawLength = reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length;

      if (rawLength > 24 * 6)
      {
         throw new JsonException("Invalid OffsetDate JSON value.");
      }

      var text = reader.GetString();

      if (text is not null && OffsetDate.TryParse(text, CultureInfo.InvariantCulture, out var value))
      {
         return value;
      }

      throw new JsonException("Invalid OffsetDate JSON value.");
   }
}
