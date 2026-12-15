using System;
using System.Text;
namespace Vera20k;

public static unsafe partial class Client
{
    public static Status SetBytes(long reference, Prop property, ReadOnlySpan<byte> bytes)
    {
        fixed (byte* pointer = bytes) return Check(ClientImports.ClientSetBytes(reference, (int)property, (int)pointer, bytes.Length));
    }
    public static Status SetText(long reference, Prop property, string text)
    {
        int byteCount = Encoding.UTF8.GetByteCount(text);
        Span<byte> bytes = byteCount <= 1024 ? stackalloc byte[byteCount] : GC.AllocateUninitializedArray<byte>(byteCount);
        Encoding.UTF8.GetBytes(text, bytes);
        return SetBytes(reference, property, bytes);
    }

    public static long CreateNode(NodeKind kind, long parent = 0, params ReadOnlySpan<PropValue> properties)
    {
        long node = 0;
        fixed (PropValue* pointer = properties)
            Check(ClientImports.ClientNodeCreate((int)kind, parent, (int)pointer, properties.Length * PropValue.ByteSize, (int)&node));
        return node;
    }
    public static Status RemoveNode(long node) => Check(ClientImports.ClientNodeRemove(node));
    public static long FindNode(string name)
    {
        long node = 0;
        int byteCount = Encoding.UTF8.GetByteCount(name);
        Span<byte> bytes = byteCount <= 1024 ? stackalloc byte[byteCount] : GC.AllocateUninitializedArray<byte>(byteCount);
        Encoding.UTF8.GetBytes(name, bytes);
        fixed (byte* pointer = bytes) Check(ClientImports.ClientNodeFind((int)pointer, bytes.Length, (int)&node));
        return node;
    }
    public static Status Action(ClientActionKind kind, long target = 0, ActionParams parameters = default) => Check(ClientImports.ClientAction((int)kind, target, (int)&parameters, ActionParams.ByteSize));
    /// <summary>Pins the UTF-8 text and extra bytes for the duration of the host call.</summary>
    public static Status Action(ClientActionKind kind, long target, ActionParams parameters, string text, ReadOnlySpan<byte> extra = default)
    {
        int byteCount = Encoding.UTF8.GetByteCount(text);
        Span<byte> textBytes = byteCount <= 1024 ? stackalloc byte[byteCount] : GC.AllocateUninitializedArray<byte>(byteCount);
        Encoding.UTF8.GetBytes(text, textBytes);
        fixed (byte* textPointer = textBytes)
        fixed (byte* extraPointer = extra)
        {
            parameters.Text = (int)textPointer;
            parameters.TextLength = textBytes.Length;
            parameters.Extra = (int)extraPointer;
            parameters.ExtraLength = extra.Length;
            return Action(kind, target, parameters);
        }
    }

    public static Status SendOrder(Order order)
    {
        if (order.Units.Length > Order.MaxUnits) return Check((int)Status.Refused);
        int size = order.EncodedSize;
        Span<byte> bytes = size <= 1024 ? stackalloc byte[size] : GC.AllocateUninitializedArray<byte>(size);
        int length = order.Encode(bytes);
        if (length == 0) return Check((int)Status.Refused);
        fixed (byte* pointer = bytes) return Check(ClientImports.ClientSendOrder((int)pointer, length));
    }
    public static Status SendMessage(ReadOnlySpan<byte> bytes)
    {
        fixed (byte* pointer = bytes)
            return Check(ClientImports.ClientSendMessage((int)pointer, bytes.Length));
    }
    public static Status SetStatus(string status)
    {
        int byteCount = Encoding.UTF8.GetByteCount(status);
        Span<byte> bytes = byteCount <= 1024 ? stackalloc byte[byteCount] : GC.AllocateUninitializedArray<byte>(byteCount);
        Encoding.UTF8.GetBytes(status, bytes);
        fixed (byte* pointer = bytes) return Check(ClientImports.ClientStatus((int)pointer, bytes.Length));
    }
    public static int StorageRead(string key, Span<byte> output)
    {
        int keyByteCount = Encoding.UTF8.GetByteCount(key);
        Span<byte> keyBytes = keyByteCount <= 1024 ? stackalloc byte[keyByteCount] : GC.AllocateUninitializedArray<byte>(keyByteCount);
        Encoding.UTF8.GetBytes(key, keyBytes);
        int length = 0;
        fixed (byte* keyPtr = keyBytes)
        fixed (byte* outputPtr = output)
            Check(ClientImports.ClientStorageRead((int)keyPtr, keyBytes.Length, (int)outputPtr, output.Length, (int)&length));
        return LastStatus == Status.Ok && length >= 0 ? length : 0;
    }
    public static byte[] StorageRead(string key)
    {
        Span<byte> output = stackalloc byte[1024];
        int length = StorageRead(key, output);
        if (LastStatus != Status.Ok || length <= 0) return [];
        if (length <= output.Length) return output[..length].ToArray();
        byte[] result = GC.AllocateUninitializedArray<byte>(length);
        length = StorageRead(key, result);
        return LastStatus == Status.Ok && length >= 0 && length <= result.Length ? result[..length] : [];
    }
    public static Status StorageWrite(string key, ReadOnlySpan<byte> data)
    {
        int keyByteCount = Encoding.UTF8.GetByteCount(key);
        Span<byte> keyBytes = keyByteCount <= 1024 ? stackalloc byte[keyByteCount] : GC.AllocateUninitializedArray<byte>(keyByteCount);
        Encoding.UTF8.GetBytes(key, keyBytes);
        fixed (byte* keyPtr = keyBytes)
        fixed (byte* dataPtr = data) return Check(ClientImports.ClientStorageWrite((int)keyPtr, keyBytes.Length, (int)dataPtr, data.Length));
    }
}
