using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="Duration"/> as signed 64-bit 100-nanosecond ticks.
/// </summary>
public sealed class DurationTicksValueConverter : ValueConverter<Duration, long>
{
   /// <summary>Initializes a new <see cref="DurationTicksValueConverter"/>.</summary>
   public DurationTicksValueConverter()
      : base(
         duration => duration.TotalTicks,
         ticks => Duration.FromTicks(ticks))
   {
   }
}
