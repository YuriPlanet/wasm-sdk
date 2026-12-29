using System;
using Vera20k;

public sealed class Mod : DecoderModule
{
    public override int OnOpen(ReadOnlySpan<byte> header)
    {
        Span<byte> bytes = stackalloc byte[2];
        return Decoder.SessionBlob(bytes) == 3 && bytes[1] == 19 && header.Length == 1 && header[0] == 42 ? 7 : -1;
    }

    public override int OnDecryptBlock(int handle, long index, ReadOnlySpan<byte> input, Span<byte> output)
    {
        if (handle != 7 || index != 4294967297L) return -1;
        input.CopyTo(output);
        return input.Length;
    }

    public override void Close(int handle) => Decoder.Log(handle == 7 ? "closed" : "wrong");
}
