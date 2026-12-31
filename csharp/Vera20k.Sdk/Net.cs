using System;
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;

namespace Vera20k;

/// <summary>Transport worker for net.wasm. Callbacks run on the engine's network worker.</summary>
public abstract unsafe class NetModule
{
    // The worker transfers one UTF-8 address at a time, across separate calls to alloc/connect/free.
    private byte* address;
    private int size;

    public virtual int OnInit() => 0;
    public virtual int OnHostStart(int primaryPort, int alternatePort) => NetError.NotImplemented;
    /// <summary>Return a virtual IPv4 address in 10.200.0.0/16 as a positive integer, or a negative error.</summary>
    public virtual int OnConnect(string address) => NetError.NotImplemented;
    /// <summary>Elapsed milliseconds since the worker started.</summary>
    public abstract int OnPoll(long elapsedMs);
    /// <summary>Best effort. The host can interrupt the worker before this callback.</summary>
    public virtual int OnStop() => 0;

    public int Alloc(int length)
    {
        if (address != null || length is <= 0 or > Net.MaxShareAddressBytes) return -1;
        address = (byte*)NativeMemory.Alloc((nuint)length);
        size = length;
        return (int)address;
    }

    public int Connect(int pointer, int length)
    {
        if (address == null || pointer != (int)address || length != size) return NetError.Invalid;
        return OnConnect(Encoding.UTF8.GetString(new ReadOnlySpan<byte>(address, size)));
    }

    public void Free(int pointer, int length)
    {
        if (address == null || pointer != (int)address || length != size) return;
        NativeMemory.Free(address);
        address = null;
        size = 0;
    }
}

public static class NetError
{
    public const int Ok = 0;
    public const int Permission = -1;
    public const int Again = -11;
    public const int Access = -13;
    public const int Invalid = -22;
    public const int TooManyFiles = -24;
    public const int ConnectionReset = -104;
    public const int TimedOut = -110;
    public const int NotImplemented = -38;
}

public readonly struct DatagramHeader
{
    public readonly int PeerV4;
    public readonly ushort SourcePort;
    public readonly ushort DestinationPort;
    public readonly uint Flags;

    internal DatagramHeader(ReadOnlySpan<byte> bytes)
    {
        PeerV4 = BinaryPrimitives.ReadInt32BigEndian(bytes);
        SourcePort = BinaryPrimitives.ReadUInt16LittleEndian(bytes[4..]);
        DestinationPort = BinaryPrimitives.ReadUInt16LittleEndian(bytes[6..]);
        Flags = BinaryPrimitives.ReadUInt32LittleEndian(bytes[8..]);
    }
}

/// <summary>Transport imports return a nonnegative result or a negative NetError code.</summary>
public static unsafe class Net
{
    public const int MaxDatagramBytes = 2048;
    public const int MaxShareAddressBytes = 512;
    public const int MaxLogBytes = 4096;

    public static int UdpBind(int family, int port) => NetImports.UdpBind(family, port);
    public static int UdpClose(int handle) => NetImports.UdpClose(handle);
    public static int UdpLocalAddr(int handle, out string address)
    {
        Span<byte> bytes = stackalloc byte[128];
        int n;
        fixed (byte* p = bytes) n = NetImports.UdpLocalAddr(handle, (int)p, bytes.Length);
        address = (uint)n <= (uint)bytes.Length ? Encoding.UTF8.GetString(bytes[..n]) : "";
        return n;
    }

    public static int UdpSendTo(int handle, string address, ReadOnlySpan<byte> data)
    {
        int length = Encoding.UTF8.GetByteCount(address);
        if (length is < 1 or > 128 || data.Length > MaxDatagramBytes) return NetError.Invalid;
        Span<byte> bytes = stackalloc byte[length];
        Encoding.UTF8.GetBytes(address, bytes);
        fixed (byte* p = bytes, d = data)
            return NetImports.UdpSendTo(handle, (int)p, length, (int)d, data.Length);
    }

    public static int UdpRecvFrom(int handle, Span<byte> data, out string address)
    {
        Span<byte> bytes = stackalloc byte[128];
        int n;
        fixed (byte* p = bytes, d = data)
            n = NetImports.UdpRecvFrom(handle, (int)p, bytes.Length, (int)d, data.Length);
        address = "";
        if (n >= 0)
        {
            int end = bytes.IndexOf((byte)0);
            address = Encoding.UTF8.GetString(end < 0 ? bytes : bytes[..end]);
        }
        return n;
    }

    /// <summary>Plain TCP only. The engine currently ignores the ABI's TLS flag.</summary>
    public static int TcpConnect(string host, int port)
    {
        int length = Encoding.UTF8.GetByteCount(host);
        if (length is < 1 or > 255 || port is < 1 or > 65535) return NetError.Invalid;
        Span<byte> bytes = stackalloc byte[length];
        Encoding.UTF8.GetBytes(host, bytes);
        fixed (byte* p = bytes) return NetImports.TcpConnect((int)p, length, port, 0);
    }

    public static int TcpPollReady(int handle) => NetImports.TcpPollReady(handle);
    public static int TcpClose(int handle) => NetImports.TcpClose(handle);
    public static int TcpRead(int handle, Span<byte> data)
    {
        fixed (byte* p = data) return NetImports.TcpRead(handle, (int)p, data.Length);
    }

    public static int TcpWrite(int handle, ReadOnlySpan<byte> data)
    {
        fixed (byte* p = data) return NetImports.TcpWrite(handle, (int)p, data.Length);
    }

    public static int DeliverDatagram(int peerV4, int sourcePort, int destinationPort, ReadOnlySpan<byte> data)
    {
        fixed (byte* p = data)
            return NetImports.GameDeliverDatagram(peerV4, sourcePort, destinationPort, (int)p, data.Length);
    }

    /// <summary>The host dequeues before checking capacity. Supply MaxDatagramBytes to avoid losing a packet.</summary>
    public static int PollOutbound(Span<byte> data, out DatagramHeader header)
    {
        Span<byte> bytes = stackalloc byte[12];
        int n;
        fixed (byte* p = bytes, d = data)
            n = NetImports.GamePollOutbound((int)p, (int)d, data.Length);
        header = n < 0 ? default : new DatagramHeader(bytes);
        return n;
    }

    public static int Wait(int timeoutMs) => NetImports.NetWait(timeoutMs);

    /// <summary>Publish a LAN invitation. Invalid input leaves the previous invitation intact.</summary>
    public static int SetShareAddress(string address)
    {
        // The worker accepts any UTF-8 string up to 512 bytes, but the LAN service
        // treats an invalid Ready address as a failed transport.
        if (string.IsNullOrEmpty(address) || address.Length > MaxShareAddressBytes ||
            char.IsWhiteSpace(address[0]) || char.IsWhiteSpace(address[^1])) return NetError.Invalid;
        foreach (char c in address)
            if (char.IsControl(c)) return NetError.Invalid;
        int length = Encoding.UTF8.GetByteCount(address);
        if (length > MaxShareAddressBytes) return NetError.Invalid;
        Span<byte> bytes = stackalloc byte[length];
        Encoding.UTF8.GetBytes(address, bytes);
        fixed (byte* p = bytes) return NetImports.NetSetShareAddress((int)p, length);
    }

    /// <summary>Replaces the invitation with Error (negative code) or Bootstrapping (otherwise).</summary>
    public static int ReportStatus(int code, string message)
    {
        int length = Encoding.UTF8.GetByteCount(message);
        if (length > MaxLogBytes) return NetError.Invalid;
        Span<byte> bytes = stackalloc byte[length];
        Encoding.UTF8.GetBytes(message, bytes);
        fixed (byte* p = bytes) return NetImports.NetReportStatus(code, (int)p, length);
    }
}
