namespace Beskar.Time.AspNetCore;

/// <summary>
/// Options controlling per-request time zone resolution in <see cref="BeskarRequestTimeZoneMiddleware"/>.
/// </summary>
public sealed class BeskarTimeAspNetCoreOptions
{
   /// <summary>Gets or sets the HTTP request header inspected for a client time zone identifier (defaults to <c>X-Time-Zone</c>).</summary>
   public string HeaderName { get; set; } = "X-Time-Zone";

   /// <summary>Gets or sets an optional query string parameter inspected when the header is absent (disabled by default).</summary>
   public string? QueryParameterName { get; set; }

   /// <summary>Gets or sets the fallback canonical time zone identifier used when no header is supplied (defaults to <c>UTC</c>).</summary>
   public string DefaultTimeZoneId { get; set; } = "UTC";

   /// <summary>Gets or sets whether malformed or unrecognized time zone headers return HTTP 400 instead of falling back to <see cref="DefaultTimeZoneId"/>.</summary>
   public bool RejectInvalidHeaderWithBadRequest { get; set; }
}
