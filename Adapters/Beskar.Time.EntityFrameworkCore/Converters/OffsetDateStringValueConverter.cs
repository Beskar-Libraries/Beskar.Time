using System.Globalization;
using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="OffsetDate"/> as ISO-8601 strings (<c>YYYY-MM-DD±HH:mm</c>).
/// </summary>
public sealed class OffsetDateStringValueConverter : ValueConverter<OffsetDate, string>
{
   /// <summary>Initializes a new <see cref="OffsetDateStringValueConverter"/>.</summary>
   public OffsetDateStringValueConverter()
      : base(
         value => value.ToString("G", CultureInfo.InvariantCulture),
         text => OffsetDate.Parse(text, CultureInfo.InvariantCulture))
   {
   }
}
