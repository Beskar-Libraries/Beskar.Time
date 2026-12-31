using System.Globalization;
using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="LocalTime"/> as fixed-width nanosecond ISO-8601 strings (<c>HH:mm:ss.fffffffff</c>).
/// </summary>
public sealed class LocalTimeIsoStringValueConverter : ValueConverter<LocalTime, string>
{
   /// <summary>Initializes a new <see cref="LocalTimeIsoStringValueConverter"/>.</summary>
   public LocalTimeIsoStringValueConverter()
      : base(
         value => value.ToString("O", CultureInfo.InvariantCulture),
         text => LocalTime.Parse(text, CultureInfo.InvariantCulture))
   {
   }
}
