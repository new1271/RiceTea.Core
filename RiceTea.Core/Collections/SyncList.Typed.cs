using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;

using RiceTea.Core.Helpers;
using RiceTea.Core.Threading;

namespace RiceTea.Core.Collections;

public class SyncList<T, TList> : IList<T>, ICollection, ILockableEnumerable<T> where TList : IList<T>
{
    private readonly TList _list;
    private readonly Lock _lock;

    public TList Items => _list;

    public SyncList(TList list)
    {
        _list = list;
        _lock = new Lock();
    }

    public T this[int index]
    {
        get
        {
            using var scope = EnterLockScope();
            return _list[index];
        }
        set
        {
            using var scope = EnterLockScope();
            _list[index] = value;
        }
    }

    public int Count
    {
        get
        {
            using var scope = EnterLockScope();
            return _list.Count;
        }
    }

    public bool IsReadOnly
    {
        get
        {
            using var scope = EnterLockScope();
            return _list.IsReadOnly;
        }
    }

    bool ICollection.IsSynchronized => true;

    object ICollection.SyncRoot => this;

    public void Add(T item)
    {
        using var scope = EnterLockScope();
        _list.Add(item);
    }

    public void Clear()
    {
        using var scope = EnterLockScope();
        _list.Clear();
    }

    public bool Contains(T item)
    {
        using var scope = EnterLockScope();
        return _list.Contains(item);
    }

    public void CopyTo(T[] array, int arrayIndex)
    {
        using var scope = EnterLockScope();
        _list.CopyTo(array, arrayIndex);
    }

    public Lock.Scope EnterLockScope() => _lock.EnterScope();

    public Enumerator GetEnumerator() => new Enumerator(this);

    public int IndexOf(T item)
    {
        using var scope = EnterLockScope();
        return _list.IndexOf(item);
    }

    public void Insert(int index, T item)
    {
        using var scope = EnterLockScope();
        _list.Insert(index, item);
    }

    public bool Remove(T item)
    {
        using var scope = EnterLockScope();
        return _list.Remove(item);
    }

    public void RemoveAt(int index)
    {
        using var scope = EnterLockScope();
        _list.RemoveAt(index);
    }

    void ICollection.CopyTo(Array array, int index)
    {
        if (array is not T[] typedArray)
        {
            InvalidOperationException.Throw();
            return;
        }
        CopyTo(typedArray, index);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();

    IEnumerator<T> ILockableEnumerable<T>.GetEnumeratorWithoutLock() => _list.GetEnumerator();

    public sealed class Enumerator : IEnumerator<T>
    {
        private readonly SyncList<T, TList> _owner;
        private readonly TList _list;

        private IEnumerator<T>? _enumerator;

        public Enumerator(SyncList<T, TList> owner)
        {
            _owner = owner;
            _list = owner._list;
        }

        public T Current
        {
            get
            {
                using var scope = _owner.EnterLockScope();
                IEnumerator<T>? enumerator = _enumerator;
                if (enumerator is null)
                    return InvalidOperationException.Throw<T>();
                return enumerator.Current;
            }
        }

        object? IEnumerator.Current => Current;

        public bool MoveNext()
        {
            using var scope = _owner.EnterLockScope();
            IEnumerator<T>? enumerator = _enumerator;
            if (enumerator is null)
            {
                enumerator = _list.GetEnumerator();
                _enumerator = enumerator;
            }
            return enumerator.MoveNext();
        }

        public void Reset()
        {
            using var scope = _owner.EnterLockScope();
            DisposeHelper.SwapDispose(ref _enumerator);
        }

        public void Dispose() => Reset();
    }
}
