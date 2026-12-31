using System.Globalization;
using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="LocalDateTime"/> as fixed-width nanosecond ISO-8601 strings (<c>yyyy-MM-ddTHH:mm:ss.fffffffff</c>).
/// </summary>
public sealed class LocalDateTimeIsoStringValueConverter : ValueConverter<LocalDateTime, string>
{
   /// <summary>Initializes a new <see cref="LocalDateTimeIsoStringValueConverter"/>.</summary>
   public LocalDateTimeIsoStringValueConverter()
      : base(
         value => value.ToString("O", CultureInfo.InvariantCulture),
         text => LocalDateTime.Parse(text, CultureInfo.InvariantCulture))
   {
   }
}
