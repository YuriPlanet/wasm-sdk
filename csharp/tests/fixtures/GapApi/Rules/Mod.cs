using Vera20k;
public sealed class Mod : RulesModule
{
    public override void OnInit() => Checks.Register();
    public override void OnScenarioStart() => Checks.Start();
    public override void OnFrame() => Checks.Advance();
}
