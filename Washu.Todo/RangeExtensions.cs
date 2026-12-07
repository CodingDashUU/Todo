namespace Washu.Todo;

public static class RangeExtensions
{
    extension(Range range)
    {
        public CustomRangeEnumerator GetEnumerator() 
            => new(range);
    }

    // ref struct guarantees ZERO heap allocation! Lives 100% on the stack!
    public ref struct CustomRangeEnumerator
    {
        private readonly int _end;

        public CustomRangeEnumerator(Range range)
        {
            if (range.Start.IsFromEnd || range.End.IsFromEnd)
                throw new ArgumentException("Indexes from end are not supported in range loops.");

            Current = range.Start.Value - 1;
            _end = range.End.Value;
        }

        public int Current { get; private set; }

        public bool MoveNext()
        {
            if (Current >= _end - 1) return false;
            Current++;
            return true;
        }
    }
}