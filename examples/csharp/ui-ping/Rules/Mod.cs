using System;
using Vera20k;

public sealed class Mod : RulesModule
{
    private readonly Notification pong = new("Pong");

    public override void OnMessage(long sender, ReadOnlySpan<byte> data)
    {
        if (data.Length != 1 || data[0] != 7)
            return;

        Actions.AddMoney(sender, 1);
        pong.Send(sender, data);
        Sim.Log("UI-PING message");
    }
}
