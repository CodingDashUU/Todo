namespace Washu.Todo.Extensions;

using System.Security.Cryptography;

public static class ReadOnlyListExtensions
{
    extension<T>(IReadOnlyList<T> items)
    {
        public T GetRandomItem() => items[RandomNumberGenerator.GetInt32(items.Count)];
    }
}