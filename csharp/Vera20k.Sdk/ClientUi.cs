using System;
using System.Text;
namespace Vera20k;

public static unsafe partial class Client
{
    public static Status SetBytes(long reference, Prop property, byte[] bytes)
        => SetBytes(reference, property, (ReadOnlySpan<byte>)bytes);

    public static Status SetBytes(long reference, Prop property, ReadOnlySpan<byte> bytes)
    {
        fixed (byte* pointer = bytes) return Check(ClientImports.ClientSetBytes(reference, (int)property, (int)pointer, bytes.Length));
    }
    public static Status SetText(long reference, Prop property, string text) => SetBytes(reference, property, Encoding.UTF8.GetBytes(text));

    public static long CreateNode(NodeKind kind, long parent = 0, params PropValue[] properties)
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
        byte[] bytes = Encoding.UTF8.GetBytes(name);
        fixed (byte* pointer = bytes) Check(ClientImports.ClientNodeFind((int)pointer, bytes.Length, (int)&node));
        return node;
    }
    public static Status Action(ClientActionKind kind, long target = 0, ActionParams parameters = default) => Check(ClientImports.ClientAction((int)kind, target, (int)&parameters, ActionParams.ByteSize));
    /// <summary>Pins the UTF-8 text and extra bytes for the duration of the host call.</summary>
    public static Status Action(ClientActionKind kind, long target, ActionParams parameters, string text, ReadOnlySpan<byte> extra = default)
    {
        byte[] textBytes = Encoding.UTF8.GetBytes(text);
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
        byte[] bytes = order.Encode();
        if (bytes.Length == 0) return Check((int)Status.Refused);
        fixed (byte* pointer = bytes) return Check(ClientImports.ClientSendOrder((int)pointer, bytes.Length));
    }
    public static Status SendMessage(byte[] bytes)
        => SendMessage((ReadOnlySpan<byte>)bytes);

    public static Status SendMessage(ReadOnlySpan<byte> bytes)
    {
        fixed (byte* pointer = bytes)
            return Check(ClientImports.ClientSendMessage((int)pointer, bytes.Length));
    }
    public static Status SetStatus(string status)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(status);
        fixed (byte* pointer = bytes) return Check(ClientImports.ClientStatus((int)pointer, bytes.Length));
    }
    public static byte[] StorageRead(string key)
    {
        byte[] keyBytes = Encoding.UTF8.GetBytes(key);
        byte[] output = new byte[1024];
        int length = 0;
        fixed (byte* keyPtr = keyBytes)
        {
            fixed (byte* outputPtr = output) Check(ClientImports.ClientStorageRead((int)keyPtr, keyBytes.Length, (int)outputPtr, output.Length, (int)&length));
            if (LastStatus == Status.Ok && length > output.Length)
            {
                output = new byte[length];
                fixed (byte* outputPtr = output) Check(ClientImports.ClientStorageRead((int)keyPtr, keyBytes.Length, (int)outputPtr, output.Length, (int)&length));
            }
        }
        if (LastStatus != Status.Ok || length < 0 || length > output.Length) return new byte[0];
        byte[] data = new byte[length];
        for (int i = 0; i < length; i++) data[i] = output[i];
        return data;
    }
    public static Status StorageWrite(string key, byte[] data)
        => StorageWrite(key, (ReadOnlySpan<byte>)data);

    public static Status StorageWrite(string key, ReadOnlySpan<byte> data)
    {
        byte[] keyBytes = Encoding.UTF8.GetBytes(key);
        fixed (byte* keyPtr = keyBytes)
        fixed (byte* dataPtr = data) return Check(ClientImports.ClientStorageWrite((int)keyPtr, keyBytes.Length, (int)dataPtr, data.Length));
    }
}
