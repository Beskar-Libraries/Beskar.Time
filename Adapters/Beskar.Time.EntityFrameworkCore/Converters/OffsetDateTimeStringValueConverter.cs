using System.Globalization;
using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="OffsetDateTime"/> as RFC 3339 strings preserving exact offset and nanosecond precision.
/// </summary>
public sealed class OffsetDateTimeStringValueConverter : ValueConverter<OffsetDateTime, string>
{
   /// <summary>Initializes a new <see cref="OffsetDateTimeStringValueConverter"/>.</summary>
   public OffsetDateTimeStringValueConverter()
      : base(
         value => value.ToString("G", CultureInfo.InvariantCulture),
         text => OffsetDateTime.Parse(text, CultureInfo.InvariantCulture))
   {
   }
}
