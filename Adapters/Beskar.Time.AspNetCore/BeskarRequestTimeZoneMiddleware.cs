using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Observers;
using Microsoft.AspNetCore.Http;

namespace Beskar.Time.AspNetCore;

/// <summary>
/// ASP.NET Core middleware validating client time zone headers safely against <see cref="ITimeZoneProvider"/>
/// and populating the scoped <see cref="IRequestTimeZoneAccessor"/>.
/// </summary>
public sealed class BeskarRequestTimeZoneMiddleware : IMiddleware
{
   private readonly BeskarTimeAspNetCoreOptions _options;
   private readonly ITimeZoneProvider _provider;
   private readonly IClock _clock;
   private readonly TimeObserverDispatcher _observerDispatcher;
   private readonly DateTimeZone _defaultZone;

   /// <summary>Initializes a new <see cref="BeskarRequestTimeZoneMiddleware"/>.</summary>
   public BeskarRequestTimeZoneMiddleware(
      BeskarTimeAspNetCoreOptions options,
      ITimeZoneProvider provider,
      IClock clock,
      TimeObserverDispatcher observerDispatcher)
   {
      ArgumentNullException.ThrowIfNull(options);
      ArgumentNullException.ThrowIfNull(provider);
      ArgumentNullException.ThrowIfNull(clock);
      ArgumentNullException.ThrowIfNull(observerDispatcher);

      _options = options;
      _provider = provider;
      _clock = clock;
      _observerDispatcher = observerDispatcher;
      _defaultZone = provider.GetZone(options.DefaultTimeZoneId);
   }

   /// <inheritdoc />
   public async Task InvokeAsync(HttpContext context, RequestDelegate next)
   {
      ArgumentNullException.ThrowIfNull(context);
      ArgumentNullException.ThrowIfNull(next);

      var accessor = context.RequestServices.GetService(typeof(RequestTimeZoneAccessor)) as RequestTimeZoneAccessor;
      var extracted = ExtractCandidate(context.Request, out var ambiguousInput);

      if (ambiguousInput)
      {
         await HandleInvalidAsync(context, accessor, "<multiple>", "Multiple conflicting time zone values were supplied.", next).ConfigureAwait(false);
         return;
      }

      if (extracted is null)
      {
         accessor?.SetZone(_defaultZone, fromRequest: false);
         await next(context).ConfigureAwait(false);
         return;
      }

      var trimmed = extracted.AsSpan().Trim(' ');
      var resolved = _provider.TryGetZone(trimmed);

      if (resolved.HasValue)
      {
         accessor?.SetZone(resolved.Success, fromRequest: true);
         await next(context).ConfigureAwait(false);
         return;
      }

      var safeId = SanitizeForTelemetry(trimmed);
      await HandleInvalidAsync(context, accessor, safeId, resolved.Error.Message, next).ConfigureAwait(false);
   }

   private async Task HandleInvalidAsync(
      HttpContext context,
      RequestTimeZoneAccessor? accessor,
      string safeId,
      string errorMessage,
      RequestDelegate next)
   {
      await _observerDispatcher.DispatchAsync(new TimeEvent(
         Operation: TimeOperationKind.RequestTimeZoneResolution,
         Succeeded: false,
         TimestampUtc: _clock.GetCurrentInstant(),
         TimeZoneId: safeId,
         ErrorCode: TimeErrorCode.InvalidTimeZone,
         ErrorMessage: errorMessage,
         Detail: context.Request.Path.Value), context.RequestAborted).ConfigureAwait(false);

      if (_options.RejectInvalidHeaderWithBadRequest)
      {
         context.Response.StatusCode = StatusCodes.Status400BadRequest;
         context.Response.ContentType = "text/plain; charset=utf-8";
         await context.Response.WriteAsync("Invalid time zone header value.", context.RequestAborted).ConfigureAwait(false);
         return;
      }

      accessor?.SetZone(_defaultZone, fromRequest: false);
      await next(context).ConfigureAwait(false);
   }

   private static string SanitizeForTelemetry(ReadOnlySpan<char> value)
   {
      if (value.Length > 64)
      {
         return "<oversized>";
      }

      for (var i = 0; i < value.Length; i++)
      {
         var ch = value[i];

         if (IsUnsafeTelemetryChar(ch) || IsUnpairedSurrogate(value, i))
         {
            return "<invalid-control-chars>";
         }
      }

      return new string(value);
   }

   private static bool IsUnsafeTelemetryChar(char ch)
      => ch < 0x20
         || (ch >= 0x7F && ch <= 0x9F)
         || ch is '\u2028' or '\u2029' or '\u200E' or '\u200F' or '\u061C'
         || (ch >= '\u202A' && ch <= '\u202E')
         || (ch >= '\u2066' && ch <= '\u2069');

   private static bool IsUnpairedSurrogate(ReadOnlySpan<char> value, int index)
   {
      var ch = value[index];

      if (char.IsHighSurrogate(ch))
      {
         return index + 1 >= value.Length || !char.IsLowSurrogate(value[index + 1]);
      }

      if (char.IsLowSurrogate(ch))
      {
         return index == 0 || !char.IsHighSurrogate(value[index - 1]);
      }

      return false;
   }

   private static bool IsEmptyOrAsciiSpaces(string? value)
   {
      if (string.IsNullOrEmpty(value))
      {
         return true;
      }

      for (var i = 0; i < value.Length; i++)
      {
         if (value[i] != ' ')
         {
            return false;
         }
      }

      return true;
   }

   private string? ExtractCandidate(HttpRequest request, out bool ambiguous)
   {
      ambiguous = false;

      if (!string.IsNullOrEmpty(_options.HeaderName)
          && request.Headers.TryGetValue(_options.HeaderName, out var headerValues)
          && headerValues.Count > 0)
      {
         if (headerValues.Count > 1)
         {
            ambiguous = true;
            return null;
         }

         var value = headerValues[0];

         if (!IsEmptyOrAsciiSpaces(value))
         {
            return value;
         }
      }

      if (!string.IsNullOrEmpty(_options.QueryParameterName)
          && request.Query.TryGetValue(_options.QueryParameterName, out var queryValues)
          && queryValues.Count > 0)
      {
         if (queryValues.Count > 1)
         {
            ambiguous = true;
            return null;
         }

         var value = queryValues[0];

         if (!IsEmptyOrAsciiSpaces(value))
         {
            return value;
         }
      }

      return null;
   }
}
