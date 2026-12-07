namespace Examples.MusterField.Shared;

internal static class SharedLineModule
{
    public static void Initialize() { }
}

// Lines occupy at most 320 UTF-8 bytes and end at a Unicode character boundary.
internal sealed class Line
{
    private const int Capacity = 320;
    private string value = "";
    private int bytes;

    public Line Text(string text)
    {
        int room = Capacity - bytes;
        int end = 0;
        int used = 0;
        while (end < text.Length)
        {
            int units = char.IsHighSurrogate(text[end]) && end + 1 < text.Length && char.IsLowSurrogate(text[end + 1]) ? 2 : 1;
            int size = units == 2 ? 4 : text[end] < 0x80 ? 1 : text[end] < 0x800 ? 2 : 3;
            if (used + size > room) break;
            used += size;
            end += units;
        }
        value += text.Substring(0, end);
        bytes += used;
        return this;
    }

    public Line Num(long number) => Text(number.ToString());
    public Line TextIf(bool yes, string text) => yes ? Text(text) : this;
    public string Str => value;
}
