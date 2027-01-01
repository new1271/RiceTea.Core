using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RiceTea.Core.Threading;

partial class StateTiny
{
    [StructLayout(LayoutKind.Auto)]
    public struct SingleWriter<T> : IState<T> where T : struct
    {
        private Base<T> _base;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public SingleWriter(T value) => _base = new Base<T>(value);

        public T Value
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            readonly get => _base.Value;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => _base.Value = value;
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
        public T Exchange(T value) => _base.Exchange(value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T CompareExchange(T value, T comparand) => _base.CompareExchange(value, comparand);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Update(Func<T, T> updateFactory) => _base.Update(updateFactory);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Update<TState>(Func<T, TState, T> updateFactory, TState state) => _base.Update(updateFactory, state);
    }
}
