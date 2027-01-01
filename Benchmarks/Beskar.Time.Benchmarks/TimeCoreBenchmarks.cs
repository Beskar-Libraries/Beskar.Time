using System.Buffers;
using System.Globalization;
using System.Text.Json;
using BenchmarkDotNet.Attributes;
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.Formatting;
using Beskar.Time.Serialization;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Benchmarks;

/// <summary>
/// Core hot-path micro-benchmarks for clocks, value-type arithmetic, UTF-8 formatting/parsing, RFC 9557, HTTP dates, and NativeAOT JSON.
/// </summary>
[MemoryDiagnoser]
public class TimeCoreBenchmarks
{
   private readonly Instant _instant = Instant.FromUtc(2026, 12, 31, 17, 41, 34, 123, 456, 789);
   private readonly Duration _duration = 2.Hours() + 15.Minutes() + 30.Seconds();
   private readonly LocalDate _localDate = new(2026, 12, 31);
   private readonly ITimeZoneProvider _provider = DateTimeZoneProviders.System;
   private readonly ZonedDateTime _zoned;

   private readonly byte[] _utf8Instant = "2026-12-31T17:41:34.123456789Z"u8.ToArray();
   private readonly byte[] _utf8HttpDate = "Thu, 31 Dec 2026 17:41:34 GMT"u8.ToArray();
   private readonly byte[] _utf8Zoned = "2026-12-31T18:41:34.123456789+01:00[Europe/Berlin]"u8.ToArray();
   private readonly byte[] _utf8ZonedJson;

   private readonly ArrayBufferWriter<byte> _jsonBuffer = new(256);
   private readonly Utf8JsonWriter _jsonWriter;

   /// <summary>Initializes benchmark fixtures and pre-warms time zone caches.</summary>
   public TimeCoreBenchmarks()
   {
      var berlin = _provider.GetZone("Europe/Berlin");
      _zoned = _instant.InZone(berlin);
      _utf8ZonedJson = JsonSerializer.SerializeToUtf8Bytes(_zoned, TimeJsonSerializerContext.Default.ZonedDateTime);
      _jsonWriter = new Utf8JsonWriter(_jsonBuffer);
   }

   /// <summary>Disposes reusable benchmark writers.</summary>
   [GlobalCleanup]
   public void Cleanup() => _jsonWriter.Dispose();

   /// <summary>BCL baseline reading <see cref="DateTimeOffset.UtcNow"/>.</summary>
   [Benchmark(Baseline = true)]
   public DateTimeOffset BclDateTimeOffsetUtcNow() => DateTimeOffset.UtcNow;

   /// <summary>Reads current UTC <see cref="Instant"/> from <see cref="SystemClock"/>.</summary>
   [Benchmark]
   public Instant SystemClockGetCurrentInstant() => SystemClock.Instance.GetCurrentInstant();

   /// <summary>Reads cached UTC <see cref="Instant"/> from lock-free <see cref="CoarseClock.Shared"/>.</summary>
   [Benchmark]
   public Instant CoarseClockGetCurrentInstant() => CoarseClock.Shared.GetCurrentInstant();

   /// <summary>Reads raw cached UTC Unix ticks via a single atomic load from <see cref="CoarseClock.Shared"/>.</summary>
   [Benchmark]
   public long CoarseClockCurrentUnixTimeTicks() => CoarseClock.Shared.CurrentUnixTimeTicks;

   /// <summary>Benchmarks checked nanosecond <see cref="Instant"/> + <see cref="Duration"/> addition.</summary>
   [Benchmark]
   public Instant InstantPlusDuration() => _instant + _duration;

   /// <summary>Benchmarks O(1) Gregorian civil decomposition from day number.</summary>
   [Benchmark]
   public int LocalDateDeconstruct()
   {
      _localDate.Deconstruct(out var year, out var month, out var day);
      return year + month + day;
   }

   /// <summary>Benchmarks calendar month addition with end-of-month clamping.</summary>
   [Benchmark]
   public LocalDate LocalDatePlusMonths() => _localDate.PlusMonths(2);

   /// <summary>Benchmarks zero-allocation UTF-8 RFC 3339 <see cref="Instant"/> formatting.</summary>
   [Benchmark]
   public int InstantTryFormatUtf8()
   {
      Span<byte> dest = stackalloc byte[40];
      return _instant.TryFormat(dest, out var written, "G".AsSpan(), CultureInfo.InvariantCulture) ? written : 0;
   }

   /// <summary>Benchmarks zero-allocation UTF-8 RFC 3339 <see cref="Instant"/> parsing.</summary>
   [Benchmark]
   public Instant InstantTryParseUtf8()
      => Instant.TryParse(_utf8Instant, CultureInfo.InvariantCulture, out var parsed) ? parsed : default;

   /// <summary>Benchmarks direct zero-allocation UTF-8 RFC 9110 HTTP date formatting.</summary>
   [Benchmark]
   public int HttpDateTryFormatUtf8()
   {
      Span<byte> dest = stackalloc byte[HttpDateFormat.ImfFixdateLength];
      return HttpDateFormat.TryFormat(_instant, dest, out var written) ? written : 0;
   }

   /// <summary>Benchmarks direct zero-allocation UTF-8 RFC 9110 HTTP date parsing.</summary>
   [Benchmark]
   public Instant HttpDateTryParseUtf8()
      => HttpDateFormat.TryParse(_utf8HttpDate, out var parsed) ? parsed : default;

   /// <summary>Benchmarks zero-allocation UTF-8 RFC 9557 <see cref="ZonedDateTime"/> parsing against cached zone lookup.</summary>
   [Benchmark]
   public ZonedDateTime ZonedDateTimeTryParseRfc9557Utf8()
      => ZonedDateTimeFormat.TryParse(_utf8Zoned, out var parsed, _provider) ? parsed : default;

   /// <summary>Benchmarks NativeAOT JSON serialization of <see cref="ZonedDateTime"/> into a reusable buffer.</summary>
   [Benchmark]
   public int ZonedDateTimeJsonSerializeAot()
   {
      _jsonBuffer.ResetWrittenCount();
      _jsonWriter.Reset(_jsonBuffer);
      JsonSerializer.Serialize(_jsonWriter, _zoned, TimeJsonSerializerContext.Default.ZonedDateTime);
      _jsonWriter.Flush();
      return _jsonBuffer.WrittenCount;
   }

   /// <summary>Benchmarks NativeAOT JSON deserialization of <see cref="ZonedDateTime"/> from UTF-8 bytes.</summary>
   [Benchmark]
   public ZonedDateTime ZonedDateTimeJsonDeserializeAot()
      => JsonSerializer.Deserialize(_utf8ZonedJson, TimeJsonSerializerContext.Default.ZonedDateTime);
}
