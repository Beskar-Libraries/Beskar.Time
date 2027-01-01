using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Contracts.Serialization;

/// <summary>
/// Reflection-free, NativeAOT UTF-8 JSON converter for <see cref="Interval"/> supporting both object (<c>{start,end}</c>) and ISO-8601 string (<c>start/end</c>) representations.
/// </summary>
public sealed class IntervalJsonConverter : JsonConverter<Interval>
{
   /// <inheritdoc />
   public override Interval Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
   {
      if (reader.TokenType == JsonTokenType.String)
      {
         return ParseStringCore(ref reader);
      }

      if (reader.TokenType != JsonTokenType.StartObject)
      {
         throw new JsonException("Expected JSON object or string for Interval.");
      }

      Instant? objStart = null;
      Instant? objEnd = null;

      while (reader.Read())
      {
         if (reader.TokenType == JsonTokenType.EndObject)
         {
            if (objStart.HasValue && objEnd.HasValue && objStart.Value > objEnd.Value)
            {
               throw new JsonException("Interval start must not follow end.");
            }

            return new Interval(objStart, objEnd);
         }

         if (reader.TokenType != JsonTokenType.PropertyName)
         {
            throw new JsonException("Expected property name in Interval JSON object.");
         }

         if (reader.ValueTextEquals("start"u8) || reader.ValueTextEquals("Start"u8))
         {
            if (!reader.Read())
            {
               throw new JsonException("Unexpected end of JSON while reading Interval start.");
            }

            objStart = ReadNullableInstant(ref reader);
         }
         else if (reader.ValueTextEquals("end"u8) || reader.ValueTextEquals("End"u8))
         {
            if (!reader.Read())
            {
               throw new JsonException("Unexpected end of JSON while reading Interval end.");
            }

            objEnd = ReadNullableInstant(ref reader);
         }
         else
         {
            if (!reader.Read())
            {
               throw new JsonException("Unexpected end of JSON while skipping unknown Interval property.");
            }

            reader.Skip();
         }
      }

      throw new JsonException("Unexpected end of JSON while reading Interval.");
   }

   /// <inheritdoc />
   public override void Write(Utf8JsonWriter writer, Interval value, JsonSerializerOptions options)
   {
      writer.WriteStartObject();

      if (value.Start.HasValue)
      {
         Span<byte> startUtf8 = stackalloc byte[40];

         if (!value.Start.Value.TryFormat(startUtf8, out var sw, "G".AsSpan(), CultureInfo.InvariantCulture))
         {
            throw new JsonException("Failed to format Interval.Start.");
         }

         writer.WriteString("start"u8, startUtf8[..sw]);
      }
      else
      {
         writer.WriteNull("start"u8);
      }

      if (value.End.HasValue)
      {
         Span<byte> endUtf8 = stackalloc byte[40];

         if (!value.End.Value.TryFormat(endUtf8, out var ew, "G".AsSpan(), CultureInfo.InvariantCulture))
         {
            throw new JsonException("Failed to format Interval.End.");
         }

         writer.WriteString("end"u8, endUtf8[..ew]);
      }
      else
      {
         writer.WriteNull("end"u8);
      }

      writer.WriteEndObject();
   }

   /// <inheritdoc />
   public override Interval ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
      => ParseStringCore(ref reader);

   /// <inheritdoc />
   public override void WriteAsPropertyName(Utf8JsonWriter writer, Interval value, JsonSerializerOptions options)
   {
      Span<byte> utf8 = stackalloc byte[96];

      if (!value.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
      {
         throw new JsonException("Failed to format Interval property name as UTF-8.");
      }

      writer.WritePropertyName(utf8[..written]);
   }

   private static Interval ParseStringCore(ref Utf8JsonReader reader)
   {
      if (!reader.HasValueSequence && !reader.ValueIsEscaped)
      {
         if (Interval.TryParse(reader.ValueSpan, CultureInfo.InvariantCulture, out var fastInterval))
         {
            return fastInterval;
         }

         throw new JsonException("Invalid ISO-8601 Interval JSON value.");
      }

      var rawLength = reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length;

      if (rawLength > 100 * 6)
      {
         throw new JsonException("Invalid ISO-8601 Interval JSON value.");
      }

      var text = reader.GetString();

      if (text is null)
      {
         throw new JsonException("Interval string cannot be null.");
      }

      var parsed = Interval.TryParseResult(text.AsSpan());

      if (parsed.HasValue)
      {
         return parsed.Success;
      }

      throw new JsonException(parsed.Error.Message);
   }

   private static Instant? ReadNullableInstant(ref Utf8JsonReader reader)
   {
      if (reader.TokenType == JsonTokenType.Null)
      {
         return null;
      }

      if (reader.TokenType != JsonTokenType.String)
      {
         throw new JsonException("Interval endpoint must be an ISO-8601 string or null.");
      }

      if (!reader.HasValueSequence && !reader.ValueIsEscaped)
      {
         if (Instant.TryParse(reader.ValueSpan, CultureInfo.InvariantCulture, out var fastValue))
         {
            return fastValue;
         }

         throw new JsonException("Invalid ISO-8601 instant in Interval endpoint.");
      }

      var rawLength = reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length;

      if (rawLength > 64 * 6)
      {
         throw new JsonException("Invalid ISO-8601 instant in Interval endpoint.");
      }

      var text = reader.GetString();

      if (text is not null && Instant.TryParse(text, CultureInfo.InvariantCulture, out var parsed))
      {
         return parsed;
      }

      throw new JsonException("Invalid ISO-8601 instant in Interval endpoint.");
   }
}
