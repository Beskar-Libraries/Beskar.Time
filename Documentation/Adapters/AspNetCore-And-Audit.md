# ASP.NET Core & Audit

## `Beskar.Time.AspNetCore`

`Beskar.Time.AspNetCore` integrates per-request client time zones, automatic Minimal API / MVC JSON converters, and RFC 9110 HTTP date headers cleanly into ASP.NET Core.

### Registration & Middleware

```csharp
using Beskar.Time.AspNetCore;
using Beskar.Time.DependencyInjection;

builder.Services.AddBeskarTime(o => o.DefaultTimeZoneId = "Europe/Berlin")
   .UseCoarseClockFrequency(updatesPerSecond: 100)
   .AddAspNetCore(o =>
   {
      o.HeaderName = "X-Time-Zone";
      o.QueryParameterName = "tz";
      o.DefaultTimeZoneId = "UTC";
      o.RejectInvalidHeaderWithBadRequest = false; // Set true to return HTTP 400 on unknown zones
   });

var app = builder.Build();
app.UseBeskarRequestTimeZone();
```

`AddAspNetCore(...)` registers:

- `BeskarRequestTimeZoneMiddleware` (singleton, zero scoped-capture traps, safe under `ValidateScopes = true`).
- Scoped `IRequestTimeZoneAccessor` exposing `TimeZone`, lazy `ZonedClock Clock`, and `WasResolvedFromRequest`.
- Automatic `Beskar.Time` JSON converters for both Minimal API (`Microsoft.AspNetCore.Http.Json.JsonOptions`) and MVC (`Microsoft.AspNetCore.Mvc.JsonOptions`).

Invalid headers containing control, line-separator, bidirectional override, or unpaired surrogate characters are replaced with `"<invalid-control-chars>"`, and oversized values (`> 64` chars) with `"<oversized>"`, before emitting `TimeOperationKind.RequestTimeZoneResolution` telemetry so untrusted headers cannot inject forged log lines.

### RFC 9110 HTTP Date Extensions

Use zero-allocation IMF-fixdate header helpers directly on `HttpRequest` and `HttpResponse`:

```csharp
app.MapGet("/calendar", (HttpRequest req, HttpResponse res, IRequestTimeZoneAccessor tz) =>
{
   var lastModified = Instant.FromUtc(2026, 12, 31, 12, 0, 0);

   if (req.IsNotModifiedSince(lastModified))
   {
      return Results.StatusCode(StatusCodes.Status304NotModified);
   }

   res.SetLastModified(lastModified);
   res.SetExpires(lastModified + 1.Hours());

   return Results.Ok(new
   {
      Zone = tz.TimeZone.Id,
      LocalNow = tz.Clock.GetCurrentZonedDateTime()
   });
});
```

Available extensions: `HttpResponse.SetLastModified(Instant)`, `HttpResponse.SetDate(Instant)`, `HttpResponse.SetExpires(Instant)`, `HttpRequest.TryGetIfModifiedSince(out Instant)`, `HttpRequest.TryGetIfUnmodifiedSince(out Instant)`, and `HttpRequest.IsNotModifiedSince(Instant)`.

## `Beskar.Time.Audit`

`Beskar.Time.Audit` bridges `ITimeObserver` events into `Beskar.Audit`'s tamper-evident SHA-256 hash-chained log.

```csharp
using Beskar.Audit.DependencyInjection;
using Beskar.Time.Audit;
using Beskar.Time.DependencyInjection;

services.AddBeskarAudit().AddSink(auditSink);
services.AddBeskarTime()
   .UseBeskarAudit(recordInfoEvents: false);
```

### Severity Mapping & Production Safeguards

- **Severity classification**:
  - `TimeErrorCode.ClockDriftExceeded` and `TimeErrorCode.ZoneMismatch` -> `AuditSeverity.Security`.
  - Any other failed temporal operation (unknown zone lookup, rejected DST gap, invalid request time zone header) -> `AuditSeverity.Warning`.
  - Successful operations -> `AuditSeverity.Info` (skipped by default when `recordInfoEvents: false`).
- **Zero-allocation skipped-Info fast path**: When `recordInfoEvents` is `false`, successful `Info` events return synchronously via `ValueTask.CompletedTask` before entering the async recording state machine (`1.40 ns`, `0 B`).
- **Idempotent DI registration**: Calling `.UseBeskarAudit(...)` multiple times updates the `recordInfoEvents` setting in place without creating duplicate audit entries.
- **Input sanitization & durability**: All zone IDs, actor IDs, detail strings, and error messages strip control, line-separator, bidirectional override, and unpaired surrogate characters (truncating safely without splitting surrogate pairs) and drop control-only whitespace values. Audit writes execute with a bounded 5-second post-cancellation grace timeout and shield observer failures so audit outages never crash business requests.
