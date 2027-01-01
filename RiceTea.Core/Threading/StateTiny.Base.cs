using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RiceTea.Core.Threading;

partial class StateTiny
{
    [StructLayout(LayoutKind.Auto)]
    private struct Base<T> : IState<T> where T : struct
    {
        private T _value;
        private nuint _version;

        public Base(T value) => _value = value;

        public T Value
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            readonly get => StateHelper.GetValue(in _value, in _version);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => StateHelper.SetValue(ref _value, ref _version, value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly T GetValueUnsafe() => _value;

        [UnscopedRef]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref T GetValueReferenceUnsafe() => ref _value;

        [UnscopedRef]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly ref readonly T GetValueReferenceAsReadOnlyUnsafe() => ref _value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly T GetValueAndVersion(out nuint version) => StateHelper.GetValue(in _value, in _version, out version);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TrySetValue(T value, nuint version) => StateHelper.TrySetValue(ref _value, ref _version, value, version);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Exchange(T value) => StateHelper.Exchange(ref _value, ref _version, value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T CompareExchange(T value, T comparand) => StateHelper.CompareExchange(ref _value, ref _version, value, comparand);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Update(Func<T, T> updateFactory) => StateHelper.Update(ref _value, ref _version, updateFactory);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Update<TState>(Func<T, TState, T> updateFactory, TState state) => StateHelper.Update(ref _value, ref _version, updateFactory, state);
    }
}
