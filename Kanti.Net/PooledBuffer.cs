using System.Buffers;

namespace Kanti.Net;

/// <summary>
/// A buffer rented from <see cref="ArrayPool{T}.Shared"/>. Dispose it to return the array to the pool;
/// do not use <see cref="Memory"/> or <see cref="Segment"/> after that.
/// </summary>
public sealed class PooledBuffer<T> : IMemoryOwner<T> where T : unmanaged
{
    private T[]? _array;
    private int _length;

    internal PooledBuffer(int capacity) => _array = ArrayPool<T>.Shared.Rent(capacity);

    public int Length => _length;

    /// <summary>The used part of the rented array, which itself can be longer.</summary>
    public ArraySegment<T> Segment => new(Array, 0, _length);

    public Memory<T> Memory => Segment;

    public Span<T> Span => Segment;

    private T[] Array => _array ?? throw new ObjectDisposedException(nameof(PooledBuffer<T>));

    public void Dispose()
    {
        var array = Interlocked.Exchange(ref _array, null);
        if (array is not null)
        {
            ArrayPool<T>.Shared.Return(array);
        }
    }

    /// <summary>Extends the used part and returns the new, uninitialized, space.</summary>
    internal Span<T> Extend(int count)
    {
        var array = Array;
        var newLength = checked(_length + count);
        if (newLength > array.Length)
        {
            var larger = ArrayPool<T>.Shared.Rent((int)Math.Max(newLength, Math.Min(2L * array.Length, System.Array.MaxLength)));
            array.AsSpan(0, _length).CopyTo(larger);
            ArrayPool<T>.Shared.Return(array);
            _array = array = larger;
        }

        var added = array.AsSpan(_length, count);
        _length = newLength;
        return added;
    }
}
