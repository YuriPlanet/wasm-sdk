using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.KillStars.Interface.EntryModule;

namespace Examples.KillStars.Interface;

public sealed class Mod : ClientModule
{
    public override void OnInit()
    {
        EntryModule.Initialize();
    }

    public override void OnRender(float dt, float alpha)
    {
        if (registered) {
            return;
        }
        registered = true;
        List<string> templates = ["Name=Stars\nCategory=Vehicle,Infantry\nHideNative=Marks\n" + "When1=AtLeast,Var:Level,1\nWhen2=AtMost,Var:Level,9\n" + "Element1=Segments,-16,-36,4,4,4,0,9,Var:Level/9,pips.shp", "Name=Elite\nCategory=Vehicle,Infantry\nWhen1=AtLeast,Var:Level,10\n" + "Element1=Number,-16,-40,Var:Level,#FFD020", "Name=Kills\nCategory=Vehicle,Infantry\nWhen1=AtLeast,Var:Kills,1\n" + "Element1=Number,18,-44,Var:Kills,#FFFFFF"];
        for (var i = 0; i < templates.Count; i++) {
            if (StatusTemplates.Set(templates[i]) != Vera20k.Status.Ok) {
                Client.Log("kill-stars: template " + i.ToString() + " was refused");
            }
        }
    }
}
