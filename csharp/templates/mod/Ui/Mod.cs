using Shared;
using Vera20k;

public sealed class Mod : ClientModule
{
    public override void OnInit() => Client.Log("C# UI initialized");

    public override void OnStart() => Client.SetStatus(ModNames.DisplayName + " ready");
}
