using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.DependencyInjection;
using Beskar.Time.Formatting;
using Beskar.Time.Observers;
using Beskar.Time.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;
using MvcJsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

namespace Beskar.Time.AspNetCore;

/// <summary>
/// ASP.NET Core dependency-injection, middleware, JSON configuration, and RFC 9110 HTTP date header extensions for <c>Beskar.Time</c>.
/// </summary>
public static class BeskarTimeAspNetCoreExtensions
{
   extension(BeskarTimeBuilder builder)
   {
      /// <summary>Registers per-request time zone middleware, scoped <see cref="IRequestTimeZoneAccessor"/>, and <c>Beskar.Time</c> HTTP and MVC JSON converters.</summary>
      public BeskarTimeBuilder AddAspNetCore(Action<BeskarTimeAspNetCoreOptions>? configure = null)
      {
         ArgumentNullException.ThrowIfNull(builder);

         var options = new BeskarTimeAspNetCoreOptions();
         configure?.Invoke(options);

         if (!TimeZoneId.IsValidIdentifier(options.DefaultTimeZoneId.AsSpan()))
         {
            throw new ArgumentException($"DefaultTimeZoneId '{options.DefaultTimeZoneId}' is not a valid time zone identifier.", nameof(configure));
         }

         if (!string.IsNullOrEmpty(options.HeaderName) && ContainsControlOrWhitespace(options.HeaderName.AsSpan()))
         {
            throw new ArgumentException("HeaderName must not contain whitespace or control characters.", nameof(configure));
         }

         builder.Services.TryAddSingleton(options);
         builder.Services.TryAddSingleton<BeskarRequestTimeZoneMiddleware>(sp => new BeskarRequestTimeZoneMiddleware(
            sp.GetRequiredService<BeskarTimeAspNetCoreOptions>(),
            sp.GetRequiredService<ITimeZoneProvider>(),
            sp.GetRequiredService<IClock>(),
            sp.GetRequiredService<TimeObserverDispatcher>()));

         builder.Services.TryAddScoped<RequestTimeZoneAccessor>(sp =>
         {
            var opts = sp.GetRequiredService<BeskarTimeAspNetCoreOptions>();
            var provider = sp.GetRequiredService<ITimeZoneProvider>();
            var defaultZone = provider.GetZone(opts.DefaultTimeZoneId);
            return new RequestTimeZoneAccessor(sp.GetRequiredService<IClock>(), defaultZone);
         });

         builder.Services.TryAddScoped<IRequestTimeZoneAccessor>(sp =>
            sp.GetRequiredService<RequestTimeZoneAccessor>());

         builder.Services.AddOptions<HttpJsonOptions>()
            .Configure<ITimeZoneProvider>((jsonOptions, provider) =>
               jsonOptions.SerializerOptions.AddBeskarTimeConverters(provider));

         builder.Services.AddOptions<MvcJsonOptions>()
            .Configure<ITimeZoneProvider>((jsonOptions, provider) =>
               jsonOptions.JsonSerializerOptions.AddBeskarTimeConverters(provider));

         return builder;
      }
   }

   extension(IApplicationBuilder app)
   {
      /// <summary>Adds <see cref="BeskarRequestTimeZoneMiddleware"/> to the ASP.NET Core HTTP pipeline.</summary>
      public IApplicationBuilder UseBeskarRequestTimeZone()
      {
         ArgumentNullException.ThrowIfNull(app);
         return app.UseMiddleware<BeskarRequestTimeZoneMiddleware>();
      }
   }

   extension(HttpResponse response)
   {
      /// <summary>Sets the HTTP <c>Last-Modified</c> header using zero-allocation RFC 9110 IMF-fixdate formatting.</summary>
      public void SetLastModified(Instant instant)
      {
         ArgumentNullException.ThrowIfNull(response);
         response.Headers.LastModified = HttpDateFormat.Format(instant);
      }

      /// <summary>Sets the HTTP <c>Date</c> header using zero-allocation RFC 9110 IMF-fixdate formatting.</summary>
      public void SetDate(Instant instant)
      {
         ArgumentNullException.ThrowIfNull(response);
         response.Headers.Date = HttpDateFormat.Format(instant);
      }

      /// <summary>Sets the HTTP <c>Expires</c> header using zero-allocation RFC 9110 IMF-fixdate formatting.</summary>
      public void SetExpires(Instant instant)
      {
         ArgumentNullException.ThrowIfNull(response);
         response.Headers.Expires = HttpDateFormat.Format(instant);
      }
   }

   extension(HttpRequest request)
   {
      /// <summary>Parses the HTTP <c>If-Modified-Since</c> header as a strict RFC 9110 IMF-fixdate <see cref="Instant"/>.</summary>
      public bool TryGetIfModifiedSince(out Instant instant)
         => TryGetHttpDateHeader(request, "If-Modified-Since", out instant);

      /// <summary>Parses the HTTP <c>If-Unmodified-Since</c> header as a strict RFC 9110 IMF-fixdate <see cref="Instant"/>.</summary>
      public bool TryGetIfUnmodifiedSince(out Instant instant)
         => TryGetHttpDateHeader(request, "If-Unmodified-Since", out instant);

      /// <summary>Returns <see langword="true"/> when a valid <c>If-Modified-Since</c> header indicates <paramref name="resourceLastModifiedUtc"/> has not changed (whole-second RFC 9110 comparison).</summary>
      public bool IsNotModifiedSince(Instant resourceLastModifiedUtc)
         => request.TryGetIfModifiedSince(out var ifModifiedSince)
            && resourceLastModifiedUtc.ToUnixTimeSeconds() <= ifModifiedSince.ToUnixTimeSeconds();
   }

   private static bool TryGetHttpDateHeader(HttpRequest request, string headerName, out Instant instant)
   {
      ArgumentNullException.ThrowIfNull(request);

      if (request.Headers.TryGetValue(headerName, out var values) && values.Count == 1)
      {
         var raw = values[0];

         if (!string.IsNullOrEmpty(raw) && HttpDateFormat.TryParse(raw.AsSpan().Trim(' '), out instant))
         {
            return true;
         }
      }

      instant = default;
      return false;
   }

   private static bool ContainsControlOrWhitespace(ReadOnlySpan<char> value)
   {
      for (var i = 0; i < value.Length; i++)
      {
         var ch = value[i];

         if (ch <= 0x20 || ch >= 0x7F)
         {
            return true;
         }
      }

      return false;
   }
}
