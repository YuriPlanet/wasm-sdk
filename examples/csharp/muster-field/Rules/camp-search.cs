using System.Collections.Generic;
using Vera20k;

namespace Examples.MusterField.Simulation;

internal enum CampSearchState { Pending, Ready, Invalid, Failed }

// Discovery only: do not remove units or change the phase before all cursors end.
// Advance performs at most one find, and EntryModule calls it once per frame.
internal sealed class CampSearch
{
    private readonly string[] baseTypes;
    private readonly long[] page = new long[16];
    private readonly List<long> computers = new();
    internal readonly List<long> BaseHouses = new();
    private QuerySearch? search;
    private long after;
    private int stage, humanCount, computerIndex, typeIndex;
    internal CampSearchState State { get; private set; }
    internal Status LastStatus { get; private set; }
    internal string Error { get; private set; } = "";
    internal long Player { get; private set; }
    internal long Enemy { get; private set; }
    internal long Camp { get; private set; }

    internal CampSearch(string[] baseTypes) { this.baseTypes = (string[])baseTypes.Clone(); }

    private CampSearchState Stop(CampSearchState state, string error)
    {
        Error = error;
        return State = state;
    }

    internal CampSearchState Advance()
    {
        if (State != CampSearchState.Pending) return State;
        if (stage == 0 || stage == 2)
        {
            bool humans = stage == 0;
            var result = Query.Houses().Where(Prop.IsHuman, Op.Eq, humans ? 1 : 0).Page(page, after);
            LastStatus = Sim.LastStatus;
            if (LastStatus != Status.Ok) return Stop(CampSearchState.Failed, "佣兵点兵场：阵营查询失败。");
            for (int i = 0; i < result.Count; i++)
            {
                if (humans) { Player = page[i]; humanCount++; }
                else computers.Add(page[i]);
            }
            after = result.Next;
            if (humans && humanCount > 1)
                return Stop(CampSearchState.Invalid, "佣兵点兵场只支持一名玩家。");
            if (after != 0) return State;
            if (humans && humanCount != 1)
                return Stop(CampSearchState.Invalid, "佣兵点兵场只支持一名玩家。");
            stage++;
            return State;
        }
        if (stage == 1)
        {
            search ??= Query.Objects().OwnedBy(Player).SearchFirst();
            var state = search.Advance();
            LastStatus = search.LastStatus;
            if (state == SearchState.Pending) return State;
            if (state == SearchState.Failed) return Stop(CampSearchState.Failed, "佣兵点兵场：玩家落点查询失败。");
            if (state == SearchState.NotFound)
                return Stop(CampSearchState.Invalid, "佣兵点兵场需要玩家的起始单位。");
            Camp = Sim.Get(search.Result, Prop.Cell);
            LastStatus = Sim.LastStatus;
            if (LastStatus != Status.Ok) return Stop(CampSearchState.Failed, "佣兵点兵场：玩家落点读取失败。");
            search = null;
            stage++;
            return State;
        }
        if (computerIndex == computers.Count)
        {
            if (Enemy == Refs.None)
                return Stop(CampSearchState.Invalid, "佣兵点兵场需要一个电脑对手，并打开“基地”选项。");
            return State = CampSearchState.Ready;
        }
        if (typeIndex == baseTypes.Length)
        {
            computerIndex++;
            typeIndex = 0;
            return State;
        }
        if (search == null)
        {
            long type = Rules.TechnoType(baseTypes[typeIndex]);
            LastStatus = Sim.LastStatus;
            if (type == Refs.None)
            {
                if (LastStatus != Status.NotFound)
                    return Stop(CampSearchState.Failed, "佣兵点兵场：基地类型查询失败。");
                typeIndex++;
                return State;
            }
            search = Query.Objects().OwnedBy(computers[computerIndex]).OfType(type).SearchFirst();
        }
        var found = search.Advance();
        LastStatus = search.LastStatus;
        if (found == SearchState.Pending) return State;
        if (found == SearchState.Failed) return Stop(CampSearchState.Failed, "佣兵点兵场：电脑基地查询失败。");
        search = null;
        if (found == SearchState.Found)
        {
            long house = computers[computerIndex++];
            BaseHouses.Add(house);
            if (Enemy == Refs.None) Enemy = house;
            typeIndex = 0;
        }
        else typeIndex++;
        return State;
    }
}
