namespace Washu.Todo;

using System.Buffers.Text;
using System.Runtime.InteropServices;

public static class ShortGuid
{
    private const char EqualsSign = '=';
    private const char HyphenSign = '-';
    private const char ForwardSlashSign = '/';
    private const char UnderscoreSign = '_';
    private const char PlusSign = '+';
    
    private const byte ForwardSlashByte = (byte)'/';
    private const byte PlusByte = (byte)'+';
    
    public static string ToString(in Guid guid)
    {
        Span<byte> bytes = stackalloc byte[16];
        Span<byte> base64Chars = stackalloc byte[24];
        MemoryMarshal.TryWrite(bytes, guid);
        Base64.EncodeToUtf8(bytes, base64Chars, out _, out _);
        Span<char> finalChars = stackalloc char[22]; // ignore the last 2 characters
        foreach (var i in ..22)
            finalChars[i] = base64Chars[i] switch
            {
                ForwardSlashByte => HyphenSign,
                PlusByte => UnderscoreSign,
                _ => (char)base64Chars[i]
            };
        return new string(finalChars);
    }
    public static Guid ToGuid(ReadOnlySpan<char> str)
    {
        Span<char> base64Chars = stackalloc char[24];
        foreach (var i in ..22)
            base64Chars[i] = str[i] switch
            {
                HyphenSign => ForwardSlashSign,
                UnderscoreSign => PlusSign,
                _ => str[i]
            };

        base64Chars[22] = EqualsSign;
        base64Chars[23] = EqualsSign;

        Span<byte> bytes = stackalloc byte[16];
        Convert.TryFromBase64Chars(base64Chars, bytes, out _);
        return new Guid(bytes);
    }
}