using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

namespace RiceTea.Core.Threading;

partial class StateTiny
{
    [StructLayout(LayoutKind.Auto)]
    public struct MultipleWriter<T> : IState<T> where T : struct
    {
        private Lock? _writerLock; // 支援無初始化啟動
        private Base<T> _base;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public MultipleWriter(T value)
        {
            _writerLock = new Lock();
            _base = new Base<T>(value);
        }

        public T Value
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            readonly get => _base.Value;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                lock (GetWriterLock())
                    _base.Value = value;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly T GetValueUnsafe() => _base.GetValueUnsafe();

        [UnscopedRef]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref T GetValueReferenceUnsafe() => ref _base.GetValueReferenceUnsafe();

        [UnscopedRef]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly ref readonly T GetValueReferenceAsReadOnlyUnsafe() => ref _base.GetValueReferenceAsReadOnlyUnsafe();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Lock GetWriterLock()
            => _writerLock ?? LazyTinyHelper.InitializeAndReturn(ref _writerLock, static () => new Lock(), threadSafe: true, syncLock: null);


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Exchange(T value)
        {
            lock (GetWriterLock())
                return _base.Exchange(value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T CompareExchange(T value, T comparand)
        {
            lock (GetWriterLock())
                return _base.CompareExchange(value, comparand);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Update(Func<T, T> updateFactory)
        {
            T value = updateFactory.Invoke(_base.GetValueAndVersion(out nuint version));
            lock (GetWriterLock())
            {
                if (_base.TrySetValue(value, version))
                    return;
                _base.Value = updateFactory.Invoke(_base.GetValueUnsafe());
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Update<TState>(Func<T, TState, T> updateFactory, TState state)
        {
            T value = updateFactory.Invoke(_base.GetValueAndVersion(out nuint version), state);
            lock (GetWriterLock())
            {
                if (_base.TrySetValue(value, version))
                    return;
                _base.Value = updateFactory.Invoke(_base.GetValueUnsafe(), state);
            }
        }
    }
}
