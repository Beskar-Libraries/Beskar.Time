namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Comparer for <see cref="ZonedDateTime"/> that orders and equates values solely by their underlying UTC <see cref="Instant"/>.
/// </summary>
public sealed class ZonedDateTimeInstantComparer : IComparer<ZonedDateTime>, IEqualityComparer<ZonedDateTime>
{
   /// <inheritdoc />
   public int Compare(ZonedDateTime x, ZonedDateTime y)
      => x.ToInstant().CompareTo(y.ToInstant());

   /// <inheritdoc />
   public bool Equals(ZonedDateTime x, ZonedDateTime y)
      => x.ToInstant().Equals(y.ToInstant());

   /// <inheritdoc />
   public int GetHashCode(ZonedDateTime obj)
      => obj.ToInstant().GetHashCode();
}
