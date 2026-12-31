using System.Globalization;
using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="Instant"/> as fixed-width nanosecond ISO-8601 UTC strings (<c>yyyy-MM-ddTHH:mm:ss.fffffffffZ</c>) preserving nanosecond precision and lexicographical ordering.
/// </summary>
public sealed class InstantIsoStringValueConverter : ValueConverter<Instant, string>
{
   /// <summary>Initializes a new <see cref="InstantIsoStringValueConverter"/>.</summary>
   public InstantIsoStringValueConverter()
      : base(
         instant => instant.ToString("O", CultureInfo.InvariantCulture),
         text => Instant.Parse(text, CultureInfo.InvariantCulture))
   {
   }
}
