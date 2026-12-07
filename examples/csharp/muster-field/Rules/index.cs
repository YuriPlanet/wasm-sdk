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

using Examples.MusterField.Shared;

namespace Examples.MusterField.Simulation;

internal static class EntryModule
{
    /** What a computer opponent starts with or deploys into. */
    public static string[] BASE_TYPES = [UnitNames.AlliedMcv, UnitNames.SovietMcv, UnitNames.YuriMcv, BuildingNames.AlliedConstructionYard, BuildingNames.SovietConstructionYard, BuildingNames.YuriConstructionYard];

    public static long[] HUMANS = new long[2];

    public static long[] HOUSES = new long[16];

    /** Runs as the engine executes a player's order. It may only read the game. */
    public static void Command(ref DecideRecord decision)
    {
        var unit = decision.Event.Subject;
        var phase = StateApi.phase;
        if (phase == StateApi.WAITING || !ShopApi.Owns(unit)) {
            return;
        }
        var verdict = phase == StateApi.MUSTER ? ShopApi.Judge(unit) : ShopApi.REFUSE;
        if (verdict == ShopApi.ALLOW) {
            return;
        }
        Decision.Set(ref decision, 0);
        if (verdict == ShopApi.QUEUE) {
            InboxApi.Queue(unit, (int)decision.Event.Value, decision.Event.Cell);
        }
    }

    /** No house is out while the field is empty between the phases. */
    public static void Defeat(ref DecideRecord decision)
    {
        var house = decision.Event.House;
        var playing = StateApi.phase == StateApi.MUSTER || StateApi.phase == StateApi.BATTLE;
        if (playing && (house == StateApi.Player() || house == StateApi.Enemy())) {
            Decision.Set(ref decision, 0);
        }
    }

    public static void Start()
    {
        var trigger = Trigger.On(EventKind.CommandAllowed).Decide(Dispatch.OnDecision(Command)).Create();
        if (trigger == Refs.None) {
            Sim.Log("佣兵点兵场：触发器创建失败。");
            return;
        }
        var count = ContentApi.MERCS.Length + ShopApi.CRATES.Length + 1;
        for (var at = 0; at < count; at++) {
            var id = at < ContentApi.MERCS.Length ? ContentApi.MERCS[at].id : at < ContentApi.MERCS.Length + ShopApi.CRATES.Length ? ShopApi.CRATES[at - ContentApi.MERCS.Length] : ShopApi.OFFICER;
            var ty = Rules.TechnoType(id);
            if (ty == Refs.None || TriggerRef.Bind(trigger, ty) != Vera20k.Status.Ok) {
                Say(new Line().Text("佣兵点兵场：规则里缺少单位 ").Text(id));
            }
        }
        if (Trigger.On(EventKind.Defeat).Decide(Dispatch.OnDecision(Defeat)).Create() == Refs.None) {
            Sim.Log("佣兵点兵场：触发器创建失败。");
        }
    }

    public static bool HasBase(long house)
    {
        for (var at = 0; at < BASE_TYPES.Length; at++) {
            var ty = Rules.TechnoType(BASE_TYPES[at]);
            if (ty != Refs.None && Query.Objects().OwnedBy(house).OfType(ty).First() != Refs.None) {
                return true;
            }
        }
        return false;
    }

    public static void OpenCamp()
    {
        var found = Query.Houses().Where(Prop.IsHuman, Op.Eq, 1).Page(HUMANS, 0);
        if (Sim.LastStatus != Vera20k.Status.Ok || found.Count != 1) {
            StateApi.SetPhase(StateApi.OVER);
            Sim.Log("佣兵点兵场只支持一名玩家。");
            return;
        }
        long player = HUMANS[0];
        var first = Query.Objects().OwnedBy(player).First();
        var campCell = Sim.Get(first, Prop.Cell);
        var campRead = Sim.LastStatus == Vera20k.Status.Ok;
        var page = Query.Houses().Where(Prop.IsHuman, Op.Eq, 0).Page(HOUSES, 0);
        var computers = Sim.LastStatus == Vera20k.Status.Ok ? page.Count : 0;
        long enemy = Refs.None;
        for (var at = 0; at < computers; at++) {
            long house = HOUSES[at];
            if (HasBase(house)) {
                if (enemy == Refs.None) {
                    enemy = house;
                }
                WorldApi.ClearForces(house);
            }
        }
        if (!campRead || enemy == Refs.None) {
            StateApi.SetPhase(StateApi.OVER);
            Sim.Log("佣兵点兵场需要一个电脑对手，并打开“基地”选项。");
            return;
        }
        StateApi.SetSides(player, enemy, campCell);
        WorldApi.ClearForces(player);
        Actions.RevealAll();
        CampaignApi.Begin();
        Muster();
    }

    public static void Muster()
    {
        StateApi.SetPhase(StateApi.MUSTER);
        CampaignApi.Announce();
        ShopApi.Open();
    }

    public static void StartBattle()
    {
        InboxApi.Clear();
        ShopApi.Close();
        StateApi.SetPhase(StateApi.BATTLE);
        BattleApi.Start();
    }

    public static void AfterBattle(bool won, long kills)
    {
        var next = CampaignApi.Settle(won, kills);
        if (next == CampaignApi.NEXT_MUSTER) {
            Muster();
        }
        else {
            if (next == CampaignApi.NEXT_VICTORY) {
                Finish(Outcome.Win, "八波袭击全部击退，佣兵团名扬天下！");
            }
            else {
                Finish(Outcome.Lose, "最后一面军旗倒下，营地失守。");
            }
        }
    }

    public static void Finish(Outcome outcome, string text)
    {
        StateApi.SetPhase(StateApi.OVER);
        Sim.Log(text);
        Actions.EndFor(StateApi.Player(), outcome);
    }

    public static void Tick()
    {
        var now = Sim.Frame();
        var phase = StateApi.phase;
        if (phase == StateApi.WAITING) {
            // The starting units are on the map by the second frame.
            if (now >= 2) {
                OpenCamp();
            }
        }
        else {
            if (phase == StateApi.MUSTER) {
                var count = InboxApi.Take();
                if (count > 0 && ShopApi.Apply(count)) {
                    StartBattle();
                }
            }
            else {
                if (phase == StateApi.BATTLE) {
                    PerksApi.BattleTick(now);
                    var report = BattleApi.Tick(now);
                    if (report != BattleApi.UNDECIDED) {
                        AfterBattle(report == BattleApi.REPORT_WON, BattleApi.reportKills);
                    }
                }
            }
        }
        UiApi.Publish();
    }

    public static void Initialize()
    {
    }
}
