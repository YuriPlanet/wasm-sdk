using Vera20k;

public sealed class Mod : ClientModule
{
    public override void OnStart() => Client.SetStatus("C# minimal-rules loaded");
}
