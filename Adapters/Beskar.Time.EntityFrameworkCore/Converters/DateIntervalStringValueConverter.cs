using System.Globalization;
using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="DateInterval"/> as ISO-8601 <c>YYYY-MM-DD/YYYY-MM-DD</c> strings.
/// </summary>
public sealed class DateIntervalStringValueConverter : ValueConverter<DateInterval, string>
{
   /// <summary>Initializes a new <see cref="DateIntervalStringValueConverter"/>.</summary>
   public DateIntervalStringValueConverter()
      : base(
         interval => interval.ToString("G", CultureInfo.InvariantCulture),
         text => DateInterval.Parse(text, CultureInfo.InvariantCulture))
   {
   }
}
