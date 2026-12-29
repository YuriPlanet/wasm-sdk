using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Vera20k;

/// <summary>Launcher content decoder. Spans are valid only during the callback.</summary>
public abstract unsafe class DecoderModule
{
    // The host writes between exports, so this buffer must remain at a stable address.
    private byte* buffer;
    private int capacity;

    public int Buffer(int length)
    {
        if (length < 0 || length > 64 * 1024 * 1024) return 0;
        if (buffer == null || length > capacity)
        {
            if (buffer != null) NativeMemory.Free(buffer);
            capacity = Math.Max(length, 1);
            buffer = (byte*)NativeMemory.Alloc((nuint)capacity);
        }
        return (int)buffer;
    }

    public int Open(int pointer, int length)
    {
        if (buffer == null || pointer != (int)buffer || (uint)length > (uint)capacity) return -1;
        return OnOpen(new ReadOnlySpan<byte>(buffer, length));
    }

    public int DecryptBlock(int handle, long index, int input, int length, int output)
    {
        if (buffer == null || input != (int)buffer || (uint)length > (uint)capacity / 2 || output != input + length)
            return -1;
        int result = OnDecryptBlock(handle, index, new ReadOnlySpan<byte>(buffer, length), new Span<byte>(buffer + length, length));
        return result > length ? -1 : result;
    }

    /// <summary>Return a nonnegative file handle or a negative error code.</summary>
    public abstract int OnOpen(ReadOnlySpan<byte> header);
    /// <summary>Return the number of bytes written or a negative error code.</summary>
    public abstract int OnDecryptBlock(int handle, long index, ReadOnlySpan<byte> input, Span<byte> output);
    public abstract void Close(int handle);
}

public static unsafe class Decoder
{
    /// <summary>Copies up to destination.Length bytes and returns the full session length.</summary>
    public static int SessionBlob(Span<byte> destination)
    {
        fixed (byte* pointer = destination) return DecoderImports.SessionBlob((int)pointer, destination.Length);
    }

    public static bool Log(string message)
    {
        if (Encoding.UTF8.GetByteCount(message) > 4096) return false;
        byte[] bytes = Encoding.UTF8.GetBytes(message);
        fixed (byte* pointer = bytes) DecoderImports.Log((int)pointer, bytes.Length);
        return true;
    }
}
