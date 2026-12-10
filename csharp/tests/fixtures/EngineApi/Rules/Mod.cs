using Vera20k;

public sealed class Mod : RulesModule
{
    public override void OnRules() => Sim.Log("rules hook");
    public override void OnScenarioStart()
    {
        if (Globals.SeatHouse() == Refs.None && Techno.OnMap(101) && !Techno.OnMap(102))
            Sim.Log("rules properties ok");
    }
}
