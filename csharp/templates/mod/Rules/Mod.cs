using Shared;
using Vera20k;

public sealed class Mod : RulesModule
{
    private readonly GlobalVar frames = new(ModNames.FrameCount);

    public override void OnInit()
    {
        Dispatch.NamedAction(ModNames.Hello, OnHello);
        Sim.Log("C# rules initialized");
    }

    public override void OnScenarioStart() => Sim.Log("C# scenario started");

    public override void OnFrame() => frames.Set(Sim.Frame());

    private static void OnHello(EventRecord record) => Sim.Log("Hello from C#");
}
