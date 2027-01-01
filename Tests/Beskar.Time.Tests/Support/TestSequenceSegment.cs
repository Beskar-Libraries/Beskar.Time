using System.Buffers;

namespace Beskar.Time.Tests.Support;

public sealed class TestSequenceSegment : ReadOnlySequenceSegment<byte>
{
   public TestSequenceSegment(ReadOnlyMemory<byte> memory)
   {
      Memory = memory;
   }

   public TestSequenceSegment Append(ReadOnlyMemory<byte> memory)
   {
      var segment = new TestSequenceSegment(memory)
      {
         RunningIndex = RunningIndex + Memory.Length
      };

      Next = segment;
      return segment;
   }
}
