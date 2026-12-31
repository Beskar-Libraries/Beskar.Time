using System.Globalization;
using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="Duration"/> as exact nanosecond ISO-8601 duration strings.
/// </summary>
public sealed class DurationIsoStringValueConverter : ValueConverter<Duration, string>
{
   /// <summary>Initializes a new <see cref="DurationIsoStringValueConverter"/>.</summary>
   public DurationIsoStringValueConverter()
      : base(
         duration => duration.ToString("G", CultureInfo.InvariantCulture),
         text => Duration.Parse(text, CultureInfo.InvariantCulture))
   {
   }
}
