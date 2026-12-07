using System;
using Vera20k;

public sealed class Mod : ClientModule
{
    private int frames;
    private readonly NotifyName pong = new("Pong");

    public override void OnStart() => Client.Log("UI-PING started");

    public override void OnRender(float elapsed, float interpolation)
    {
        frames++;
        if (frames != 120 || Client.Viewer() == Refs.None)
            return;

        Status status = Client.SendMessage(new byte[] { 7 });
        Client.Log(status == Status.Ok ? "UI-PING sent" : "UI-PING refused");
    }

    public override void OnEvents(ReadOnlySpan<ClientEventRecord> events)
    {
        foreach (ClientEventRecord record in events)
        {
            if (!pong.Is(record))
                continue;

            ReadOnlySpan<byte> payload = record.Payload;
            if (payload.Length == 1 && payload[0] == 7)
                Client.Log("UI-PING pong");
        }
    }
}
