using System.Globalization;
using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="Interval"/> as ISO-8601 <c>start/end</c> strings (supporting unbounded <c>..</c> endpoints).
/// </summary>
public sealed class IntervalStringValueConverter : ValueConverter<Interval, string>
{
   /// <summary>Initializes a new <see cref="IntervalStringValueConverter"/>.</summary>
   public IntervalStringValueConverter()
      : base(
         interval => interval.ToString("G", CultureInfo.InvariantCulture),
         text => Interval.Parse(text, CultureInfo.InvariantCulture))
   {
   }
}
