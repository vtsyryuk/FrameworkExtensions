namespace System
{
    public sealed class Ref<T>
    {
        public Ref()
        {
        }

        public Ref(T value)
        {
            Value = value;
        }

        public T Value { get; set; }
    }

    public static class Ref
    {
        public static Ref<T> Create<T>(T value)
        {
            return new Ref<T>(value);
        }
    }
}