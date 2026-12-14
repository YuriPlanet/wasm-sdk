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

    private static CampSearch? opening;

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

    public static void OpenCamp()
    {
        opening ??= new CampSearch(BASE_TYPES);
        var state = opening.Advance();
        if (state == CampSearchState.Pending) return;
        if (state != CampSearchState.Ready) {
            StateApi.SetPhase(StateApi.OVER);
            Sim.Log(opening.Error);
            return;
        }
        StateApi.SetSides(opening.Player, opening.Enemy, opening.Camp);
        foreach (long house in opening.BaseHouses) WorldApi.ClearForces(house);
        WorldApi.ClearForces(opening.Player);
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
        opening = null;
    }
}
