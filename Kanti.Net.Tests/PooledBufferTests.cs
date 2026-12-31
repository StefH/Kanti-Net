namespace Kanti.Net.Tests;

public class PooledBufferTests
{
    [Fact]
    public void NewBuffer_IsEmpty()
    {
        // Arrange
        const int capacity = 16;

        // Act
        using var buffer = new PooledBuffer<byte>(capacity);

        // Assert
        Assert.Equal(0, buffer.Length);
        Assert.Equal(0, buffer.Segment.Count);
        Assert.True(buffer.Memory.IsEmpty);
        Assert.True(buffer.Span.IsEmpty);
    }

    [Fact]
    public void Extend_ReturnsSpanOfRequestedSize_AndIncreasesLength()
    {
        // Arrange
        using var buffer = new PooledBuffer<byte>(16);

        // Act
        var first = buffer.Extend(3);
        var second = buffer.Extend(5);

        // Assert
        Assert.Equal(3, first.Length);
        Assert.Equal(5, second.Length);
        Assert.Equal(8, buffer.Length);
    }

    [Fact]
    public void Extend_Zero_ReturnsEmptySpan()
    {
        // Arrange
        using var buffer = new PooledBuffer<byte>(16);

        // Act
        var added = buffer.Extend(0);

        // Assert
        Assert.True(added.IsEmpty);
        Assert.Equal(0, buffer.Length);
    }

    [Fact]
    public void Segment_Memory_And_Span_ExposeOnlyTheUsedPart()
    {
        // Arrange
        using var buffer = new PooledBuffer<short>(64);
        short[] expected = [1, -2, 3];

        // Act
        expected.CopyTo(buffer.Extend(expected.Length));

        // Assert
        Assert.Equal(0, buffer.Segment.Offset);
        Assert.Equal(3, buffer.Segment.Count);
        Assert.True(buffer.Segment.Array!.Length >= 64);
        Assert.Equal(expected, buffer.Segment.ToArray());
        Assert.Equal(expected, buffer.Memory.ToArray());
        Assert.Equal(expected, buffer.Span.ToArray());
    }

    [Fact]
    public void Writes_ThroughSpan_AreVisibleInMemoryAndSegment()
    {
        // Arrange
        using var buffer = new PooledBuffer<byte>(16);
        buffer.Extend(2).Clear();

        // Act
        buffer.Span[1] = 42;

        // Assert
        Assert.Equal(42, buffer.Memory.Span[1]);
        Assert.Equal(42, buffer.Segment[1]);
    }

    [Fact]
    public void Extend_BeyondCapacity_GrowsAndKeepsData()
    {
        // Arrange
        using var buffer = new PooledBuffer<int>(16);
        var expected = Enumerable.Range(0, 10_000).ToArray();

        // Act
        foreach (var chunk in expected.Chunk(7))
        {
            chunk.CopyTo(buffer.Extend(chunk.Length));
        }

        // Assert
        Assert.Equal(expected.Length, buffer.Length);
        Assert.Equal(expected, buffer.Segment.ToArray());
    }

    [Fact]
    public void Extend_MoreThanDoubleTheCapacity_Grows()
    {
        // Arrange
        using var buffer = new PooledBuffer<byte>(16);
        buffer.Extend(1)[0] = 7;

        // Act
        var added = buffer.Extend(100_000);

        // Assert
        Assert.Equal(100_000, added.Length);
        Assert.Equal(100_001, buffer.Length);
        Assert.Equal(7, buffer.Span[0]);
    }

    [Fact]
    public void Extend_LengthOverflow_Throws()
    {
        // Arrange
        using var buffer = new PooledBuffer<byte>(16);
        buffer.Extend(1);

        // Act
        var exception = Record.Exception(() => { buffer.Extend(int.MaxValue); });

        // Assert
        Assert.IsType<OverflowException>(exception);
        Assert.Equal(1, buffer.Length);
    }

    [Fact]
    public void Access_AfterDispose_Throws()
    {
        // Arrange
        var buffer = new PooledBuffer<byte>(16);
        buffer.Extend(4);

        // Act
        buffer.Dispose();

        // Assert
        Assert.Throws<ObjectDisposedException>(() => { _ = buffer.Segment; });
        Assert.Throws<ObjectDisposedException>(() => { _ = buffer.Memory; });
        Assert.Throws<ObjectDisposedException>(() => { _ = buffer.Span; });
        Assert.Throws<ObjectDisposedException>(() => { buffer.Extend(1); });
    }

    [Fact]
    public void Dispose_Twice_DoesNotThrow()
    {
        // Arrange
        var buffer = new PooledBuffer<byte>(16);
        buffer.Dispose();

        // Act
        var exception = Record.Exception(buffer.Dispose);

        // Assert
        Assert.Null(exception);
    }
}