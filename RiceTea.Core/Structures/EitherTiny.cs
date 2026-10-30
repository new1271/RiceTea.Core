using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RiceTea.Core.Structures;

public static class EitherTiny
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static EitherTiny<TLeft, object> Left<TLeft>(TLeft value) where TLeft : class
        => new EitherTiny<TLeft, object>(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static EitherTiny<object, TRight> Right<TRight>(TRight value) where TRight : class
        => new EitherTiny<object, TRight>(value);
}

[StructLayout(LayoutKind.Auto)]
public readonly struct EitherTiny<TLeft, TRight> where TLeft : class where TRight : class
{
    private readonly object _value;

    public EitherTiny(TLeft left) => _value = left;

    public EitherTiny(TRight right) => _value = right;

    public bool IsLeft => _value is TLeft;

    public bool IsRight => _value is TRight;

    public TLeft Left => (TLeft)_value;

    public TRight Right => (TRight)_value;

    public void Match(Action<TLeft> leftAction, Action<TRight> rightAction)
    {
        switch (_value)
        {
            case TLeft left:
                leftAction(left);
                break;
            case TRight right:
                rightAction(right);
                break;
            default:
                InvalidOperationException.Throw();
                break;
        }
    }

    public TResult Match<TResult>(Func<TLeft, TResult> leftFunc, Func<TRight, TResult> rightFunc)
        => _value switch
        {
            TLeft left => leftFunc(left),
            TRight right => rightFunc(right),
            _ => InvalidOperationException.Throw<TResult>(),
        };

    public void Match<TState>(TState state, Action<TLeft, TState> leftAction, Action<TRight, TState> rightAction)
    {
        switch (_value)
        {
            case TLeft left:
                leftAction(left, state);
                break;
            case TRight right:
                rightAction(right, state);
                break;
            default:
                InvalidOperationException.Throw();
                break;
        }
    }

    public TResult Match<TState, TResult>(TState state, Func<TLeft, TState, TResult> leftFunc, Func<TRight, TState, TResult> rightFunc)
        => _value switch
        {
            TLeft left => leftFunc(left, state),
            TRight right => rightFunc(right, state),
            _ => InvalidOperationException.Throw<TResult>(),
        };

    public EitherTiny<TNewLeft, TRight> AsLeft<TNewLeft>() where TNewLeft : class
        => _value switch
        {
            TLeft left => new EitherTiny<TNewLeft, TRight>((TNewLeft)(object)left),
            TRight right => new EitherTiny<TNewLeft, TRight>(right),
            _ => InvalidOperationException.Throw<EitherTiny<TNewLeft, TRight>>(),
        };

    public EitherTiny<TLeft, TNewRight> AsRight<TNewRight>() where TNewRight : class
        => _value switch
        {
            TLeft left => new EitherTiny<TLeft, TNewRight>(left),
            TRight right => new EitherTiny<TLeft, TNewRight>((TNewRight)(object)right),
            _ => InvalidOperationException.Throw<EitherTiny<TLeft, TNewRight>>(),
        };

    public EitherTiny<TNewLeft, TNewRight> As<TNewLeft, TNewRight>()
        where TNewLeft : class where TNewRight : class
        => _value switch
        {
            TLeft left => new EitherTiny<TNewLeft, TNewRight>((TNewLeft)(object)left),
            TRight right => new EitherTiny<TNewLeft, TNewRight>((TNewRight)(object)right),
            _ => InvalidOperationException.Throw<EitherTiny<TNewLeft, TNewRight>>(),
        };

    public EitherTiny<TNewLeft, TRight> MapLeft<TNewLeft>(Func<TLeft, TNewLeft> mapFunc) where TNewLeft : class
        => _value switch
        {
            TLeft left => new EitherTiny<TNewLeft, TRight>(mapFunc(left)),
            TRight right => new EitherTiny<TNewLeft, TRight>(right),
            _ => InvalidOperationException.Throw<EitherTiny<TNewLeft, TRight>>(),
        };

    public EitherTiny<TLeft, TNewRight> MapRight<TNewRight>(Func<TRight, TNewRight> mapFunc) where TNewRight : class
        => _value switch
        {
            TLeft left => new EitherTiny<TLeft, TNewRight>(left),
            TRight right => new EitherTiny<TLeft, TNewRight>(mapFunc(right)),
            _ => InvalidOperationException.Throw<EitherTiny<TLeft, TNewRight>>(),
        };

    public EitherTiny<TNewLeft, TNewRight> Map<TNewLeft, TNewRight>(Func<TLeft, TNewLeft> leftMapFunc, Func<TRight, TNewRight> rightMapFunc)
        where TNewLeft : class where TNewRight : class
        => _value switch
        {
            TLeft left => new EitherTiny<TNewLeft, TNewRight>(leftMapFunc(left)),
            TRight right => new EitherTiny<TNewLeft, TNewRight>(rightMapFunc(right)),
            _ => InvalidOperationException.Throw<EitherTiny<TNewLeft, TNewRight>>(),
        };
}