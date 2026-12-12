using System;
using System.Runtime.CompilerServices;

using InlineMethod;

using RiceTea.Core.Native;

namespace RiceTea.Core.Helpers;

#pragma warning disable CS8500

unsafe partial class SequenceHelper
{
    public static void Copy<T>(T[] sourceArray, T[] destinationArray)
    {
        int length = sourceArray.Length;
        if (length <= 0 || ReferenceEquals(sourceArray, destinationArray))
            return;
        if (destinationArray.Length < length)
            ArgumentException.Throw($"Cannot copy {sourceArray}'s items into ${destinationArray}!", nameof(destinationArray));
        fixed (T* source = sourceArray, destination = destinationArray)
            CopyCore(source, destination, unchecked((nuint)length));
    }

    public static void Copy<T>(T[] sourceArray, nuint sourceIndex, T[] destinationArray, nuint destinationIndex, nuint length)
    {
        if (length == 0)
            return;
        ThrowIfArgumentGroupGreaterThanLimit(sourceIndex, length, sourceArray.Length, nameof(sourceIndex), nameof(length));
        ThrowIfArgumentGroupGreaterThanLimit(destinationIndex, length, destinationArray.Length, nameof(destinationIndex), nameof(length));
        if (ReferenceEquals(sourceArray, destinationArray) && CheckOverlapped(sourceIndex, destinationIndex, length))
        {
            fixed (T* source = sourceArray, destination = destinationArray)
                NativeMethods.MoveMemory(source + sourceIndex, destination + destinationIndex, length * UnsafeHelper.SizeOf<T>());
            return;
        }
        fixed (T* source = sourceArray, destination = destinationArray)
            CopyCore(source + sourceIndex, destination + destinationIndex, length);
    }

    public static void Copy<T>(T* source, T* destination, nuint count)
    {
        if (count == 0)
            return;

        if (CheckOverlapped(source, destination, count))
            NativeMethods.MoveMemory(destination, source, count * UnsafeHelper.SizeOf<T>());
        else
            CopyCore(source, destination, count);
    }

    public static void Copy<T>(ref readonly T source, ref T destination, nuint count)
    {
        if (count == 0)
            return;

        nuint i = 0;
        for (; count >= 4; count -= 4, i += 4)
        {
            SingleCopy(in source, ref destination, i);
            SingleCopy(in source, ref destination, i + 1);
            SingleCopy(in source, ref destination, i + 2);
            SingleCopy(in source, ref destination, i + 3);
        }
        switch (count)
        {
            case 3:
                SingleCopy(in source, ref destination, i + 2);
                goto case 2;
            case 2:
                SingleCopy(in source, ref destination, i + 1);
                goto case 1;
            case 1:
                SingleCopy(in source, ref destination, i);
                break;
            default:
                break;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static void SingleCopy(ref readonly T source, ref T destination, nuint offset)
             => UnsafeHelper.AddTypedOffset(ref destination, offset) = UnsafeHelper.AddTypedOffsetAsReadOnly(in source, offset);
    }

    [Inline(InlineBehavior.Remove)]
    private static void CopyCore<T>(T* source, T* destination, nuint count)
        => UnsafeHelper.CopyBlockUnaligned(destination, source, count * UnsafeHelper.SizeOf<T>());

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool CheckOverlapped<T>(T* source, T* destination, nuint count)
    {
        T* sourceEnd = source + count;
        T* destinationEnd = destination + count;
        return (source >= destination || sourceEnd >= destinationEnd) && (source <= destination || sourceEnd <= destinationEnd);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool CheckOverlapped(nuint source, nuint destination, nuint count)
    {
        nuint sourceEnd = source + count;
        nuint destinationEnd = destination + count;
        return (source >= destination || sourceEnd >= destinationEnd) && (source <= destination || sourceEnd <= destinationEnd);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ThrowIfArgumentGroupGreaterThanLimit(nuint startIndex, nuint length, int limit, string argumentName1, string argumentName2)
    {
        if (limit < 0)
            ArgumentOutOfRangeException.Throw(argumentName1);
        nuint castedLimit = (nuint)limit;
        if (castedLimit <= startIndex)
            ArgumentOutOfRangeException.Throw(argumentName1);
        castedLimit -= startIndex;
        if (castedLimit < length)
            ArgumentOutOfRangeException.Throw(argumentName2);
    }
}
