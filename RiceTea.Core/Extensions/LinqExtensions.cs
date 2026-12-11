using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;

using RiceTea.Core.Buffers;
using RiceTea.Core.Collections;
using RiceTea.Core.Helpers;
using RiceTea.Core.Structures;
using RiceTea.Core.Text;
using RiceTea.Core.Threading;

namespace RiceTea.Core.Extensions;

public static class LinqExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TSource Aggregate<TSource>(this IEnumerable<TSource> source, IBinaryOperator<TSource> @operator)
    {
        using IEnumerator<TSource> enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext())
            throw new InvalidOperationException();
        TSource result = enumerator.Current;
        while (enumerator.MoveNext())
            result = @operator.Operate(result, enumerator.Current);
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TSource Aggregate<TSource>(this IEnumerable<TSource> source, BinaryOperation<TSource> operation)
    {
        using IEnumerator<TSource> enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext())
            throw new InvalidOperationException();
        TSource result = enumerator.Current;
        while (enumerator.MoveNext())
            result = operation.Invoke(result, enumerator.Current);
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TSource Aggregate<TSource>(this IEnumerable<TSource> source, TSource seed, IBinaryOperator<TSource> @operator)
    {
        foreach (TSource item in source)
            seed = @operator.Operate(seed, item);
        return seed;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TSource Aggregate<TSource>(this IEnumerable<TSource> source, TSource seed, BinaryOperation<TSource> operation)
    {
        foreach (TSource item in source)
            seed = operation.Invoke(seed, item);
        return seed;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TSource Aggregate<TSource>(this ParallelQuery<TSource> source, IBinaryOperator<TSource> @operator)
        => Aggregate(source, @operator.ToOperation());

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TSource Aggregate<TSource>(this ParallelQuery<TSource> source, BinaryOperation<TSource> operation)
        => source.Aggregate(new Func<TSource, TSource, TSource>(operation));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TSource Aggregate<TSource>(this ParallelQuery<TSource> source, TSource seed, IBinaryOperator<TSource> @operator)
        => Aggregate(source, seed, @operator.ToOperation());

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TSource Aggregate<TSource>(this ParallelQuery<TSource> source, TSource seed, BinaryOperation<TSource> operation)
        => source.Aggregate(seed, new Func<TSource, TSource, TSource>(operation));

    /// <inheritdoc cref="Enumerable.Concat{TSource}(IEnumerable{TSource}, IEnumerable{TSource})"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<TSource> ConcatOptimized<TSource>(this IEnumerable<TSource> first, IEnumerable<TSource> second)
    {
        switch (first)
        {
            case TSource[] array:
                if (array.Length <= 0)
                    goto ReturnSecond;
                break;
            case ICollection<TSource> collection:
                if (collection.Count <= 0)
                    goto ReturnSecond;
                break;
            case IReadOnlyCollection<TSource> collection:
                if (collection.Count <= 0)
                    goto ReturnSecond;
                break;
        }
        switch (second)
        {
            case TSource[] array:
                if (array.Length <= 0)
                    goto ReturnFirst;
                break;
            case ICollection<TSource> collection:
                if (collection.Count <= 0)
                    goto ReturnFirst;
                break;
            case IReadOnlyCollection<TSource> collection:
                if (collection.Count <= 0)
                    goto ReturnFirst;
                break;
        }

        return first.Concat(second);

    ReturnSecond:
        return NullSafetyHelper.ThrowIfNull(second);

    ReturnFirst:
        return NullSafetyHelper.ThrowIfNull(first);
    }

    /// <inheritdoc cref="Enumerable.Concat{TSource}(IEnumerable{TSource}, IEnumerable{TSource})"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<TSource> ConcatOptimized<TSource>(this IEnumerable<TSource> first, TSource second)
    {
        switch (first)
        {
            case TSource[] array:
                if (array.Length <= 0)
                    goto ReturnSecond;
                break;
            case ICollection<TSource> collection:
                if (collection.Count <= 0)
                    goto ReturnSecond;
                break;
            case IReadOnlyCollection<TSource> collection:
                if (collection.Count <= 0)
                    goto ReturnSecond;
                break;
        }

        return ConcatOptimizedCore(first, second);

    ReturnSecond:
        return [second];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IEnumerable<TSource> ConcatOptimizedCore<TSource>(this IEnumerable<TSource> first, TSource second)
    {
        foreach (TSource item in first)
            yield return item;
        yield return second;
    }

    /// <inheritdoc cref="Enumerable.Reverse{TSource}(IEnumerable{TSource})"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<TSource> ReverseOptimized<TSource>(this IEnumerable<TSource> source)
        => source switch
        {
            IReversibleEnumerable<TSource> reversibleSource => EnumerableHelper.Wrap(reversibleSource.GetReversedEnumerator()),
            TSource[] array => ReverseFast(array),
            IList<TSource> list => ReverseFast(list),
            ICollection<TSource> collection => ReverseFast(collection),
            _ => ReverseSlow(source),
        };

    private static IEnumerable<TSource> ReverseFast<TSource>(TSource[] source)
    {
        int length = source.Length;
        if (length <= 1)
            return source;
        return ReverseFastCore(source, length);
    }

    private static IEnumerable<TSource> ReverseFast<TSource>(IList<TSource> source)
    {
        int count = source.Count;
        if (count <= 1)
            return source;
        return ReverseFastCore(source, count);
    }

    private static IEnumerable<TSource> ReverseFast<TSource>(ICollection<TSource> source)
    {
        int count = source.Count;
        if (count <= 1)
            return source;
        return ReverseFastCore(source, count);
    }

    private static IEnumerable<TSource> ReverseFastCore<TSource>(TSource[] source, int length)
    {
        for (int i = length - 1; i >= 0; i--)
            yield return source[i];
    }

    private static IEnumerable<TSource> ReverseFastCore<TSource>(IList<TSource> source, int count)
    {
        for (int i = count - 1; i >= 0; i--)
            yield return source[i];
    }

    private static IEnumerable<TSource> ReverseFastCore<TSource>(ICollection<TSource> source, int count)
    {
        ArrayPool<TSource> pool = ArrayPool<TSource>.Shared;
        TSource[] buffer = pool.Rent(count);
        try
        {
            source.CopyTo(buffer, 0);
            for (int i = count - 1; i >= 0; i--)
                yield return buffer[i];
        }
        finally
        {
            pool.Return(buffer);
        }
    }

    private static IEnumerable<TSource> ReverseSlow<TSource>(IEnumerable<TSource> source)
    {
        using IEnumerator<TSource> enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext())
            return source;
        TSource firstItem = enumerator.Current;
        if (!enumerator.MoveNext())
            return source;

        ArrayPool<TSource> pool = ArrayPool<TSource>.Shared;
        TSource[] array;
        int count;

        using (PooledList<TSource> tempList = new PooledList<TSource>(pool, capacity: 16))
        {
            tempList.Add(firstItem);
            do
            {
                tempList.Add(enumerator.Current);
            } while (enumerator.MoveNext());
            (array, count) = tempList;
        }

        try
        {
            return ReverseSlowCore(array, count);
        }
        finally
        {
            pool.Return(array);
        }
    }

    private static IEnumerable<TSource> ReverseSlowCore<TSource>(TSource[] array, int count)
    {
        for (int i = count - 1; i >= 0; i--)
            yield return array[i];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<IndexedValue<TSource>> WithIndex<TSource>(this IEnumerable<TSource> _this)
    {
        using IEnumerator<TSource> enumerator = _this.GetEnumerator();
        for (int i = 0; enumerator.MoveNext(); i++)
            yield return new IndexedValue<TSource>(i, enumerator.Current);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<NativeIndexedValue<TSource>> WithNativeIndex<TSource>(this IEnumerable<TSource> _this)
    {
        using IEnumerator<TSource> enumerator = _this.GetEnumerator();
        for (nuint i = 0; enumerator.MoveNext(); i++)
            yield return new NativeIndexedValue<TSource>(i, enumerator.Current);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<TSource> WhereEqualsTo<TSource>(this IEnumerable<TSource> _this, TSource value)
    {
        if (UnsafeHelper.IsPrimitiveType<TSource>())
            return WhereEqualsToIterator_Primitive(_this, value);

        return WhereEqualsToIterator(_this, value, EqualityComparer<TSource>.Default);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<TSource> WhereEqualsTo<TSource>(this IEnumerable<TSource> _this,
        TSource filter, IEqualityComparer<TSource> comparer)
        => WhereEqualsToIterator(_this, filter, comparer);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<IndexedValue<TValue>> WhereEqualsTo<TValue>(this IEnumerable<IndexedValue<TValue>> _this, TValue value)
    {
        if (UnsafeHelper.IsPrimitiveType<TValue>())
            return WhereEqualsToIterator_Primitive(_this, value);

        return WhereEqualsToIterator(_this, value, EqualityComparer<TValue>.Default);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<IndexedValue<TValue>> WhereEqualsTo<TValue>(this IEnumerable<IndexedValue<TValue>> _this,
        TValue value, IEqualityComparer<TValue> comparer)
        => WhereEqualsToIterator(_this, value, comparer);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<NativeIndexedValue<TValue>> WhereEqualsTo<TValue>(this IEnumerable<NativeIndexedValue<TValue>> _this, TValue value)
    {
        if (UnsafeHelper.IsPrimitiveType<TValue>())
            return WhereEqualsToIterator_Primitive(_this, value);

        return WhereEqualsToIterator(_this, value, EqualityComparer<TValue>.Default);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<NativeIndexedValue<TValue>> WhereEqualsTo<TValue>(this IEnumerable<NativeIndexedValue<TValue>> _this,
        TValue filter, IEqualityComparer<TValue> comparer)
        => WhereEqualsToIterator(_this, filter, comparer);

    private static IEnumerable<TSource> WhereEqualsToIterator_Primitive<TSource>(IEnumerable<TSource> source, TSource filter)
    {
        using IEnumerator<TSource> enumerator = source.GetEnumerator();
        while (enumerator.MoveNext())
        {
            TSource current = enumerator.Current;
            if (UnsafeHelper.Equals(current, filter))
                yield return current;
        }
    }

    private static IEnumerable<IndexedValue<TValue>> WhereEqualsToIterator_Primitive<TValue>(IEnumerable<IndexedValue<TValue>> source, TValue filter)
    {
        using IEnumerator<IndexedValue<TValue>> enumerator = source.GetEnumerator();
        while (enumerator.MoveNext())
        {
            IndexedValue<TValue> current = enumerator.Current;
            if (UnsafeHelper.Equals(current.Value, filter))
                yield return current;
        }
    }

    private static IEnumerable<NativeIndexedValue<TValue>> WhereEqualsToIterator_Primitive<TValue>(IEnumerable<NativeIndexedValue<TValue>> source, TValue filter)
    {
        using IEnumerator<NativeIndexedValue<TValue>> enumerator = source.GetEnumerator();
        while (enumerator.MoveNext())
        {
            NativeIndexedValue<TValue> current = enumerator.Current;
            if (UnsafeHelper.Equals(current.Value, filter))
                yield return current;
        }
    }

    private static IEnumerable<TSource> WhereEqualsToIterator<TSource>(IEnumerable<TSource> source,
        TSource filter, IEqualityComparer<TSource> comparer)
    {
        using IEnumerator<TSource> enumerator = source.GetEnumerator();
        while (enumerator.MoveNext())
        {
            TSource current = enumerator.Current;
            if (comparer.Equals(current, filter))
                yield return current;
        }
    }

    private static IEnumerable<IndexedValue<TValue>> WhereEqualsToIterator<TValue>(IEnumerable<IndexedValue<TValue>> source,
        TValue filter, IEqualityComparer<TValue> comparer)
    {
        using IEnumerator<IndexedValue<TValue>> enumerator = source.GetEnumerator();
        while (enumerator.MoveNext())
        {
            IndexedValue<TValue> current = enumerator.Current;
            if (comparer.Equals(current.Value, filter))
                yield return current;
        }
    }

    private static IEnumerable<NativeIndexedValue<TValue>> WhereEqualsToIterator<TValue>(IEnumerable<NativeIndexedValue<TValue>> source,
        TValue filter, IEqualityComparer<TValue> comparer)
    {
        using IEnumerator<NativeIndexedValue<TValue>> enumerator = source.GetEnumerator();
        while (enumerator.MoveNext())
        {
            NativeIndexedValue<TValue> current = enumerator.Current;
            if (comparer.Equals(current.Value, filter))
                yield return current;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<IndexedValue<TValue>> Where<TValue>(this IEnumerable<IndexedValue<TValue>> _this, Func<TValue, bool> predicate)
    {
        using IEnumerator<IndexedValue<TValue>> enumerator = _this.GetEnumerator();
        while (enumerator.MoveNext())
        {
            IndexedValue<TValue> current = enumerator.Current;
            if (predicate.Invoke(current.Value))
                yield return current;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<NativeIndexedValue<TValue>> Where<TValue>(this IEnumerable<NativeIndexedValue<TValue>> _this, Func<TValue, bool> predicate)
    {
        using IEnumerator<NativeIndexedValue<TValue>> enumerator = _this.GetEnumerator();
        while (enumerator.MoveNext())
        {
            NativeIndexedValue<TValue> current = enumerator.Current;
            if (predicate.Invoke(current.Value))
                yield return current;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<TSource> Skip<TSource>(this IEnumerable<TSource> _this, nuint count)
    {
        if (count == 0)
            return _this;
        return SkipIterator(_this, count);
    }

    private static IEnumerable<TSource> SkipIterator<TSource>(IEnumerable<TSource> source, nuint count)
    {
        using IEnumerator<TSource> enumerator = source.GetEnumerator();
        for (nuint i = 0; i < count; i++)
        {
            if (!enumerator.MoveNext())
                yield break;
        }
        while (enumerator.MoveNext())
            yield return enumerator.Current;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<TSource> Take<TSource>(this IEnumerable<TSource> _this, nuint count)
    {
        if (count == 0)
            return Enumerable.Empty<TSource>();

        return TakeIterator(_this, count);
    }

    private static IEnumerable<TSource> TakeIterator<TSource>(IEnumerable<TSource> source, nuint count)
    {
        using IEnumerator<TSource> enumerator = source.GetEnumerator();
        for (nuint i = 0; i < count; i++)
        {
            if (!enumerator.MoveNext())
                yield break;

            yield return enumerator.Current;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<TSource> SkipAndTake<TSource>(this IEnumerable<TSource> _this, int skipCount, int takeCount)
    {
        if (skipCount <= 0)
            return _this;
        if (takeCount <= 0)
            return Enumerable.Empty<TSource>();

        return SkipAndTakeIterator(_this, unchecked((nuint)skipCount), unchecked((nuint)takeCount));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<TSource> SkipAndTake<TSource>(this IEnumerable<TSource> _this, nuint skipCount, nuint takeCount)
    {
        if (skipCount == 0)
            return _this;
        if (takeCount == 0)
            return Enumerable.Empty<TSource>();

        return SkipAndTakeIterator(_this, skipCount, takeCount);
    }

    private static IEnumerable<TSource> SkipAndTakeIterator<TSource>(IEnumerable<TSource> source, nuint skipCount, nuint takeCount)
    {
        using IEnumerator<TSource> enumerator = source.GetEnumerator();
        for (nuint i = 0; i < skipCount; i++)
        {
            if (!enumerator.MoveNext())
                yield break;
        }
        for (nuint i = 0; i < takeCount; i++)
        {
            if (!enumerator.MoveNext())
                yield break;

            yield return enumerator.Current;
        }
    }

    public static unsafe bool SequenceEqual<TSource>(this IEnumerable<TSource> _this, TSource* compare, int count) where TSource : unmanaged
    {
        if (count <= 0)
        {
            using IEnumerator<TSource> enumerator = _this.GetEnumerator();
            return !enumerator.MoveNext();
        }

        return SequenceEqualCore(_this, compare, unchecked((nuint)count));
    }

    public static unsafe bool SequenceEqual<TSource>(this IEnumerable<TSource> _this, TSource* compare, nuint count) where TSource : unmanaged
    {
        if (count == 0)
        {
            using IEnumerator<TSource> enumerator = _this.GetEnumerator();
            return !enumerator.MoveNext();
        }

        return SequenceEqualCore(_this, compare, count);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe bool SequenceEqualCore<TSource>(IEnumerable<TSource> source, TSource* compare, nuint count) where TSource : unmanaged
    {
        switch (source)
        {
            case TSource[] array:
                {
                    if (array.Length < MathHelper.MakeSigned(count))
                        return false;
                    fixed (TSource* ptr = array)
                        return SequenceHelper.Equals(ptr, compare, count);
                }
            case UnwrappableList<TSource> list:
                {
                    if (list.Count < MathHelper.MakeSigned(count))
                        return false;
                    fixed (TSource* ptr = list.Unwrap())
                        return SequenceHelper.Equals(ptr, compare, count);
                }
            default:
                break;
        }

        if (UnsafeHelper.IsPrimitiveType<TSource>())
            return SequenceEqualCore_Primitive(source, compare, count);
        return SequenceEqualCore_NonPrimitive(source, compare, count);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe bool SequenceEqualCore_Primitive<TSource>(IEnumerable<TSource> source, TSource* compare, nuint count) where TSource : unmanaged
    {
        using IEnumerator<TSource> enumerator = source.GetEnumerator();
        for (nuint i = 0; i < count; i++)
        {
            if (!enumerator.MoveNext() || !UnsafeHelper.Equals(enumerator.Current, compare[i]))
                return false;
        }
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe bool SequenceEqualCore_NonPrimitive<TSource>(IEnumerable<TSource> source, TSource* compare, nuint count) where TSource : unmanaged
    {
        EqualityComparer<TSource> comparer = EqualityComparer<TSource>.Default;

        using IEnumerator<TSource> enumerator = source.GetEnumerator();
        for (nuint i = 0; i < count; i++)
        {
            if (!enumerator.MoveNext() || !comparer.Equals(enumerator.Current, compare[i]))
                return false;
        }
        return true;
    }

    public static int SequenceCompare<TSource>(this IEnumerable<TSource> _this, IEnumerable<TSource> other)
    {
        Comparer<TSource> comparer = Comparer<TSource>.Default;
        using IEnumerator<TSource> enumeratorThis = _this.GetEnumerator();
        using IEnumerator<TSource> enumeratorOther = other.GetEnumerator();
        while (enumeratorThis.MoveNext())
        {
            if (!enumeratorOther.MoveNext())
                return 1;
            int comparison = comparer.Compare(enumeratorThis.Current, enumeratorOther.Current);
            if (comparison != 0)
                return MathHelper.Sign(comparison);
        }
        return enumeratorOther.MoveNext() ? -1 : 0;
    }

    public static unsafe int SequenceCompare<TSource>(this IEnumerable<TSource> _this, TSource* compare, int count) where TSource : unmanaged
    {
        if (count <= 0)
        {
            using IEnumerator<TSource> enumerator = _this.GetEnumerator();
            return enumerator.MoveNext() ? 1 : 0;
        }

        return SequenceCompareCore(_this, compare, unchecked((nuint)count));
    }

    public static unsafe int SequenceCompare<TSource>(this IEnumerable<TSource> _this, TSource* compare, nuint count) where TSource : unmanaged
    {
        if (count == 0)
        {
            using IEnumerator<TSource> enumerator = _this.GetEnumerator();
            return enumerator.MoveNext() ? 1 : 0;
        }

        return SequenceCompareCore(_this, compare, count);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe int SequenceCompareCore<TSource>(IEnumerable<TSource> source, TSource* compare, nuint count) where TSource : unmanaged
    {
        switch (source)
        {
            case TSource[] array:
                {
                    int comparison = array.Length.CompareTo(MathHelper.MakeSigned(count));
                    if (comparison != 0)
                        return MathHelper.Sign(comparison);
                    fixed (TSource* ptr = array)
                        return InternalSequenceHelper.CompareTo(ptr, compare, count);
                }
            case UnwrappableList<TSource> list:
                {
                    int comparison = list.Count.CompareTo(MathHelper.MakeSigned(count));
                    if (comparison != 0)
                        return MathHelper.Sign(comparison);
                    fixed (TSource* ptr = list.Unwrap())
                        return InternalSequenceHelper.CompareTo(ptr, compare, count);
                }
            default:
                break;
        }

        Comparer<TSource> comparer = Comparer<TSource>.Default;
        using IEnumerator<TSource> enumerator = source.GetEnumerator();
        for (nuint i = 0; i < count; i++)
        {
            if (!enumerator.MoveNext())
                return -1;
            int comparison = comparer.Compare(enumerator.Current, compare[i]);
            if (comparison != 0)
                return MathHelper.Sign(comparison);
        }
        return enumerator.MoveNext() ? 1 : 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static nuint NativeCount<TSource>(this IEnumerable<TSource> _this)
    {
        nuint i = 0;
        using IEnumerator<TSource> enumerator = _this.GetEnumerator();
        while (enumerator.MoveNext() && ++i != 0) ;
        return i;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LockableEnumerable<TSource> AsLockable<TSource>(this IEnumerable<TSource> _this, Lock @lock)
        => new LockableEnumerable<TSource>(_this, @lock);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ILockableEnumerable<TSource> AsLockable<TSource>(this IEnumerable<TSource> _this, ILockable lockable)
        => new EnumerableWithLockable<TSource>(_this, lockable);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MonitorLockableEnumerable<TSource> AsMonitorLockable<TSource>(this IEnumerable<TSource> _this, object lockObj)
        => new MonitorLockableEnumerable<TSource>(_this, lockObj);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IMonitorLockableEnumerable<TSource> AsMonitorLockable<TSource>(this IEnumerable<TSource> _this, IMonitorLockable lockable)
        => new EnumerableWithMonitorLockable<TSource>(_this, lockable);

    private sealed class EnumerableWithLockable<T> : ILockableEnumerable<T>
    {
        private readonly IEnumerable<T> _items;
        private readonly ILockable _lockable;

        public EnumerableWithLockable(IEnumerable<T> items, ILockable lockable)
        {
            _items = items;
            _lockable = lockable;
        }

        public Lock.Scope EnterLockScope() => _lockable.EnterLockScope();

        public IEnumerator<T> GetEnumerator() => new Enumerator(this);

        IEnumerator IEnumerable.GetEnumerator() => new Enumerator(this);

        IEnumerator<T> ILockableEnumerable<T>.GetEnumeratorWithoutLock() => _items.GetEnumerator();

        public sealed class Enumerator : IEnumerator<T>
        {
            private readonly EnumerableWithLockable<T> _owner;
            private readonly IEnumerator<T> _enumerator;

            public Enumerator(EnumerableWithLockable<T> owner)
            {
                _owner = owner;

                using var scope = owner.EnterLockScope();
                _enumerator = owner._items.GetEnumerator();
            }

            public T Current
            {
                get
                {
                    using var scope = _owner.EnterLockScope();
                    IEnumerator<T> enumerator = _enumerator;
                    return enumerator.Current;
                }
            }

            object? IEnumerator.Current => Current;

            public bool MoveNext()
            {
                using var scope = _owner.EnterLockScope();
                return _enumerator.MoveNext();
            }

            public void Reset()
            {
                using var scope = _owner.EnterLockScope();
                _enumerator.Reset();
            }

            public void Dispose()
            {
                using var scope = _owner.EnterLockScope();
                _enumerator.Dispose();
            }
        }
    }

    private sealed class EnumerableWithMonitorLockable<T> : IMonitorLockableEnumerable<T>
    {
        private readonly IEnumerable<T> _items;
        private readonly IMonitorLockable _lockable;

        public EnumerableWithMonitorLockable(IEnumerable<T> items, IMonitorLockable lockable)
        {
            _items = items;
            _lockable = lockable;
        }

        public MonitorLockScope EnterLockScope() => _lockable.EnterLockScope();

        public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();

        public sealed class Enumerator : IEnumerator<T>
        {
            private readonly EnumerableWithMonitorLockable<T> _owner;
            private readonly IEnumerator<T> _enumerator;

            public Enumerator(EnumerableWithMonitorLockable<T> owner)
            {
                _owner = owner;

                using var scope = owner.EnterLockScope();
                _enumerator = owner._items.GetEnumerator();
            }

            public T Current
            {
                get
                {
                    using var scope = _owner.EnterLockScope();
                    IEnumerator<T> enumerator = _enumerator;
                    return enumerator.Current;
                }
            }

            object? IEnumerator.Current => Current;

            public bool MoveNext()
            {
                using var scope = _owner.EnterLockScope();
                return _enumerator.MoveNext();
            }

            public void Reset()
            {
                using var scope = _owner.EnterLockScope();
                _enumerator.Reset();
            }

            public void Dispose()
            {
                using var scope = _owner.EnterLockScope();
                _enumerator.Dispose();
            }
        }
    }
}
