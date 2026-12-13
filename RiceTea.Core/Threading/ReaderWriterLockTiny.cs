using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace RiceTea.Core.Threading;

public struct ReaderWriterLockTiny
{
    private ulong _readerCounter;
    private nuint _writerBarrier;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void EnterReaderLock()
    {
        if (Atomics.Increment(ref _readerCounter) == 0)
            InvalidOperationException.Throw("The readerCounter is overflowed!");
        EnterWriterBarrier();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void EnterReaderLock(out bool spinned)
    {
        if (Atomics.Increment(ref _readerCounter) == 0)
            InvalidOperationException.Throw("The readerCounter is overflowed!");
        spinned = EnterWriterBarrier();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void LeaveReaderLock()
    {
        if (Atomics.Decrement(ref _readerCounter) == ulong.MaxValue)
            InvalidOperationException.Throw("The readerCounter is underflowed!");
        LeaveWriterBarrier();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void EnterWriterLock()
    {
        EnterWriterBarrier();
        SpinUntilReaderTurnsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void LeaveWriterLock()
    {
        LeaveWriterBarrier();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void SpinUntilReaderTurnsZero()
    {
        ref ulong counterRef = ref _readerCounter;
        if (Atomics.Read(ref counterRef) > 0)
            Core(ref counterRef);

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Core(ref ulong counterRef)
        {
            SpinWait wait = new SpinWait();
            do
            {
                wait.SpinOnce();
            } while (Atomics.Read(ref counterRef) > 0);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool EnterWriterBarrier()
    {
        ref nuint barrierRef = ref _writerBarrier;
        if (Atomics.CompareExchange(ref barrierRef, 1, 0) != 0)
        {
            Core(ref barrierRef);
            return true;
        }
        return false;

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Core(ref nuint barrierRef)
        {
            SpinWait wait = new SpinWait();
            do
            {
                wait.SpinOnce();
            } while (Atomics.CompareExchange(ref barrierRef, 1, 0) != 0);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void LeaveWriterBarrier() => Atomics.Write(ref _writerBarrier, 0);
}
