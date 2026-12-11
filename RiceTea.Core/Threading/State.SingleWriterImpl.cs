namespace RiceTea.Core.Threading;

partial class State
{
    private sealed class SingleWriterImpl<T> : State<T> where T : struct
    {
        public SingleWriterImpl(T value) : base(value) { }
    }
}
