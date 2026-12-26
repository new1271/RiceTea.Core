using System;
using System.Threading;

namespace RiceTea.Core.Native;

public abstract class DelayedCollectingObject : ICheckableDisposable
{
    private readonly Lock _syncLock = new();

    private ulong _refCount, _lastDerefTime;
    private bool _disposed, _created;

    public bool IsDisposed => _disposed;

    public bool IsInReference => _refCount > 0;

    public ulong LastDereferenceTime => Atomics.Read(ref _lastDerefTime);

    protected DelayedCollectingObject()
    {
        _refCount = 0;
        _lastDerefTime = 0;
    }

    public void AddRef()
    {
        if (TryAddRef())
            return;
        InvalidOperationException.Throw("Reaches the maximum of reference counting!");
    }

    public bool TryAddRef()
    {
        if (_disposed)
            return true;

        lock (_syncLock)
        {
            if (_disposed)
                return true;

            ulong refCount = _refCount;
            switch (refCount)
            {
                case 0:
                    if (!_created)
                    {
                        GenerateObject();
                        _created = true;
                    }
                    DelayedCollector.Instance.AddObject(this);
                    _refCount = 1;
                    break;
                case ulong.MaxValue:
                    InvalidOperationException.Throw("Reaches the maximum of reference counting!");
                    return false;
                default:
                    _refCount = refCount + 1;
                    break;
            }
        }

        return true;
    }

    public void RemoveRef()
    {
        if (TryRemoveRef())
            return;
        InvalidOperationException.Throw("Reaches the minimum of reference counting!");
    }

    public bool TryRemoveRef()
    {
        if (_disposed)
            return true;

        lock (_syncLock)
        {
            if (_disposed)
                return true;

            ulong refCount = _refCount;
            switch (refCount)
            {
                case 0:
                    return false;
                case 1:
                    Atomics.Write(ref _lastDerefTime, NativeMethods.GetTicksForSystem());
                    _refCount = 0;
                    break;
                default:
                    _refCount = refCount - 1;
                    break;
            }
        }

        return true;
    }

    internal void RemoveObject()
    {
        if (_disposed)
            return;

        lock (_syncLock)
        {
            if (_disposed)
                return;

            ulong refCount = _refCount;
            if (refCount == 0)
            {
                DestroyObject();
                _created = false;
            }
            else
            {
                DelayedCollector.Instance.AddObject(this);
            }
        }
    }

    protected abstract void GenerateObject();

    protected abstract void DestroyObject();

    protected virtual void DisposeCore(bool disposing) { }

    ~DelayedCollectingObject()
    {
        lock (_syncLock)
        {
            if (Cells.Exchange(ref _disposed, true))
                return;

            if (Cells.Exchange(ref _created, false))
                DestroyObject();

            DisposeCore(disposing: false);
        }
    }

    public void Dispose()
    {
        lock (_syncLock)
        {
            if (_refCount == 0 || Cells.Exchange(ref _disposed, true))
                return;

            if (Cells.Exchange(ref _created, false))
                DestroyObject();

            DisposeCore(disposing: true);
        }
        GC.SuppressFinalize(this);
    }
}
