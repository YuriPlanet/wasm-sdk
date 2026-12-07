using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.UiReinforcements.Interface.EntryModule;

namespace Examples.UiReinforcements.Interface;

public sealed class Mod : ClientModule
{
    public override void OnInit()
    {
        EntryModule.Initialize();
    }

    public override void OnStart()
    {
        var button = Ui.Find("BuyReinforcements");
        if (button == Refs.None) {
            button = Ui.CreateWith(NodeKind.Button, Refs.None, new NodeProperties().At(16, 120).Size(180, 24));
        }
        if (button == Refs.None) {
            Client.Log("ui-reinforcements: no button");
            return;
        }
        Node.SetLabel(button, "Reinforcements: Rhino tank, $2000");
        Node.SetClickable(button, true);
        buy = button;
    }

    public override void OnRender(float dt, float alpha)
    {
        if (buy == Refs.None) {
            return;
        }
        // Observers have no house, and scope 0 is no house variable's.
        var me = Client.Viewer();
        var show = false;
        if (me != Refs.None) {
            var bought = BOUGHT.Get(me);
            show = Client.LastStatus == Vera20k.Status.Ok && bought == 0;
        }
        Node.SetVisible(buy, show);
    }

    public override void OnEvents(ReadOnlySpan<ClientEventRecord> events)
    {
        foreach (var record in events)
        {
            if (record.Kind == (int)ClientEvent.Click)
            {
            var e = record;
            if (e.Reference == buy && Client.SendMessage(BUY_MESSAGE) != Vera20k.Status.Ok) {
                // Spectators, or over the message rate.
                Client.Log("ui-reinforcements: the message was refused");
            }
            }
            if (record.Kind == (int)ClientEvent.Notify)
            {
            var e = record;
            if (REINFORCED.Is(e)) {
                Local.PlaySpeech("EVA_ReinforcementsHaveArrived");
            }
            }
        }
    }
}
