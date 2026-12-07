using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ControlBench.Simulation.BenchModule;
using static Examples.ControlBench.Simulation.StateModule;
using static Examples.ControlBench.Simulation.RecordsModule;
using static Examples.ControlBench.Simulation.SetupModule;
using static Examples.ControlBench.Simulation.StepsModule;
using static Examples.ControlBench.Simulation.TeamsModule;

namespace Examples.ControlBench.Simulation;

internal static class TriggersModule
{
    /** Every mark this area reaches in the bench scene. */
    public static string[] MARKS = ["triggers.create", "triggers.bind", "triggers.unbind", "triggers.remove", "triggers.bind-type", "triggers.bind-weapon", "triggers.bind-warhead", "triggers.bind-projectile", "triggers.bind-cell", "triggers.prop-enabled", "triggers.prop-house", "triggers.prop-repeat", "triggers.ev-take-damage", "triggers.ev-killed-warhead", "triggers.ev-fire", "triggers.ev-timer", "triggers.ev-timer-object", "triggers.ev-attacked-by", "triggers.ev-birth", "triggers.ev-transport-entered", "triggers.ev-passenger-added", "triggers.ev-transport-exited", "triggers.ev-passenger-removed", "triggers.ev-house-transferred", "triggers.ev-mind-control", "triggers.ev-sw-launched", "triggers.ev-mod-start", "triggers.ev-mod-stacks", "triggers.ev-mod-expire", "triggers.ev-module-event", "triggers.ev-module-global", "triggers.ev-stock-attacked", "triggers.ev-stock-destroyed", "triggers.ev-stock-house", "triggers.ev-stock-logic", "triggers.ev-cell-row", "triggers.ev-cell-column", "triggers.poll-property", "triggers.poll-money", "triggers.poll-variable", "triggers.poll-power", "triggers.poll-modifier-count", "triggers.poll-distance", "triggers.filter-subject", "triggers.filter-other", "triggers.filter-house", "triggers.imm-heal", "triggers.imm-add-money", "triggers.chain", "triggers.act-launch-sw", "triggers.act-remove", "triggers.act-kill", "triggers.act-damage", "triggers.act-create", "triggers.act-clear-target", "triggers.act-add-money", "triggers.act-set-owner", "triggers.act-set-var", "triggers.act-detonate-warhead", "triggers.act-log", "triggers.act-heal", "triggers.act-set-mission", "triggers.act-spawn-anim", "triggers.act-detonate-weapon", "triggers.act-add-experience", "triggers.act-add-ammo", "triggers.act-teleport", "triggers.act-clear-disguise", "triggers.act-clear-mind-control", "triggers.act-convert", "triggers.act-convert-timed", "triggers.act-set-score", "triggers.act-add-score", "triggers.act-set-property", "triggers.act-modify", "triggers.act-remove-modifiers", "triggers.act-fire-weapon", "triggers.act-attach-anim", "triggers.act-allow-type", "triggers.act-add-passenger", "triggers.act-raise-event", "triggers.stock-timer", "triggers.stock-local", "triggers.stock-reveal", "triggers.order-move", "triggers.order-guard", "triggers.order-attack", "triggers.order-stop", "triggers.order-scatter", "triggers.order-queue", "triggers.order-rejected", "triggers.claim", "triggers.claim-human", "triggers.ini-trigger", "triggers.team-lookup", "triggers.ev-birth-reinforce", "triggers.ev-birth-reinforce-at", "triggers.ev-birth-chrono", "triggers.ev-birth-building"];

    /** Registers module event `name` into `slot`. */
    public static void Event(int slot, string name, EventScope scope)
    {
        var id = Ini.Event(name, scope);
        if ((int)id != -1) {
            St(slot, id);
        }
        else {
            BenchFail("triggers.ev-module-event", "ini::event failed");
        }
    }

    /** The initialization: the module events this area raises (RFC 0001 section 6h). */
    public static void Init()
    {
        Event(PING, "Bench.TrigPing", EventScope.Object);
        Event(PONG, "Bench.TrigPong", EventScope.Object);
        Event(GLOBAL_EVENT, "Bench.TrigAll", EventScope.Global);
    }

    /** `onScenarioStart`. */
    public static void Start()
    {
    }

    /** The frame the arena opens: the houses and `arena` are known. */
    public static void Open()
    {
        St(OPENED, (long)Sim.Frame());
        St(ARENA, Arena(TRIGGERS));
        SetupModule.Lookups();
    }

    /** Every later frame. */
    public static void Frame(int at)
    {
        var t = (long)at - Ld(OPENED);
        SetupStep(t);
        StepsStep(t);
        TeamsStep(t);
    }

    public static void Initialize()
    {
        // The module's one named action: the INI trigger's `Wasm:benchIniDog`.
        Dispatch.NamedAction("benchIniDog", IniDog);
    }
}
