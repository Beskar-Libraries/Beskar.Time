using Beskar.Memory.Owners;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Intervals;

/// <summary>
/// Span-oriented interval set algebra using pooled/stack buffers for coalescing overlapping windows, subtracting blackout periods, and computing total coverage.
/// </summary>
public static class IntervalAlgebra
{
   private const int StackAllocThreshold = 32;

   /// <summary>Sorts and coalesces overlapping or abutting intervals into a canonical disjoint ascending sequence.</summary>
   public static Interval[] Coalesce(ReadOnlySpan<Interval> intervals)
   {
      if (intervals.IsEmpty)
      {
         return [];
      }

      using var owner = intervals.Length <= StackAllocThreshold
         ? new SpanOwner<Interval>(stackalloc Interval[intervals.Length])
         : new SpanOwner<Interval>(intervals.Length, clearArray: false);

      var mergedCount = CoalesceIntoBuffer(intervals, owner.Span);

      return mergedCount == 0
         ? []
         : owner.Span[..mergedCount].ToArray();
   }

   /// <summary>Subtracts a sequence of blackout <paramref name="exclusions"/> from <paramref name="source"/>.</summary>
   public static Interval[] Subtract(Interval source, ReadOnlySpan<Interval> exclusions)
   {
      if (source.IsEmpty)
      {
         return [];
      }

      if (exclusions.IsEmpty)
      {
         return [source];
      }

      using var exclusionOwner = exclusions.Length <= StackAllocThreshold
         ? new SpanOwner<Interval>(stackalloc Interval[exclusions.Length])
         : new SpanOwner<Interval>(exclusions.Length, clearArray: false);

      var exclusionCount = CoalesceIntoBuffer(exclusions, exclusionOwner.Span);

      if (exclusionCount == 0)
      {
         return [source];
      }

      var coalescedExclusions = exclusionOwner.Span[..exclusionCount];

      using var resultOwner = exclusionCount + 1 <= StackAllocThreshold
         ? new SpanOwner<Interval>(stackalloc Interval[exclusionCount + 1])
         : new SpanOwner<Interval>(exclusionCount + 1, clearArray: false);

      var resultSpan = resultOwner.Span;
      var resultCount = 0;
      Interval? cursor = source;

      for (var i = 0; i < coalescedExclusions.Length && cursor.HasValue; i++)
      {
         var cut = coalescedExclusions[i];
         var active = cursor.Value;

         if (!active.TryIntersect(cut, out var overlap))
         {
            continue;
         }

         if (overlap.Start is { } overlapStart && (active.Start is not { } activeStart || activeStart < overlapStart))
         {
            resultSpan[resultCount++] = new Interval(active.Start, overlapStart);
         }

         if (overlap.End is { } overlapEnd && (active.End is not { } activeEnd || overlapEnd < activeEnd))
         {
            cursor = new Interval(overlapEnd, active.End);
         }
         else
         {
            cursor = null;
         }
      }

      if (cursor.HasValue && !cursor.Value.IsEmpty)
      {
         resultSpan[resultCount++] = cursor.Value;
      }

      return resultCount == 0
         ? []
         : resultSpan[..resultCount].ToArray();
   }

   /// <summary>Computes the total non-overlapping covered <see cref="Duration"/> across bounded intervals without heap allocations.</summary>
   public static Duration TotalCoveredDuration(ReadOnlySpan<Interval> intervals)
   {
      if (intervals.IsEmpty)
      {
         return Duration.Zero;
      }

      using var owner = intervals.Length <= StackAllocThreshold
         ? new SpanOwner<Interval>(stackalloc Interval[intervals.Length])
         : new SpanOwner<Interval>(intervals.Length, clearArray: false);

      var mergedCount = CoalesceIntoBuffer(intervals, owner.Span);
      var merged = owner.Span[..mergedCount];
      var total = Duration.Zero;

      for (var i = 0; i < merged.Length; i++)
      {
         if (!merged[i].IsBounded)
         {
            throw new InvalidOperationException("Cannot compute finite TotalCoveredDuration when an interval is unbounded.");
         }

         total += merged[i].Duration;
      }

      return total;
   }

   private static int CoalesceIntoBuffer(ReadOnlySpan<Interval> intervals, Span<Interval> buffer)
   {
      var count = 0;

      for (var i = 0; i < intervals.Length; i++)
      {
         if (!intervals[i].IsEmpty)
         {
            buffer[count++] = intervals[i];
         }
      }

      if (count <= 1)
      {
         return count;
      }

      var active = buffer[..count];
      active.Sort(CompareIntervals);

      var writeIndex = 0;
      var current = active[0];

      for (var i = 1; i < active.Length; i++)
      {
         if (current.TryUnion(active[i], out var combined))
         {
            current = combined;
         }
         else
         {
            active[writeIndex++] = current;
            current = active[i];
         }
      }

      active[writeIndex++] = current;
      return writeIndex;
   }

   private static int CompareIntervals(Interval left, Interval right)
   {
      if (left.Start is not { } leftStart)
      {
         return right.Start.HasValue ? -1 : CompareEnds(left, right);
      }

      if (right.Start is not { } rightStart)
      {
         return 1;
      }

      var cmp = leftStart.CompareTo(rightStart);
      return cmp != 0 ? cmp : CompareEnds(left, right);
   }

   private static int CompareEnds(Interval left, Interval right)
   {
      if (left.End is not { } leftEnd)
      {
         return right.End.HasValue ? 1 : 0;
      }

      if (right.End is not { } rightEnd)
      {
         return -1;
      }

      return leftEnd.CompareTo(rightEnd);
   }
}
