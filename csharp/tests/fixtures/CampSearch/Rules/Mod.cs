using Vera20k;
using Examples.MusterField.Simulation;

public sealed class Mod : RulesModule
{
    private CampSearch? search;
    public override void OnScenarioStart() => search = new CampSearch(["AMCV", "GACNST"]);
    public override void OnFrame()
    {
        if (search == null || search.State != CampSearchState.Pending) return;
        var state = search.Advance();
        if (state == CampSearchState.Ready)
        {
            if (search.Player != Refs.House(1) || search.Enemy != Refs.House(3)
                || search.Camp != Cell.At(10, 10) || search.BaseHouses.Count != 2
                || search.BaseHouses[0] != Refs.House(3) || search.BaseHouses[1] != Refs.House(4))
                throw new System.Exception("camp discovery result");
            Sim.Log("camp ready");
        }
        else if (state == CampSearchState.Invalid) Sim.Log("camp invalid: " + search.Error);
        else if (state == CampSearchState.Failed) Sim.Log("camp failed: " + search.LastStatus);
    }
}
