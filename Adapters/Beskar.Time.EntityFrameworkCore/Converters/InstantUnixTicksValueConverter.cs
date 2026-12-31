using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="Instant"/> as signed 64-bit Unix 100-nanosecond ticks.
/// </summary>
public sealed class InstantUnixTicksValueConverter : ValueConverter<Instant, long>
{
   /// <summary>Initializes a new <see cref="InstantUnixTicksValueConverter"/>.</summary>
   public InstantUnixTicksValueConverter()
      : base(
         instant => instant.ToUnixTimeTicks(),
         ticks => Instant.FromUnixTimeTicks(ticks))
   {
   }
}
