namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Comparer for <see cref="OffsetDateTime"/> that compares and equates values solely by their underlying UTC <see cref="Instant"/>.
/// </summary>
public sealed class OffsetDateTimeInstantComparer : IComparer<OffsetDateTime>, IEqualityComparer<OffsetDateTime>
{
   /// <inheritdoc />
   public int Compare(OffsetDateTime x, OffsetDateTime y)
      => x.ToInstant().CompareTo(y.ToInstant());

   /// <inheritdoc />
   public bool Equals(OffsetDateTime x, OffsetDateTime y)
      => x.ToInstant().Equals(y.ToInstant());

   /// <inheritdoc />
   public int GetHashCode(OffsetDateTime obj)
      => obj.ToInstant().GetHashCode();
}
