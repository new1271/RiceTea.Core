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
        SpinUntilWriterUnlocked();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void LeaveReaderLock()
    {
        if (Atomics.Decrement(ref _readerCounter) == ulong.MaxValue)
            InvalidOperationException.Throw("The readerCounter is underflowed!");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void EnterWriterLock()
    {
        Atomics.Write(ref _writerBarrier, 1); // 由外部來保證寫入唯一性
        SpinUntilReaderTurnsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void LeaveWriterLock()
    {
        Atomics.Write(ref _writerBarrier, 0); // 由外部來保證寫入唯一性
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
    private void SpinUntilWriterUnlocked()
    {
        ref nuint barrierRef = ref _writerBarrier;
        if (Atomics.Read(ref barrierRef) != 0)
            Core(ref barrierRef);

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Core(ref nuint barrierRef)
        {
            SpinWait wait = new SpinWait();
            do
            {
                wait.SpinOnce();
            } while (Atomics.Read(ref barrierRef) != 0);
        }
    }
}
