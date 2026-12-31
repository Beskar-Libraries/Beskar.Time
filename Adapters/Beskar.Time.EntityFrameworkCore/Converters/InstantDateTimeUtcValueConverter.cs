using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="Instant"/> as a UTC <see cref="DateTime"/> (normalizing materialized values to <see cref="DateTimeKind.Utc"/>).
/// </summary>
public sealed class InstantDateTimeUtcValueConverter : ValueConverter<Instant, DateTime>
{
   /// <summary>Initializes a new <see cref="InstantDateTimeUtcValueConverter"/>.</summary>
   public InstantDateTimeUtcValueConverter()
      : base(
         instant => instant.ToDateTimeUtc(),
         dt => Instant.FromDateTimeUtc(DateTime.SpecifyKind(dt, DateTimeKind.Utc)))
   {
   }
}
