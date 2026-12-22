namespace ConsoleApp1;

public static class IntExtensions
{
    extension(int num)
    {
        public CustomIntEnumerator GetEnumerator() 
            => new(num);
    }

    // ref struct guarantees ZERO heap allocation! Lives 100% on the stack!
    public ref struct CustomIntEnumerator
    {
        private readonly int _end;

        public CustomIntEnumerator(int num)
        {
            if (num < 0)
                throw new ArgumentException("Number cannot be less than 0.");

            Current = 0;
            _end = num;
        }

        public int Current { get; private set; }

        public bool MoveNext()
        {
            if (Current >= _end) return false;
            Current++;
            return true;
        }
    }
}