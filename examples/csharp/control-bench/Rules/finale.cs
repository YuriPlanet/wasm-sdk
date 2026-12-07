using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ControlBench.Simulation.BenchModule;

namespace Examples.ControlBench.Simulation;

internal static class FinaleModule
{
    /** Every mark of the finale. */
    public static string[] MARKS = ["finale.suspend", "finale.resume", "finale.defeat-veto", "finale.defeat", "finale.end", "finale.after-end"];

    // Stages.
    public static long PICK = 1;

    public static long SUSPENDED = 2;

    public static long RESUMED = 3;

    public static long REMOVE = 4;

    public static long DEFEAT = 5;

    public static long END = 6;

    public static long AFTER = 7;

    public static long DONE = 8;

    /** Frames production is watched after an order. */
    public static long WATCH = 45;

    /** Frames each candidate type gets to be under way. */
    public static long QUEUE_LIMIT = 90;

    public static long REMOVE_LIMIT = 150;

    public static long DEFEAT_LIMIT = 450;

    /** Frames the house must stay undefeated after the veto. */
    public static long VETO_HOLD = 10;

    /** The `Production` bit of `ControlDomains` (RFC 0001 6i). */
    public static long DOMAIN_PRODUCTION = 1;

    public static long stageNow = 0;

    /** The frame the stage began. */
    public static long stageAt = 0;

    /** The watched factory (index into the factory tables), the type it builds and its last `Progress` reading. */
    public static int factoryIndex = 0;

    public static long watchedType = 0;

    public static long lastProgress = -1;

    /** The candidate queued now, and whether the finale set the `Production` claim. */
    public static int candidate = 0;

    public static bool claimed = false;

    /** The frame of the first veto, the gate's asks since, and whether the next ask is allowed. */
    public static long vetoedAt = 0;

    public static long asks = 0;

    public static bool allow = false;

    /** The types the finale queues, with their factory: Soviet, which the computer house (Russia) builds. */
    public static string[] CANDIDATE_NAMES = [UnitNames.Conscript, UnitNames.RhinoTank, BuildingNames.TeslaReactor];

    public static int[] CANDIDATE_FACTORIES = [0, 1, 2];

    /** The computer house's factories: `Type`, `Progress` and `Ready` of each kind. */
    public static Prop[] FACTORY_TYPE = [Prop.Factory_Infantry_Type, Prop.Factory_Vehicle_Type, Prop.Factory_Building_Type, Prop.Factory_Defense_Type];

    public static Prop[] FACTORY_PROGRESS = [Prop.Factory_Infantry_Progress, Prop.Factory_Vehicle_Progress, Prop.Factory_Building_Progress, Prop.Factory_Defense_Progress];

    public static Prop[] FACTORY_READY = [Prop.Factory_Infantry_Ready, Prop.Factory_Vehicle_Ready, Prop.Factory_Building_Ready, Prop.Factory_Defense_Ready];

    public static long[] NO_UNITS = new long[0];

    public static long[] PAGE = new long[32];

    public static void Stage(long next, long now)
    {
        stageNow = next;
        stageAt = now;
    }

    /** Whether the finale began (the areas' frame work, records and decisions stop). */
    public static bool FinaleStarted()
    {
        return stageNow != 0;
    }

    /** Whether every step ran. */
    public static bool FinaleDone()
    {
        return stageNow == DONE;
    }

    /** A reading of the computer house, 0 when it cannot be read. */
    public static long Read(Prop prop)
    {
        var v = Sim.Get(Enemy(), prop);
        return Sim.LastStatus == Vera20k.Status.Ok ? v : 0;
    }

    /**
     * Starts the finale on frame `now`: the computer house can pay for what it
     * builds, its `Production` is claimed, and the `Defeat` decision is made
     * before its objects go.
     */
    public static void Begin(int now)
    {
        if (FinaleStarted()) {
            return;
        }
        Stage(PICK, (long)now);
        var foe = Enemy();
        Actions.AddMoney(foe, 10000);
        var domains = Read(Prop.ControlDomains);
        if ((domains & DOMAIN_PRODUCTION) == 0) {
            if (Sim.Set(foe, Prop.ControlDomains, domains | DOMAIN_PRODUCTION) == Vera20k.Status.Ok) {
                claimed = true;
            }
            else {
                BenchFail("finale.suspend", "the Production claim was not taken");
            }
        }
        if (Trigger.On(EventKind.Defeat).Decide(Dispatch.OnDecision(DefeatGate)).Create() == Refs.None) {
            BenchFail("finale.defeat", "the Defeat trigger could not be made");
        }
    }

    /** Every frame once the finale began. */
    public static void FinaleFrame(int at)
    {
        var now = (long)at;
        var since = now - stageAt;
        var s = stageNow;
        if (s == PICK) {
            Pick(now, since);
        }
        else {
            if (s == SUSPENDED) {
                Suspended(now, since);
            }
            else {
                if (s == RESUMED) {
                    Resumed(now, since);
                }
                else {
                    if (s == REMOVE) {
                        RemoveAll(now, since);
                    }
                    else {
                        if (s == DEFEAT) {
                            Defeat(now, since);
                        }
                        else {
                            if (s == END) {
                                if (Actions.EndFor(Player(), Outcome.Win) == Vera20k.Status.Ok) {
                                    Mark("finale.end");
                                    Stage(AFTER, now);
                                }
                                else {
                                    BenchFail("finale.end", "EndFor answered an error");
                                    Stage(DONE, now);
                                }
                            }
                            else {
                                if (s == AFTER && since >= 30) {
                                    Mark("finale.after-end");
                                    Stage(DONE, now);
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    public static void NextCandidate(long now)
    {
        candidate++;
        Stage(PICK, now);
    }

    /**
     * Each candidate in turn: queued on the stage's first frame (skipped while
     * the AI's own factory builds that type), then watched every 3 frames
     * until its build is under way, when `SuspendProduction` goes out. A
     * candidate not under way after `QUEUE_LIMIT` frames gives way to the next.
     */
    public static void Pick(long now, long since)
    {
        var index = candidate;
        if (index >= CANDIDATE_NAMES.Length) {
            BenchFail("finale.suspend", "no candidate type got under way");
            Stage(REMOVE, now);
            return;
        }
        var kind = Rules.TechnoType(CANDIDATE_NAMES[index]);
        if (kind == Refs.None) {
            NextCandidate(now);
            return;
        }
        var f = CANDIDATE_FACTORIES[index];
        var ty = FACTORY_TYPE[f];
        var progress = FACTORY_PROGRESS[f];
        if (since == 1) {
            if (Read(ty) == kind || House.Order(Enemy(), Vera20k.Order.QueueProduction(kind)) != Vera20k.Status.Ok) {
                NextCandidate(now);
            }
            return;
        }
        if (since > QUEUE_LIMIT) {
            NextCandidate(now);
            return;
        }
        if (since < 4 || since % 3 != 0 || Read(ty) != kind) {
            return;
        }
        var p = Read(progress);
        if (p < 1 || p > 90) {
            return;
        }
        var order = new Order(Command.SuspendProduction, 0, kind, NO_UNITS);
        if (House.Order(Enemy(), order) != Vera20k.Status.Ok) {
            BenchFail("finale.suspend", "the order was turned down at once");
            Stage(REMOVE, now);
            return;
        }
        factoryIndex = f;
        watchedType = kind;
        lastProgress = -1;
        Stage(SUSPENDED, now);
    }

    /**
     * The order ran the frame after it was given: `Progress` is read then, and
     * must be the same `WATCH` frames later. Then the same type is queued
     * again, which resumes it.
     */
    public static void Suspended(long now, long since)
    {
        var progress = FACTORY_PROGRESS[factoryIndex];
        if (since == 3) {
            lastProgress = Read(progress);
        }
        if (since < WATCH) {
            return;
        }
        var held = Read(FACTORY_TYPE[factoryIndex]) == watchedType && Read(progress) == lastProgress;
        if (!held) {
            BenchFail("finale.suspend", "the factory went on building");
            Stage(REMOVE, now);
            return;
        }
        Mark("finale.suspend");
        if (House.Order(Enemy(), Vera20k.Order.QueueProduction(watchedType)) != Vera20k.Status.Ok) {
            BenchFail("finale.resume", "the order was turned down at once");
            Stage(REMOVE, now);
            return;
        }
        Stage(RESUMED, now);
    }

    /** The resumed factory moved on: further, finished, or done with the type. */
    public static void Resumed(long now, long since)
    {
        if (since < WATCH) {
            return;
        }
        var moved = Read(FACTORY_PROGRESS[factoryIndex]) > lastProgress || Read(FACTORY_READY[factoryIndex]) != 0 || Read(FACTORY_TYPE[factoryIndex]) != watchedType;
        if (moved) {
            Mark("finale.resume");
        }
        else {
            BenchFail("finale.resume", "the factory stood still");
        }
        Stage(REMOVE, now);
    }

    /** Removes the computer house's units and buildings, a page a frame, until none is left. */
    public static void RemoveAll(long now, long since)
    {
        // The claim goes first: the house is the AI's again until it is gone.
        if (claimed) {
            claimed = false;
            var domains = Read(Prop.ControlDomains);
            Sim.Set(Enemy(), Prop.ControlDomains, domains & ~DOMAIN_PRODUCTION);
        }
        // Units and buildings: `remove` takes no projectile.
        var find = Query.Objects().OwnedBy(Enemy()).Where(Prop.Category, Op.Lt, (long)Category.Projectile);
        // A page can be empty with more to examine after it (`next`).
        long after = 0;
        var count = 0;
        while (true) {
            var page = find.Page(PAGE, after);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                count = 0;
                break;
            }
            if (page.Count == 0 && page.Next != 0) {
                after = page.Next;
                continue;
            }
            count = page.Count;
            break;
        }
        for (var i = 0; i < count; i++) {
            Actions.Remove(PAGE[i]);
        }
        if (count == 0 || since > REMOVE_LIMIT) {
            Stage(DEFEAT, now);
        }
    }

    /** Waits for the gate's veto to hold, then for the allowed defeat. */
    public static void Defeat(long now, long since)
    {
        var defeated = Sim.Get(Enemy(), Prop.IsDefeated) == 1 && Sim.LastStatus == Vera20k.Status.Ok;
        if (!allow) {
            if (vetoedAt != 0 && now >= vetoedAt + VETO_HOLD && asks >= 2) {
                if (defeated) {
                    BenchFail("finale.defeat-veto", "the house was defeated anyway");
                }
                else {
                    Mark("finale.defeat-veto");
                }
                allow = true;
            }
        }
        else {
            if (defeated) {
                Mark("finale.defeat");
                Stage(END, now);
                return;
            }
        }
        if (since > DEFEAT_LIMIT) {
            BenchFail("finale.defeat", "the defeat gate never asked or never defeated");
            Stage(END, now);
        }
    }

    /** The `Defeat` gate for the computer house: vetoed until the veto held, then allowed. */
    public static void DefeatGate(ref DecideRecord d)
    {
        if (d.Event.House != Enemy()) {
            return;
        }
        if (allow) {
            Decision.Set(ref d, 1);
            return;
        }
        Decision.Set(ref d, 0);
        asks++;
        if (vetoedAt == 0) {
            vetoedAt = (long)Sim.Frame();
        }
    }

    public static void Initialize()
    {
    }
}
