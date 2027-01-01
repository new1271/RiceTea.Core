using System;
using System.Runtime.CompilerServices;

namespace RiceTea.Core.Threading;

public closed class State<T> : IState<T> where T : struct
{
    private T _value;
    private nuint _version;

    public virtual T Value
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => GetValue();
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => SetValue(value);
    }

    public State(T value) => _value = value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T GetValueUnsafe() => _value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref T GetValueReferenceUnsafe() => ref _value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref readonly T GetValueReferenceAsReadOnlyUnsafe() => ref _value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected T GetValue() => StateHelper.GetValue(in _value, in _version);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected T GetValue(out nuint version) => StateHelper.GetValue(in _value, in _version, out version);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected void SetValue(T value) => StateHelper.SetValue(ref _value, ref _version, value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected bool TrySetValue(T value, nuint version) => StateHelper.TrySetValue(ref _value, ref _version, value, version);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public virtual T Exchange(T value) => StateHelper.Exchange(ref _value, ref _version, value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public virtual T CompareExchange(T value, T comparand) => StateHelper.CompareExchange(ref _value, ref _version, value, comparand);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public virtual void Update(Func<T, T> updateFactory) => StateHelper.Update(ref _value, ref _version, updateFactory);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public virtual void Update<TState>(Func<T, TState, T> updateFactory, TState state) => StateHelper.Update(ref _value, ref _version, updateFactory, state);
}

public static partial class State
{
    public static State<T> OfSingleWriter<T>(T initialValue) where T : struct => new SingleWriterImpl<T>(initialValue);

    public static State<T> OfMultipleWriter<T>(T initialValue) where T : struct => new MultipleWriterImpl<T>(initialValue);
}
