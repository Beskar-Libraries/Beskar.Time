using System.Globalization;
using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="Period"/> as ISO-8601 period strings.
/// </summary>
public sealed class PeriodStringValueConverter : ValueConverter<Period, string>
{
   /// <summary>Initializes a new <see cref="PeriodStringValueConverter"/>.</summary>
   public PeriodStringValueConverter()
      : base(
         period => period.ToString("G", CultureInfo.InvariantCulture),
         text => Period.Parse(text, CultureInfo.InvariantCulture))
   {
   }
}
