using System.Globalization;
using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="OffsetTime"/> as ISO-8601 strings (<c>HH:mm:ss[.fffffffff]±HH:mm</c>).
/// </summary>
public sealed class OffsetTimeStringValueConverter : ValueConverter<OffsetTime, string>
{
   /// <summary>Initializes a new <see cref="OffsetTimeStringValueConverter"/>.</summary>
   public OffsetTimeStringValueConverter()
      : base(
         value => value.ToString("G", CultureInfo.InvariantCulture),
         text => OffsetTime.Parse(text, CultureInfo.InvariantCulture))
   {
   }
}
