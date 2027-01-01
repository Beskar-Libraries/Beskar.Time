using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Contracts.Serialization;

/// <summary>
/// Reflection-free, zero-allocation UTF-8 JSON converter for <see cref="AnnualDate"/> using ISO-8601 <c>--MM-DD</c>.
/// </summary>
public sealed class AnnualDateJsonConverter : JsonConverter<AnnualDate>
{
   /// <inheritdoc />
   public override AnnualDate Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
   {
      if (reader.TokenType != JsonTokenType.String)
      {
         throw new JsonException("Expected JSON string for AnnualDate.");
      }

      return ParseCore(ref reader);
   }

   /// <inheritdoc />
   public override void Write(Utf8JsonWriter writer, AnnualDate value, JsonSerializerOptions options)
   {
      Span<byte> utf8 = stackalloc byte[8];

      if (!value.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new JsonException("Failed to format AnnualDate as UTF-8.");
      }

      writer.WriteStringValue(utf8[..written]);
   }

   /// <inheritdoc />
   public override AnnualDate ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
      => ParseCore(ref reader);

   /// <inheritdoc />
   public override void WriteAsPropertyName(Utf8JsonWriter writer, AnnualDate value, JsonSerializerOptions options)
   {
      Span<byte> utf8 = stackalloc byte[8];

      if (!value.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new JsonException("Failed to format AnnualDate property name as UTF-8.");
      }

      writer.WritePropertyName(utf8[..written]);
   }

   private static AnnualDate ParseCore(ref Utf8JsonReader reader)
   {
      if (!reader.HasValueSequence && !reader.ValueIsEscaped)
      {
         if (AnnualDate.TryParse(reader.ValueSpan, CultureInfo.InvariantCulture, out var fastValue))
         {
            return fastValue;
         }

         throw new JsonException("Invalid ISO-8601 AnnualDate JSON value.");
      }

      var rawLength = reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length;

      if (rawLength > 7 * 6)
      {
         throw new JsonException("Invalid ISO-8601 AnnualDate JSON value.");
      }

      var text = reader.GetString();

      if (text is not null && AnnualDate.TryParse(text, CultureInfo.InvariantCulture, out var value))
      {
         return value;
      }

      throw new JsonException("Invalid ISO-8601 AnnualDate JSON value.");
   }
}
