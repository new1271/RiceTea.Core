using System.Collections;
using System.Collections.Generic;
using System.Threading;

namespace RiceTea.Core.Threading;

public interface ILockableEnumerable<T> : IEnumerable<T>, ILockable
{
    IEnumerator<T> GetEnumeratorWithoutLock();
}

public sealed class LockableEnumerable<T> : ILockableEnumerable<T>
{
    private readonly IEnumerable<T> _items;
    private readonly Lock _lock;

    public IEnumerable<T> Items => _items;

    public LockableEnumerable(IEnumerable<T> items, Lock @lock)
    {
        _items = items;
        _lock = @lock;
    }

    public Lock.Scope EnterLockScope() => _lock.EnterScope();

    public Enumerator GetEnumerator() => new Enumerator(this);

    IEnumerator<T> ILockableEnumerable<T>.GetEnumeratorWithoutLock() => _items.GetEnumerator();

    IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public readonly struct Enumerator : IEnumerator<T>
    {
        private readonly LockableEnumerable<T> _owner;
        private readonly IEnumerator<T> _enumerator;

        public Enumerator(LockableEnumerable<T> enumerable)
        {
            _owner = enumerable;
            _enumerator = enumerable._items.GetEnumerator();
        }

        public readonly T Current
        {
            get
            {
                using Lock.Scope scope = _owner.EnterLockScope();
                return _enumerator.Current;
            }
        }

        readonly object? IEnumerator.Current => Current;

        public bool MoveNext()
        {
            using Lock.Scope scope = _owner.EnterLockScope();

            return _enumerator.MoveNext();
        }

        public void Reset()
        {
            using Lock.Scope scope = _owner.EnterLockScope();

            _enumerator.Reset();
        }

        public void Dispose()
        {
            using Lock.Scope scope = _owner.EnterLockScope();

            _enumerator.Dispose();
        }
    }
}
