using System;
using System.Diagnostics.CodeAnalysis;

namespace RiceTea.Core.Threading;

public interface IState<T> where T : struct
{
    T Value { get; set; }

    [UnscopedRef]
    ref readonly T GetValueReferenceUnsafe();

    T GetValueUnsafe();

    T Exchange(T value);

    T CompareExchange(T value, T comparand);

    void Update(Func<T, T> updateFactory);

    void Update<TState>(Func<T, TState, T> updateFactory, TState state);
}