using System;
using Vera20k;

public sealed class Mod : NetModule
{
    public override int OnInit() => Net.ReportStatus(0, "初始化");
    public override int OnHostStart(int primaryPort, int alternatePort)
    {
        if (primaryPort != 1234 || alternatePort != 1235) return -1;
        if (Net.SetShareAddress(new string('界', 171)) != NetError.Invalid ||
            Net.SetShareAddress("") != NetError.Invalid || Net.SetShareAddress("\u3000room") != NetError.Invalid ||
            Net.SetShareAddress("room ") != NetError.Invalid || Net.SetShareAddress("a\0b") != NetError.Invalid ||
            Net.SetShareAddress("a\u009fb") != NetError.Invalid) return -2;
        if (Net.SetShareAddress(new string('界', 170) + "ab") != NetError.Ok) return -3;
        int status = Net.SetShareAddress("本地:1234");
        Console.WriteLine("邀请已发布");
        return status;
    }
    public override int OnConnect(string address) => address == "本地:1234" ? 0x0ac80102 : -1;

    public override int OnPoll(long elapsedMs)
    {
        if (elapsedMs != 4294967297L) return -1;
        Span<byte> bytes = stackalloc byte[Net.MaxDatagramBytes];
        if (Net.PollOutbound(bytes, out var header) != 3 || header.PeerV4 != 0x0ac80102 ||
            header.SourcePort != 1234 || header.DestinationPort != 5678 || header.Flags != 0x81234567 ||
            bytes[2] != 255) return -2;
        int udp = Net.UdpBind(4, 1234);
        if (udp != 7 || Net.UdpLocalAddr(udp, out string local) != 14 || local != "127.0.0.1:1234" ||
            Net.UdpSendTo(udp, local, bytes[..3]) != 3 || Net.UdpRecvFrom(udp, bytes, out string sender) != 2 ||
            sender != "127.0.0.1:5678" || bytes[1] != 42 || Net.UdpClose(udp) != 0) return -3;
        if (Net.DeliverDatagram(header.PeerV4, header.DestinationPort, header.SourcePort, bytes[..2]) != 0) return -4;
        int tcp = Net.TcpConnect("localhost", 1235);
        if (tcp != 8 || Net.TcpPollReady(tcp) != 0 || Net.TcpWrite(tcp, bytes[..2]) != 2 ||
            Net.TcpRead(tcp, bytes) != NetError.Again || Net.TcpClose(tcp) != 0) return -5;
        if (Net.PollOutbound(bytes, out header) != NetError.Again || header.PeerV4 != 0) return -6;
        return Net.Wait(2);
    }

    public override int OnStop() => Net.ReportStatus(0, "stop");
}
