using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Contracts.Serialization;

/// <summary>
/// Reflection-free, zero-allocation UTF-8 JSON converter for <see cref="DateInterval"/> using ISO-8601 <c>YYYY-MM-DD/YYYY-MM-DD</c>.
/// </summary>
public sealed class DateIntervalJsonConverter : JsonConverter<DateInterval>
{
   /// <inheritdoc />
   public override DateInterval Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
   {
      if (reader.TokenType != JsonTokenType.String)
      {
         throw new JsonException("Expected JSON string for DateInterval.");
      }

      return ParseCore(ref reader);
   }

   /// <inheritdoc />
   public override void Write(Utf8JsonWriter writer, DateInterval value, JsonSerializerOptions options)
   {
      Span<byte> utf8 = stackalloc byte[24];

      if (!value.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new JsonException("Failed to format DateInterval as UTF-8.");
      }

      writer.WriteStringValue(utf8[..written]);
   }

   /// <inheritdoc />
   public override DateInterval ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
      => ParseCore(ref reader);

   /// <inheritdoc />
   public override void WriteAsPropertyName(Utf8JsonWriter writer, DateInterval value, JsonSerializerOptions options)
   {
      Span<byte> utf8 = stackalloc byte[24];

      if (!value.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new JsonException("Failed to format DateInterval property name as UTF-8.");
      }

      writer.WritePropertyName(utf8[..written]);
   }

   private static DateInterval ParseCore(ref Utf8JsonReader reader)
   {
      if (!reader.HasValueSequence && !reader.ValueIsEscaped)
      {
         if (DateInterval.TryParse(reader.ValueSpan, CultureInfo.InvariantCulture, out var fastValue))
         {
            return fastValue;
         }

         throw new JsonException("Invalid ISO-8601 DateInterval JSON value.");
      }

      var rawLength = reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length;

      if (rawLength > 21 * 6)
      {
         throw new JsonException("Invalid ISO-8601 DateInterval JSON value.");
      }

      var text = reader.GetString();

      if (text is not null && DateInterval.TryParse(text, CultureInfo.InvariantCulture, out var value))
      {
         return value;
      }

      throw new JsonException("Invalid ISO-8601 DateInterval JSON value.");
   }
}
