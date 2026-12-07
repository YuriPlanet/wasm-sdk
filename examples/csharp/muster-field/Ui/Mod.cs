using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.MusterField.Shared.SharedCampModule;
using ContentApi = Examples.MusterField.Shared.SharedContentModule;
using static Examples.MusterField.Shared.SharedDataIndexModule;
using static Examples.MusterField.Shared.SharedLineModule;
using PerksApi = Examples.MusterField.Shared.SharedPerksModule;
using ProtoApi = Examples.MusterField.Shared.SharedProtoModule;
using WavesApi = Examples.MusterField.Shared.SharedWavesModule;
using static Examples.MusterField.Interface.VarsModule;
using static Examples.MusterField.Interface.EntryModule;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Interface;

public sealed class Mod : ClientModule
{
    public override void OnInit()
    {
        SharedCampModule.Initialize();
        SharedContentModule.Initialize();
        SharedDataIndexModule.Initialize();
        SharedLineModule.Initialize();
        SharedPerksModule.Initialize();
        SharedProtoModule.Initialize();
        SharedWavesModule.Initialize();
        VarsModule.Initialize();
        EntryModule.Initialize();
    }

    public override void OnStart()
    {
        EntryModule.Start();
    }

    public override void OnRender(float dt, float alpha)
    {
        EntryModule.Render(dt, alpha);
    }

    public override void OnEvents(ReadOnlySpan<ClientEventRecord> events)
    {
        foreach (var record in events)
        {
            if (record.Kind == (int)ClientEvent.Click)
            {
            EntryModule.OnClick(record);
            }
        }
    }
}
