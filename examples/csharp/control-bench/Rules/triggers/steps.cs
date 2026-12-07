using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ControlBench.Simulation.BenchModule;
using static Examples.ControlBench.Simulation.StateModule;

namespace Examples.ControlBench.Simulation;

internal static class StepsModule
{
    /** The work of frame `t` after the arena opened. */
    public static void StepsStep(long t)
    {
        if (t == 6) {
            Claim();
        }
        else {
            if (t == 8) {
                StockActions();
            }
            else {
                if (t == 9) {
                    ReleaseClaim();
                }
                else {
                    if (t == 10) {
                        Damage();
                    }
                    else {
                        if (t == 12) {
                            YuriAttack();
                        }
                        else {
                            if (t == 14) {
                                Heal();
                            }
                            else {
                                if (t == 18) {
                                    SetProperty();
                                }
                                else {
                                    if (t == 22) {
                                        DetonateWarhead();
                                    }
                                    else {
                                        if (t == 26) {
                                            DetonateWeapon();
                                        }
                                        else {
                                            if (t == 30) {
                                                RaisePing();
                                            }
                                            else {
                                                if (t == 32) {
                                                    RaiseGlobal();
                                                }
                                                else {
                                                    if (t == 34) {
                                                        AddMoney();
                                                    }
                                                    else {
                                                        if (t == 36) {
                                                            Score();
                                                        }
                                                        else {
                                                            if (t == 38) {
                                                                AllowType();
                                                            }
                                                            else {
                                                                if (t == 40) {
                                                                    Animations();
                                                                }
                                                                else {
                                                                    if (t == 42) {
                                                                        LogAction();
                                                                    }
                                                                    else {
                                                                        if (t == 44) {
                                                                            Modify();
                                                                        }
                                                                        else {
                                                                            if (t == 50) {
                                                                                PutDog();
                                                                            }
                                                                            else {
                                                                                if (t == 60) {
                                                                                    RemoveModifiers();
                                                                                }
                                                                                else {
                                                                                    if (t == 64) {
                                                                                        AddExperience();
                                                                                    }
                                                                                    else {
                                                                                        if (t == 66) {
                                                                                            AmmoAndRemove();
                                                                                        }
                                                                                        else {
                                                                                            if (t == 68) {
                                                                                                RemovedCheck();
                                                                                            }
                                                                                            else {
                                                                                                if (t == 70) {
                                                                                                    Kill();
                                                                                                }
                                                                                                else {
                                                                                                    if (t == 72) {
                                                                                                        KillByDamage();
                                                                                                    }
                                                                                                    else {
                                                                                                        if (t == 74) {
                                                                                                            SetOwner();
                                                                                                        }
                                                                                                        else {
                                                                                                            if (t == 78) {
                                                                                                                Retire(SWITCHED);
                                                                                                            }
                                                                                                            else {
                                                                                                                if (t == 90) {
                                                                                                                    Convert();
                                                                                                                }
                                                                                                                else {
                                                                                                                    if (t == 96) {
                                                                                                                        ConvertFor();
                                                                                                                    }
                                                                                                                    else {
                                                                                                                        if (t == 100) {
                                                                                                                            AddPassenger();
                                                                                                                        }
                                                                                                                        else {
                                                                                                                            if (t == 105) {
                                                                                                                                BindFoot();
                                                                                                                            }
                                                                                                                            else {
                                                                                                                                if (t == 106) {
                                                                                                                                    UnbindFoot();
                                                                                                                                }
                                                                                                                                else {
                                                                                                                                    if (t == 110) {
                                                                                                                                        FilterSubjectHits();
                                                                                                                                    }
                                                                                                                                    else {
                                                                                                                                        if (t == 120) {
                                                                                                                                            FilterSubjectAndUnbindCheck();
                                                                                                                                        }
                                                                                                                                        else {
                                                                                                                                            if (t == 124) {
                                                                                                                                                FilterOtherHits();
                                                                                                                                            }
                                                                                                                                            else {
                                                                                                                                                if (t == 130) {
                                                                                                                                                    Unload();
                                                                                                                                                }
                                                                                                                                                else {
                                                                                                                                                    if (t == 134) {
                                                                                                                                                        FilterOtherCheck();
                                                                                                                                                    }
                                                                                                                                                    else {
                                                                                                                                                        if (t == 140) {
                                                                                                                                                            ConvertBackCheck();
                                                                                                                                                        }
                                                                                                                                                        else {
                                                                                                                                                            if (t == 150) {
                                                                                                                                                                ClearTarget();
                                                                                                                                                            }
                                                                                                                                                            else {
                                                                                                                                                                if (t == 160) {
                                                                                                                                                                    FilterHouseCheck();
                                                                                                                                                                }
                                                                                                                                                                else {
                                                                                                                                                                    if (t == 200) {
                                                                                                                                                                        MoveMover();
                                                                                                                                                                        Order(Command.Move);
                                                                                                                                                                    }
                                                                                                                                                                    else {
                                                                                                                                                                        if (t == 260) {
                                                                                                                                                                            Order(Command.Guard);
                                                                                                                                                                        }
                                                                                                                                                                        else {
                                                                                                                                                                            if (t == 300) {
                                                                                                                                                                                ClearDisguise();
                                                                                                                                                                            }
                                                                                                                                                                            else {
                                                                                                                                                                                if (t == 320) {
                                                                                                                                                                                    Order(Command.Stop);
                                                                                                                                                                                }
                                                                                                                                                                                else {
                                                                                                                                                                                    if (t == 380) {
                                                                                                                                                                                        Order(Command.Scatter);
                                                                                                                                                                                    }
                                                                                                                                                                                    else {
                                                                                                                                                                                        if (t == 420) {
                                                                                                                                                                                            Teleport();
                                                                                                                                                                                        }
                                                                                                                                                                                        else {
                                                                                                                                                                                            if (t == 440) {
                                                                                                                                                                                                Order(Command.TakeProduct);
                                                                                                                                                                                            }
                                                                                                                                                                                            else {
                                                                                                                                                                                                if (t == 500) {
                                                                                                                                                                                                    Retire(ORDERED_1);
                                                                                                                                                                                                    Retire(ORDERED_2);
                                                                                                                                                                                                }
                                                                                                                                                                                                else {
                                                                                                                                                                                                    if (t == 2400) {
                                                                                                                                                                                                        Order(Command.QueueProduction);
                                                                                                                                                                                                    }
                                                                                                                                                                                                    else {
                                                                                                                                                                                                        if (t == 900) {
                                                                                                                                                                                                            Retire(YURI);
                                                                                                                                                                                                            Retire(CONTROLLED);
                                                                                                                                                                                                            Retire(VICTIM);
                                                                                                                                                                                                        }
                                                                                                                                                                                                    }
                                                                                                                                                                                                }
                                                                                                                                                                                            }
                                                                                                                                                                                        }
                                                                                                                                                                                    }
                                                                                                                                                                                }
                                                                                                                                                                            }
                                                                                                                                                                        }
                                                                                                                                                                    }
                                                                                                                                                                }
                                                                                                                                                            }
                                                                                                                                                        }
                                                                                                                                                    }
                                                                                                                                                }
                                                                                                                                            }
                                                                                                                                        }
                                                                                                                                    }
                                                                                                                                }
                                                                                                                            }
                                                                                                                        }
                                                                                                                    }
                                                                                                                }
                                                                                                            }
                                                                                                        }
                                                                                                    }
                                                                                                }
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
        // Repeated until they answer.
        if (t >= 6 && t <= 400 && t % 3 == 0) {
            FireWeapon();
        }
        if (t >= 8 && t <= 1800 && Have(SUPER) && Ld(SUPER_GRANTED) != 0) {
            var phase = t % 30;
            if (phase == 8) {
                Actions.SuperWeaponSetCharge(Player(), Ld(SUPER), 100);
            }
            else {
                if (phase == 10) {
                    LaunchSuperWeapon();
                }
            }
        }
        if (t >= 210 && t <= 400 && t % 10 == 0) {
            SetMissionCheck();
        }
        if (t >= 430 && t <= 600 && t % 10 == 0) {
            TeleportCheck();
        }
    }

    // ----------------------------------------------------------------- Claims
    /**
     * Claims `SuperWeapons` (bit 3) on the computer house, which leaves its
     * production and forces to the native AI; a human house takes no claim.
     */
    public static void Claim()
    {
        var e = Enemy();
        if (Sim.Set(e, Prop.ControlDomains, 8) == Vera20k.Status.Ok && Is(e, Prop.ControlDomains, 8)) {
            St(CLAIMED, 1);
        }
        else {
            BenchFail("triggers.claim", "the claim did not read back");
        }
        var p = Player();
        var status = Sim.Set(p, Prop.ControlDomains, 8);
        if (status == Vera20k.Status.Refused) {
            Mark("triggers.claim-human");
        }
        else {
            if (status == Vera20k.Status.Ok) {
                Sim.Set(p, Prop.ControlDomains, 0);
                BenchFail("triggers.claim-human", "a human house took a claim");
            }
            else {
                BenchFail("triggers.claim-human", "wrong status");
            }
        }
    }

    /** Three frames later: the claim goes again. */
    public static void ReleaseClaim()
    {
        if (Ld(CLAIMED) == 0) {
            return;
        }
        var e = Enemy();
        var released = Sim.Set(e, Prop.ControlDomains, 0) == Vera20k.Status.Ok && Is(e, Prop.ControlDomains, 0);
        Check("triggers.claim", released, "the release did not read back");
    }

    // ----------------------------------------------------------------- Stock
    /** `Global.missionTimerRunning()`, `otherwise` when it does not read. */
    public static bool TimerRunning(bool otherwise)
    {
        var v = Sim.Get(Refs.Global, Prop.MissionTimerRunning);
        return Sim.LastStatus == Vera20k.Status.Ok ? v != 0 : otherwise;
    }

    /**
     * Stock actions through `action`: the mission timer (27 set, 23 start, 24
     * stop), a local variable (56 set, 57 clear), and 16 (reveal the map).
     */
    public static void StockActions()
    {
        var started = Actions.TimerSet(60) == Vera20k.Status.Ok && Actions.TimerStart() == Vera20k.Status.Ok;
        var running = TimerRunning(false);
        var stopped = Actions.TimerStop() == Vera20k.Status.Ok;
        var idle = !TimerRunning(true);
        Check("triggers.stock-timer", started && running && stopped && idle, "the mission timer did not run and stop");
        var local = Var.Local(88);
        var setOk = Actions.SetLocal(88) == Vera20k.Status.Ok && local.Get() == 1;
        var cleared = Actions.ClearLocal(88) == Vera20k.Status.Ok && local.Get() == 0;
        Check("triggers.stock-local", setOk && cleared, "local 88 did not read back");
        Check("triggers.stock-reveal", Actions.RevealAll() == Vera20k.Status.Ok, "stock 16 answered an error");
    }

    // ---------------------------------------------------- The dummy's actions
    public static void Damage()
    {
        if (!Have(DUMMY) || !Have(WARHEAD_AP)) {
            return;
        }
        var dummy = Unit(DUMMY);
        var before = Health(dummy);
        var ok = Actions.Damage(dummy, 150, Ld(WARHEAD_AP)) == Vera20k.Status.Ok;
        var after = Health(dummy);
        Check("triggers.act-damage", ok && after >= 0 && after < before, "health did not drop");
    }

    public static void Heal()
    {
        var dummy = Unit(DUMMY);
        if (!Have(DUMMY) || !Alive(dummy)) {
            return;
        }
        Sim.Set(dummy, Prop.Health, 200);
        var ok = Actions.Heal(dummy, 50) == Vera20k.Status.Ok;
        Check("triggers.act-heal", ok && Health(dummy) == 250, "health did not rise by the amount");
    }

    public static void SetProperty()
    {
        var dummy = Unit(DUMMY);
        if (!Have(DUMMY) || !Alive(dummy)) {
            return;
        }
        var ok = Actions.SetProperty(dummy, Prop.Health, 350) == Vera20k.Status.Ok;
        Check("triggers.act-set-property", ok && Health(dummy) == 350, "Health did not read back");
    }

    public static void DetonateWarhead()
    {
        var dummy = Unit(DUMMY);
        if (!Have(DUMMY) || !Have(WARHEAD_AP) || !Alive(dummy)) {
            return;
        }
        var before = Health(dummy);
        var ok = Actions.DetonateWarhead(dummy, Ld(WARHEAD_AP), 60) == Vera20k.Status.Ok;
        Check("triggers.act-detonate-warhead", ok && Health(dummy) < before, "the warhead did not hurt the dummy");
    }

    public static void DetonateWeapon()
    {
        var dummy = Unit(DUMMY);
        if (!Have(DUMMY) || !Have(WEAPON_105) || !Alive(dummy)) {
            return;
        }
        Sim.Set(dummy, Prop.Health, 380);
        var ok = Actions.DetonateWeapon(dummy, Ld(WEAPON_105), Refs.None) == Vera20k.Status.Ok;
        Check("triggers.act-detonate-weapon", ok && Health(dummy) < 380, "the weapon did not hurt the dummy");
    }

    /**
     * Raises the object module event the dummy's chain trigger hears; the
     * trigger heals it by 30 and pays the player 7 at once (`records`).
     */
    public static void RaisePing()
    {
        var dummy = Unit(DUMMY);
        var ping = EventId(PING);
        if (!Have(DUMMY) || ping < 0 || !Alive(dummy)) {
            return;
        }
        Sim.Set(dummy, Prop.Health, 300);
        St(PING_HEALTH, Health(dummy));
        St(PING_MONEY, Money());
        Check("triggers.act-raise-event", Actions.RaiseEvent(ping, dummy, Refs.None, 1, 2) == Vera20k.Status.Ok, "RaiseEvent answered an error");
    }

    /** Raises the global module event. */
    public static void RaiseGlobal()
    {
        var @event = EventId(GLOBAL_EVENT);
        if (@event >= 0 && Actions.RaiseEvent(@event, Refs.Global, Refs.None, 3, 4) != Vera20k.Status.Ok) {
            BenchFail("triggers.ev-module-global", "RaiseEvent answered an error");
        }
    }

    public static void AddMoney()
    {
        var before = Money();
        var ok = Actions.AddMoney(Player(), 100) == Vera20k.Status.Ok;
        Check("triggers.act-add-money", ok && before >= 0 && Money() == before + 100, "Money did not rise by 100");
    }

    public static void Score()
    {
        var p = Player();
        Check("triggers.act-set-score", Actions.SetScore(p, 10) == Vera20k.Status.Ok, "SetScore answered an error");
        Check("triggers.act-add-score", Actions.AddScore(p, 5) == Vera20k.Status.Ok, "AddScore answered an error");
    }

    /** Forbids the GI to the player, then lifts the forbid. */
    public static void AllowType()
    {
        if (!Have(TYPE_E1)) {
            return;
        }
        var p = Player();
        var forbid = Actions.AllowType(p, Ld(TYPE_E1), false) == Vera20k.Status.Ok;
        var allow = Actions.AllowType(p, Ld(TYPE_E1), true) == Vera20k.Status.Ok;
        Check("triggers.act-allow-type", forbid && allow, "AllowType answered an error");
    }

    public static void Animations()
    {
        if (!Have(ANIM)) {
            return;
        }
        var anim = (int)(Ld(ANIM) - 1);
        Check("triggers.act-spawn-anim", Actions.SpawnAnim(At(0, -3), anim) == Vera20k.Status.Ok, "SpawnAnim answered an error");
        if (Have(DUMMY) && Alive(Unit(DUMMY))) {
            Check("triggers.act-attach-anim", Actions.AttachAnim(Unit(DUMMY), anim) == Vera20k.Status.Ok, "AttachAnim answered an error");
        }
    }

    public static void LogAction()
    {
        Check("triggers.act-log", Actions.Log("Control Bench triggers: the Log action") == Vera20k.Status.Ok, "Log answered an error");
    }

    /** A grouped modifier (group 5) on the dummy: `ModifierStart`, `ModifierStacks` and the `ModifierCountPoll` follow. */
    public static void Modify()
    {
        var dummy = Unit(DUMMY);
        if (!Have(DUMMY) || !Alive(dummy)) {
            return;
        }
        var modifier = Actions.Modify(dummy, Prop.FirepowerMultiplier, ModifierOp.Multiply, Refs.FixedOne, 900, 5);
        if (modifier != Refs.None && Sim.LastStatus == Vera20k.Status.Ok) {
            St(MODIFIER, modifier);
            var left = Sim.Get(modifier, Prop.Remaining);
            Check("triggers.act-modify", Sim.LastStatus == Vera20k.Status.Ok && left > 0, "the modifier did not read back");
        }
        else {
            BenchFail("triggers.act-modify", "Modify answered an error");
        }
    }

    /** Group 5 goes: the modifier reads as gone, `ModifierExpire` follows. */
    public static void RemoveModifiers()
    {
        if (!Have(MODIFIER)) {
            return;
        }
        var ok = Actions.RemoveModifiers(Unit(DUMMY), 5) == Vera20k.Status.Ok;
        var gone = false;
        if (ok) {
            Sim.Get(Ld(MODIFIER), Prop.Remaining);
            gone = Sim.LastStatus != Vera20k.Status.Ok;
        }
        Check("triggers.act-remove-modifiers", ok && gone, "the modifier still reads");
    }

    /** `Techno.experience`, −1 when it does not read. */
    public static long Experience(long t)
    {
        var v = Sim.Get(t, Prop.Experience);
        return Sim.LastStatus == Vera20k.Status.Ok ? v : -1;
    }

    public static void AddExperience()
    {
        var dummy = Unit(DUMMY);
        if (!Have(DUMMY) || !Alive(dummy)) {
            return;
        }
        var before = Experience(dummy);
        var ok = Actions.AddExperience(dummy, 1000) == Vera20k.Status.Ok;
        var after = Experience(dummy);
        Check("triggers.act-add-experience", ok && before >= 0 && after > before, "Experience did not rise");
    }

    /**
     * A Harrier (`Ammo=1`) made for one call: ammo down and up again, then
     * removed. Without one a GI takes the removal.
     */
    public static void AmmoAndRemove()
    {
        var p = Player();
        var made = Spawn(At(2, -12), UnitNames.Harrier, p);
        if (made != Refs.None) {
            var plane = made;
            var full = Sim.Get(plane, Prop.Ammo);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                full = -1;
            }
            var down = Actions.AddAmmo(plane, -1) == Vera20k.Status.Ok && Is(plane, Prop.Ammo, full - 1);
            var up = Actions.AddAmmo(plane, 1) == Vera20k.Status.Ok && Is(plane, Prop.Ammo, full);
            Check("triggers.act-add-ammo", full >= 1 && down && up, "Ammo did not read back");
        }
        else {
            BenchFail("triggers.act-add-ammo", "no Harrier could be placed");
            made = Spawn(At(2, -12), UnitNames.GI, p);
        }
        // Remove queues the object's deletion: it reads as gone from the next
        // frame on.
        if (made != Refs.None) {
            if (Actions.Remove(made) == Vera20k.Status.Ok) {
                St(REMOVED, made);
            }
            else {
                BenchFail("triggers.act-remove", "Remove answered an error");
            }
        }
    }

    /** Two frames after `Remove`: the unit reads as gone. */
    public static void RemovedCheck()
    {
        if (!Have(REMOVED)) {
            return;
        }
        Sim.Get(Unit(REMOVED), Prop.Health);
        Check("triggers.act-remove", Sim.LastStatus != Vera20k.Status.Ok, "the removed unit still reads");
    }

    /** A GI made to be killed (`C4Warhead=`, defenses ignored). */
    public static void Kill()
    {
        var victim = Spawn(At(-6, 2), UnitNames.GI, Player());
        if (victim == Refs.None) {
            BenchFail("triggers.act-kill", "no GI could be placed");
            return;
        }
        Mark("triggers.act-create");
        var ok = Actions.Kill(victim, Refs.None) == Vera20k.Status.Ok;
        Check("triggers.act-kill", ok && !Alive(victim), "the GI still lives");
    }

    /** Kills the `Killed` trigger's GI with the AP warhead. */
    public static void KillByDamage()
    {
        if (Have(KILLED) && Have(WARHEAD_AP) && Alive(Unit(KILLED))) {
            Actions.Damage(Unit(KILLED), 1000, Ld(WARHEAD_AP));
        }
    }

    /** Gives a GI to the computer house; `HouseTransferred` follows. */
    public static void SetOwner()
    {
        var switched = Unit(SWITCHED);
        if (!Have(SWITCHED) || !Alive(switched)) {
            return;
        }
        var e = Enemy();
        var ok = Actions.SetOwner(switched, e) == Vera20k.Status.Ok;
        Check("triggers.act-set-owner", ok && Is(switched, Prop.Owner, e), "Owner did not read back");
    }

    /** The computer house's Yuri takes the player's engineer (`records` releases it). */
    public static void YuriAttack()
    {
        if (Have(YURI) && Have(CONTROLLED)) {
            long[] units = [Unit(YURI)];
            if (House.Order(Enemy(), Vera20k.Order.Attack(units, Unit(CONTROLLED))) != Vera20k.Status.Ok) {
                BenchFail("triggers.order-attack", "the order was turned down");
            }
        }
    }

    // ------------------------------------------------------------- Conversion
    public static void Convert()
    {
        var converted = Unit(CONVERTED);
        if (!Have(CONVERTED) || !Have(TYPE_FV) || !Alive(converted)) {
            return;
        }
        var ok = Actions.Convert(converted, Ld(TYPE_FV)) == Vera20k.Status.Ok;
        Check("triggers.act-convert", ok && Is(converted, Prop.Type, Ld(TYPE_FV)), "Type did not read back");
    }

    /** For 30 frames a Rhino, then the IFV again. */
    public static void ConvertFor()
    {
        var converted = Unit(CONVERTED);
        if (!Have(CONVERTED) || !Have(TYPE_HTNK) || !Alive(converted)) {
            return;
        }
        var ok = Actions.Convert(converted, Ld(TYPE_HTNK), 30) == Vera20k.Status.Ok;
        if (!ok || !Is(converted, Prop.Type, Ld(TYPE_HTNK))) {
            BenchFail("triggers.act-convert-timed", "Type did not read back");
        }
    }

    public static void ConvertBackCheck()
    {
        var converted = Unit(CONVERTED);
        if (Have(CONVERTED) && Have(TYPE_FV) && Alive(converted)) {
            Check("triggers.act-convert-timed", Is(converted, Prop.Type, Ld(TYPE_FV)), "the conversion did not revert");
        }
    }

    // -------------------------------------------------------------- Transport
    public static void AddPassenger()
    {
        var ifv = Unit(IFV);
        var rider = Unit(RIDER);
        if (!Have(IFV) || !Have(RIDER) || !Alive(ifv) || !Alive(rider)) {
            return;
        }
        var ok = Actions.AddPassenger(ifv, rider) == Vera20k.Status.Ok;
        Check("triggers.act-add-passenger", ok && Is(rider, Prop.Transport, ifv), "Transport did not read back");
    }

    /** The IFV's Unload mission lets the GI out (`TransportExited`, `PassengerRemoved`). */
    public static void Unload()
    {
        if (Have(IFV) && Alive(Unit(IFV))) {
            Actions.SetMission(Unit(IFV), Mission.Unload, Refs.None);
        }
    }

    // --------------------------------------------------------- Filter clauses
    /** `trigger_bind` adds the GI to the unbind trigger... */
    public static void BindFoot()
    {
        if (Have(TR_UNBIND) && Have(FOOT) && TriggerRef.Bind(Ld(TR_UNBIND), Unit(FOOT)) != Vera20k.Status.Ok) {
            BenchFail("triggers.unbind", "trigger_bind failed");
        }
    }

    /** ...and `trigger_unbind` takes it away again. */
    public static void UnbindFoot()
    {
        if (Have(TR_UNBIND) && Have(FOOT) && TriggerRef.Unbind(Ld(TR_UNBIND), Unit(FOOT)) != Vera20k.Status.Ok) {
            BenchFail("triggers.unbind", "trigger_unbind failed");
        }
    }

    /**
     * The GI (Strength 125) and the Rhino (400) take a hit: the subject clause
     * lets only the Rhino's through, and the unbound GI raises nothing on the
     * unbind trigger.
     */
    public static void FilterSubjectHits()
    {
        if (!Have(WARHEAD_AP)) {
            return;
        }
        if (Have(FOOT) && Alive(Unit(FOOT))) {
            Actions.Damage(Unit(FOOT), 5, Ld(WARHEAD_AP));
        }
        if (Have(DUMMY) && Alive(Unit(DUMMY))) {
            Actions.Damage(Unit(DUMMY), 5, Ld(WARHEAD_AP));
        }
    }

    public static void FilterSubjectAndUnbindCheck()
    {
        if (Ld(SUBJECT_YES) != 0 && Ld(SUBJECT_NO) == 0) {
            Mark("triggers.filter-subject");
        }
        if (Ld(UNBIND_YES) != 0 && Ld(UNBIND_NO) == 0) {
            Mark("triggers.unbind");
        }
    }

    /** The Rhino takes a hit from itself (a vehicle) and from the GI: the clause on the other object lets only the GI's through. */
    public static void FilterOtherHits()
    {
        var dummy = Unit(DUMMY);
        if (!Have(DUMMY) || !Have(FOOT) || !Have(WARHEAD_AP) || !Alive(dummy)) {
            return;
        }
        Actions.Damage(dummy, 5, Ld(WARHEAD_AP), dummy);
        Actions.Damage(dummy, 5, Ld(WARHEAD_AP), Unit(FOOT));
    }

    public static void FilterOtherCheck()
    {
        if (Ld(OTHER_YES) != 0 && Ld(OTHER_NO) == 0) {
            Mark("triggers.filter-other");
        }
    }

    /** The player's house passes the house clause, the computer's never does. */
    public static void FilterHouseCheck()
    {
        if (Ld(HOUSE_YES) != 0 && Ld(HOUSE_NO) == 0) {
            Mark("triggers.filter-house");
        }
        if (Have(TR_HOUSE_NO)) {
            TriggerRef.Remove(Ld(TR_HOUSE_NO));
        }
    }

    // ------------------------------------------------------------- The duel
    /** The Grizzly's target goes; it is sent at the Rhino again. */
    public static void ClearTarget()
    {
        var shooter = Unit(SHOOTER);
        if (!Have(SHOOTER) || !Alive(shooter)) {
            return;
        }
        var ok = Actions.ClearTarget(shooter) == Vera20k.Status.Ok;
        Check("triggers.act-clear-target", ok && Is(shooter, Prop.Target, Refs.None), "Target did not clear");
        if (Have(VICTIM) && Alive(Unit(VICTIM))) {
            Actions.SetMissionOn(shooter, Mission.Attack, Unit(VICTIM));
        }
    }

    /** A GI fires at the ground two cells off once it is ready; the Grizzly at its current target is the other try. */
    public static void FireWeapon()
    {
        if (Marked("triggers.act-fire-weapon")) {
            return;
        }
        var foot = Have(FOOT) && Alive(Unit(FOOT)) && Actions.FireWeapon(Unit(FOOT), 0, Refs.None, At(-10, -8)) == Vera20k.Status.Ok;
        var shooter = !foot && Have(SHOOTER) && Alive(Unit(SHOOTER)) && Actions.FireWeapon(Unit(SHOOTER), 0) == Vera20k.Status.Ok;
        if (foot || shooter) {
            Mark("triggers.act-fire-weapon");
        }
    }

    /** The player's one-time Psychic Reveal, charged, at a cell north of the arena. */
    public static void LaunchSuperWeapon()
    {
        if (Marked("triggers.act-launch-sw")) {
            return;
        }
        if (Actions.LaunchSuperWeapon(Player(), Ld(SUPER), At(0, -14)) == Vera20k.Status.Ok) {
            Mark("triggers.act-launch-sw");
        }
    }

    // ----------------------------------------------------------------- Motion
    /** The mover drives three cells on; `DistancePoll` and the stock cell events follow. */
    public static void MoveMover()
    {
        var mover = Unit(MOVER);
        if (Have(MOVER) && Alive(mover)) {
            var start = Sim.Get(mover, Prop.Cell);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                start = Refs.None;
            }
            St(MOVER_START, start);
            Actions.SetMission(mover, Mission.Move, At(7, 8));
        }
    }

    public static void SetMissionCheck()
    {
        var mover = Unit(MOVER);
        if (Marked("triggers.act-set-mission") || !Have(MOVER) || !Alive(mover)) {
            return;
        }
        var cell = Sim.Get(mover, Prop.Cell);
        var moved = Sim.LastStatus == Vera20k.Status.Ok && cell != Ld(MOVER_START);
        if (moved || Is(mover, Prop.Mission, (long)Mission.Move)) {
            Mark("triggers.act-set-mission");
        }
    }

    public static void Teleport()
    {
        var mover = Unit(MOVER);
        if (Have(MOVER) && Alive(mover)) {
            if (Actions.Teleport(mover, At(6, 2), Blocked.Nearby) != Vera20k.Status.Ok) {
                BenchFail("triggers.act-teleport", "Teleport answered an error");
            }
        }
    }

    /** The mover stands within two cells of the teleport's cell. */
    public static void TeleportCheck()
    {
        var mover = Unit(MOVER);
        if (Marked("triggers.act-teleport") || !Have(MOVER) || !Alive(mover)) {
            return;
        }
        long cell = Sim.Get(mover, Prop.Cell);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        var goal = At(6, 2);
        var near = Math.Abs(Cell.X(cell) - Cell.X(goal)) <= 2 && Math.Abs(Cell.Y(cell) - Cell.Y(goal)) <= 2;
        if (near) {
            Mark("triggers.act-teleport");
        }
    }

    /** The Mirage tank's disguise (if it wears one by now) goes. */
    public static void ClearDisguise()
    {
        var mirage = Unit(MIRAGE);
        if (!Have(MIRAGE) || !Alive(mirage)) {
            return;
        }
        var ok = Actions.ClearDisguise(mirage) == Vera20k.Status.Ok;
        var ty = Sim.Get(mirage, Prop.DisguiseType);
        var bare = Sim.LastStatus != Vera20k.Status.Ok || ty == Refs.None;
        Check("triggers.act-clear-disguise", ok && bare, "the disguise stayed");
    }

    // ---------------------------------------------------------------- Orders
    public static long[] NO_UNITS = new long[0];

    /**
     * House orders for the computer house on the area's two Rhinos (its
     * `Commanded` and `OrderRefused` records are read in `records`).
     */
    public static void Order(Command command)
    {
        long[] units = [Unit(ORDERED_1), Unit(ORDERED_2)];
        var both = Have(ORDERED_1) && Have(ORDERED_2) && Alive(units[0]) && Alive(units[1]);
        long[] second = [Unit(ORDERED_2)];
        Order? o = null;
        if (command == Command.Move && both) {
            o = Vera20k.Order.MoveTo(units, At(8, -9));
        }
        else {
            if (command == Command.Guard && both) {
                o = new Order(Command.Guard, At(8, -9), 0, units);
            }
            else {
                if (command == Command.Stop && both) {
                    o = Vera20k.Order.Stop(units);
                }
                else {
                    if (command == Command.Scatter && both) {
                        o = new Order(Command.Scatter, 0, 0, second);
                    }
                    else {
                        if (command == Command.TakeProduct) {
                            o = Vera20k.Order.TakeProduct(4);
                        }
                        else {
                            if (command == Command.QueueProduction && Have(TYPE_E2)) {
                                o = Vera20k.Order.QueueProduction(Ld(TYPE_E2));
                            }
                        }
                    }
                }
            }
        }
        if (o == null) {
            return;
        }
        if (House.Order(Enemy(), o) == Vera20k.Status.Ok) {
            if (command == Command.QueueProduction) {
                Mark("triggers.order-queue");
            }
        }
        else {
            BenchFail("triggers.order", "an order was turned down at once");
        }
    }

    // -------------------------------------------------------------------- INI
    /**
     * An Allied attack dog: its `Birth` reaches the INI trigger of the area's
     * `rulesmd.ini` block, whose `Wasm:benchIniDog` action `records` hears.
     */
    public static void PutDog()
    {
        var dog = Spawn(At(-11, -12), UnitNames.AlliedAttackDog, Player());
        if (dog != Refs.None) {
            St(DOG, dog);
        }
        else {
            BenchFail("triggers.ini-trigger", "no dog could be placed");
        }
    }

    public static void Initialize()
    {
    }
}
