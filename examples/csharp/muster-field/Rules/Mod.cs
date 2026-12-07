using System;
using System.Collections.Generic;
using Vera20k;
using ContentApi = Examples.MusterField.Shared.SharedContentModule;
using BattleApi = Examples.MusterField.Simulation.BattleModule;
using CampaignApi = Examples.MusterField.Simulation.CampaignModule;
using InboxApi = Examples.MusterField.Simulation.InboxModule;
using PerksApi = Examples.MusterField.Simulation.PerksModule;
using ShopApi = Examples.MusterField.Simulation.ShopModule;
using StateApi = Examples.MusterField.Simulation.StateModule;
using static Examples.MusterField.Simulation.TextModule;
using UiApi = Examples.MusterField.Simulation.UiModule;
using WorldApi = Examples.MusterField.Simulation.WorldModule;
using static Examples.MusterField.Simulation.EntryModule;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        SharedContentModule.Initialize();
        SharedDataIndexModule.Initialize();
        SharedWavesModule.Initialize();
        SharedPerksModule.Initialize();
        StateModule.Initialize();
        WorldModule.Initialize();
        PerksModule.Initialize();
        SharedLineModule.Initialize();
        TextModule.Initialize();
        BattleModule.Initialize();
        SharedProtoModule.Initialize();
        CampaignModule.Initialize();
        InboxModule.Initialize();
        SharedCampModule.Initialize();
        ShopModule.Initialize();
        VarsModule.Initialize();
        UiModule.Initialize();
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        EntryModule.Start();
    }

    public override void OnFrame()
    {
        EntryModule.Tick();
    }

    public override void OnMessage(long sender, ReadOnlySpan<byte> data)
    {
        UiApi.Message(sender, data);
    }
}
