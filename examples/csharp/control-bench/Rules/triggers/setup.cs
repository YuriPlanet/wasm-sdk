using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ControlBench.Simulation.BenchModule;
using static Examples.ControlBench.Simulation.StateModule;
using static Examples.ControlBench.Simulation.RecordsModule;

namespace Examples.ControlBench.Simulation;

internal static class SetupModule
{
    /** Keeps a type reference in `slot`, or fails `why`. */
    public static void KeepType(int slot, long ty, string why)
    {
        if (ty != Refs.None) {
            St(slot, ty);
        }
        else {
            BenchFail("triggers.setup", why);
        }
    }

    /** Resolves the rules names the area uses, once. */
    public static void Lookups()
    {
        int[] slots = [TYPE_FV, TYPE_HTNK, TYPE_E1, TYPE_E2, TYPE_ENGINEER];
        string[] names = [UnitNames.Ifv, UnitNames.RhinoTank, UnitNames.GI, UnitNames.Conscript, UnitNames.AlliedEngineer];
        for (var i = 0; i < slots.Length; i++) {
            KeepType(slots[i], Rules.TechnoType(names[i]), "a retail TechnoType is missing");
        }
        KeepType(WEAPON_105, Rules.Weapon(WeaponNames.Cannon105Mm), "weapon 105mm is missing");
        KeepType(WARHEAD_AP, Rules.Warhead(WarheadNames.ArmorPiercing), "warhead AP is missing");
        KeepType(PROJECTILE_CANNON, Rules.Projectile(ProjectileNames.Cannon), "projectile Cannon is missing");
        var anim = Rules.Anim(AnimationNames.BulletImpact);
        if (anim >= 0) {
            St(ANIM, (long)anim + 1);
        }
        else {
            BenchFail("triggers.setup", "animation PIFF is missing");
        }
        KeepType(SUPER, Rules.SuperWeaponType(SuperWeaponNames.PsychicReveal), "PsychicRevealSpecial is missing");
    }

    /** The setup work of frame `t` after the arena opened. */
    public static void SetupStep(long t)
    {
        if (t == 1) {
            FirstUnits();
        }
        else {
            if (t == 2) {
                ObjectTriggers();
            }
            else {
                if (t == 3) {
                    GlobalTriggers();
                }
                else {
                    if (t == 4) {
                        SecondUnits();
                    }
                    else {
                        if (t == 5) {
                            TriggerProperties();
                        }
                    }
                }
            }
        }
    }

    /** Creates a `name` for `house` at `dx`, `dy` from the arena's corner. */
    public static void Put(int slot, int dx, int dy, string name, long house)
    {
        var made = Spawn(At(dx, dy), name, house);
        if (made != Refs.None) {
            St(slot, made);
        }
        else {
            BenchFail("triggers.spawn", "a unit could not be placed");
        }
    }

    /**
     * Keeps a made trigger's handle in `slot` (0 for none); a trigger the
     * engine turned down is a wrong answer. Call it right after `done`.
     */
    public static bool Keep(int slot, long trigger)
    {
        if (Made(trigger)) {
            if (slot != 0) {
                St(slot, trigger);
            }
            return true;
        }
        BenchFail("triggers.create", "trigger_create or its binding failed");
        return false;
    }

    /** Frame 1: the units the object triggers bind. */
    public static void FirstUnits()
    {
        var p = Player();
        var e = Enemy();
        // The duel: a Grizzly and, three cells off, a weaponless enemy Rhino
        // with little health left.
        Put(SHOOTER, 0, 0, UnitNames.GrizzlyTank, p);
        Put(VICTIM, 3, 0, UnitNames.RhinoTank, e);
        if (Have(VICTIM)) {
            var victim = Unit(VICTIM);
            Sim.Set(victim, Prop.Health, 130);
            Modifier.OverrideWith(victim, Prop.DisableWeapons, 1, -1);
        }
        // The dummy every damage, heal and modifier action works on.
        Put(DUMMY, -4, -5, UnitNames.RhinoTank, p);
        Put(FOOT, -8, -8, UnitNames.GI, p);
        Put(KILLED, -4, 2, UnitNames.GI, p);
        Put(MOVER, 4, 5, UnitNames.GrizzlyTank, p);
        Put(CONVERTED, -2, -9, UnitNames.GrizzlyTank, p);
        Put(IFV, -8, -2, UnitNames.Ifv, p);
        Put(RIDER, -10, -3, UnitNames.GI, p);
        Put(SWITCHED, -2, 4, UnitNames.GI, p);
    }

    /** Frame 2: triggers bound to the first units. */
    public static void ObjectTriggers()
    {
        var p = Player();
        var dummy = Unit(DUMMY);
        if (Have(DUMMY)) {
            if (Keep(0, Trigger.On(EventKind.TakeDamage).Bind(dummy).Enqueue(Dispatch.OnEvent(OnTakeDamage)).Create())) {
                Mark("triggers.create");
            }
            // Timer beside an object event: a period, then the next hit.
            Keep(0, Trigger.Every(10).And(EventKind.TakeDamage).Bind(dummy).Once().Enqueue(Dispatch.OnEvent(OnTimerObject)).Create());
            Keep(0, Trigger.On(EventKind.ModifierStart).Bind(dummy).Enqueue(Dispatch.OnEvent(OnModStart)).Create());
            Keep(0, Trigger.On(EventKind.ModifierStacks).Bind(dummy).Enqueue(Dispatch.OnEvent(OnModStacks)).Create());
            Keep(0, Trigger.On(EventKind.ModifierExpire).Bind(dummy).Enqueue(Dispatch.OnEvent(OnModExpire)).Create());
            Keep(0, Trigger.OnProperty(Prop.Health, Op.Lt, 300, 3).Bind(dummy).Once().Enqueue(Dispatch.OnEvent(OnPollProperty)).Create());
            Keep(0, Trigger.OnModifierCount(5, Op.Ge, 1, 3).Bind(dummy).Once().Enqueue(Dispatch.OnEvent(OnPollModCount)).Create());
            // Filter clauses: Strength above 300 (the Rhino, not the GI); an
            // infantry source.
            var subject = Trigger.On(EventKind.TakeDamage).Where(Prop.Strength, Op.Gt, 300).Bind(dummy);
            if (Have(FOOT)) {
                subject.Bind(Unit(FOOT));
            }
            Keep(0, subject.Enqueue(Dispatch.OnEvent(OnFilterSubject)).Create());
            Keep(0, Trigger.On(EventKind.TakeDamage).WhereOther(Prop.Category, Op.Eq, (long)Category.Infantry).Bind(dummy).Enqueue(Dispatch.OnEvent(OnFilterOther)).Create());
            // `bind` and `unbind` add and take away the GI later.
            Keep(TR_UNBIND, Trigger.On(EventKind.TakeDamage).Bind(dummy).Enqueue(Dispatch.OnEvent(OnUnbind)).Create());
            // A module event with immediate actions, one of which raises another
            // module event: the chain.
            var ping = EventId(PING);
            var pong = EventId(PONG);
            if (ping >= 0 && pong >= 0) {
                Keep(0, Trigger.OnModuleEvent(ping).Bind(dummy).Immediate(TriggerAction.Heal(Target.Subject, 30)).Immediate(TriggerAction.AddMoneyTo(p, 7)).Immediate(TriggerAction.RaiseEvent(Target.Subject, pong, 5, 0)).Enqueue(Dispatch.OnEvent(OnPing)).Create());
                Keep(0, Trigger.OnModuleEvent(pong).Bind(dummy).Enqueue(Dispatch.OnEvent(OnPong)).Create());
            }
        }
        if (Have(KILLED) || Have(VICTIM)) {
            var killed = Trigger.On(EventKind.Killed);
            if (Have(KILLED)) {
                killed.Bind(Unit(KILLED));
            }
            if (Have(VICTIM)) {
                killed.Bind(Unit(VICTIM));
            }
            Keep(0, killed.Enqueue(Dispatch.OnEvent(OnKilled)).Create());
        }
        if (Have(SHOOTER)) {
            Keep(0, Trigger.On(EventKind.Fire).Bind(Unit(SHOOTER)).Enqueue(Dispatch.OnEvent(OnFire)).Create());
        }
        if (Have(VICTIM)) {
            var victim = Unit(VICTIM);
            Keep(0, Trigger.On(EventKind.AttackedBy).Bind(victim).Enqueue(Dispatch.OnEvent(OnAttackedBy)).Create());
            Keep(0, Trigger.On(EventKind.AttackedByAnyHouse).Bind(victim).Enqueue(Dispatch.OnEvent(OnStockAttacked)).Create());
            Keep(0, Trigger.On(EventKind.DestroyedByAnyHouse).Bind(victim).Enqueue(Dispatch.OnEvent(OnStockDestroyed)).Create());
        }
        if (Have(RIDER) && Have(IFV)) {
            var rider = Unit(RIDER);
            var ifv = Unit(IFV);
            Keep(0, Trigger.On(EventKind.TransportEntered).Bind(rider).Enqueue(Dispatch.OnEvent(OnEntered)).Create());
            Keep(0, Trigger.On(EventKind.PassengerAdded).Bind(ifv).Enqueue(Dispatch.OnEvent(OnAdded)).Create());
            Keep(0, Trigger.On(EventKind.TransportExited).Bind(rider).Enqueue(Dispatch.OnEvent(OnExited)).Create());
            Keep(0, Trigger.On(EventKind.PassengerRemoved).Bind(ifv).Enqueue(Dispatch.OnEvent(OnRemoved)).Create());
        }
        if (Have(SWITCHED)) {
            Keep(TR_TRANSFERRED, Trigger.On(EventKind.HouseTransferred).Bind(Unit(SWITCHED)).Enqueue(Dispatch.OnEvent(OnTransferred)).Create());
        }
        if (Have(MOVER)) {
            // Where it stands (a ring cell when its own was taken).
            var start = Sim.Get(Unit(MOVER), Prop.Cell);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                start = At(4, 5);
            }
            Keep(0, Trigger.OnDistance(start, Op.Gt, 512, 5).Bind(Unit(MOVER)).Once().Enqueue(Dispatch.OnEvent(OnPollDistance)).Create());
        }
        // Stock cell events: a foot arriving on the row (25) or the column (26)
        // of a bound cell, of any house (−1). The mover crosses both.
        var row = At(0, 7);
        var column = At(6, 0);
        St(CELL_ROW, row);
        St(CELL_COLUMN, column);
        var rows = Keep(0, Trigger.On(EventKind.CrossesHorizontalLine).Value(-1).Bind(row).Once().Enqueue(Dispatch.OnEvent(OnCellRow)).Create());
        var columns = Keep(0, Trigger.On(EventKind.CrossesVerticalLine).Value(-1).Bind(column).Once().Enqueue(Dispatch.OnEvent(OnCellColumn)).Create());
        if (rows && columns) {
            Mark("triggers.bind-cell");
        }
    }

    /** Frame 3: global triggers and the type-bound ones. */
    public static void GlobalTriggers()
    {
        var p = Player();
        var e = Enemy();
        Keep(TR_TIMER, Trigger.Every(30).Enqueue(Dispatch.OnEvent(OnTimer)).Create());
        Keep(0, Trigger.On(EventKind.SuperWeaponLaunched).Enqueue(Dispatch.OnEvent(OnSuperWeaponLaunched)).Create());
        var global = EventId(GLOBAL_EVENT);
        if (global >= 0) {
            Keep(0, Trigger.OnModuleEvent(global).Enqueue(Dispatch.OnEvent(OnGlobalEvent)).Create());
        }
        // Stock House event (polled every eighth frame) and Logic event.
        Keep(0, Trigger.On(EventKind.CreditsExceed).Value(0).House(p).Once().Enqueue(Dispatch.OnEvent(OnStockHouse)).Create());
        Keep(0, Trigger.On(EventKind.ElapsedTime).Value(1).Once().Enqueue(Dispatch.OnEvent(OnStockLogic)).Create());
        // Polls: a Red Alert 2 local variable a trigger's SetVar sets, the
        // player's power and money.
        Keep(0, Trigger.OnVariable(Var.Local(87), Op.Eq, 1, 5).House(p).Once().Enqueue(Dispatch.OnEvent(OnPollVariable)).Create());
        Keep(TR_SET_VAR, Trigger.Every(40).Once().Immediate(TriggerAction.SetVar(Target.Subject, Var.Local(87), 1)).Enqueue(Dispatch.OnEvent(OnSetVar)).Create());
        Keep(0, Trigger.OnHousePower(Op.Ge, -1000000, 15).House(p).Once().Enqueue(Dispatch.OnEvent(OnPollPower)).Create());
        Keep(0, Trigger.OnProperty(Prop.Money, Op.Ge, 0, 15).House(p).Once().Enqueue(Dispatch.OnEvent(OnPollMoney)).Create());
        // A house clause: true for the human player's house only.
        Keep(0, Trigger.Every(20).House(p).WhereHouse(Prop.IsHuman, Op.Eq, 1).Once().Enqueue(Dispatch.OnEvent(OnFilterHouseYes)).Create());
        Keep(TR_HOUSE_NO, Trigger.Every(20).House(e).WhereHouse(Prop.IsHuman, Op.Eq, 1).Enqueue(Dispatch.OnEvent(OnFilterHouseNo)).Create());
        Keep(0, Trigger.On(EventKind.OrderRefused).Enqueue(Dispatch.OnEvent(OnOrderRefused)).Create());
        // Birth bound to a type (the engineer the area creates next frame).
        if (Have(TYPE_ENGINEER) && Keep(0, Trigger.On(EventKind.Birth).Bind(Ld(TYPE_ENGINEER)).Enqueue(Dispatch.OnEvent(OnBirth)).Create())) {
            Mark("triggers.bind-type");
        }
        // `Fire` bound to the Grizzly's weapon, its warhead and its projectile
        // type; each is removed after its first record.
        if (Have(WEAPON_105)) {
            Keep(TR_WEAPON, Trigger.On(EventKind.Fire).Bind(Ld(WEAPON_105)).Enqueue(Dispatch.OnEvent(OnFireWeaponType)).Create());
        }
        if (Have(WARHEAD_AP)) {
            Keep(TR_WARHEAD, Trigger.On(EventKind.Fire).Bind(Ld(WARHEAD_AP)).Enqueue(Dispatch.OnEvent(OnFireWarheadType)).Create());
        }
        if (Have(PROJECTILE_CANNON)) {
            Keep(TR_PROJECTILE, Trigger.On(EventKind.Fire).Bind(Ld(PROJECTILE_CANNON)).Enqueue(Dispatch.OnEvent(OnFireProjectileType)).Create());
        }
    }

    /**
     * Frame 4: the units of the orders, the mind control, the disguise and the
     * `Birth`; the duel starts and the player gets a superweapon.
     */
    public static void SecondUnits()
    {
        var p = Player();
        var e = Enemy();
        Put(BAIT, -4, -12, UnitNames.AlliedEngineer, p);
        Put(ORDERED_1, 8, -12, UnitNames.RhinoTank, e);
        Put(ORDERED_2, 10, -12, UnitNames.RhinoTank, e);
        // Ten cells apart, beyond the Yuri's reach, until its attack order.
        Put(YURI, 14, 8, UnitNames.YuriClone, e);
        Put(CONTROLLED, 14, -2, UnitNames.SovietEngineer, p);
        Put(MIRAGE, -8, -12, UnitNames.MirageTank, p);
        var commanded = Trigger.On(EventKind.Commanded);
        if (Have(ORDERED_1)) {
            commanded.Bind(Unit(ORDERED_1));
        }
        if (Have(ORDERED_2)) {
            commanded.Bind(Unit(ORDERED_2));
        }
        if (Have(YURI)) {
            commanded.Bind(Unit(YURI));
        }
        Keep(0, commanded.Enqueue(Dispatch.OnEvent(OnCommanded)).Create());
        // `trigger_bind` on a made trigger: the mind control's victim.
        if (Have(TR_TRANSFERRED) && Have(CONTROLLED)) {
            Check("triggers.bind", TriggerRef.Bind(Ld(TR_TRANSFERRED), Unit(CONTROLLED)) == Vera20k.Status.Ok, "trigger_bind failed");
        }
        if (Have(SHOOTER) && Have(VICTIM)) {
            Actions.SetMissionOn(Unit(SHOOTER), Mission.Attack, Unit(VICTIM));
        }
        if (Have(SUPER) && Actions.OneTimeSuperWeapon(p, Ld(SUPER)) == Vera20k.Status.Ok) {
            St(SUPER_GRANTED, 1);
        }
    }

    /** Frame 5: the trigger properties `Enabled` (read and write), `House` and `Repeat` (read; a write answers `Refused`). */
    public static void TriggerProperties()
    {
        long no = Ld(TR_HOUSE_NO);
        if (Have(TR_HOUSE_NO)) {
            var off = Sim.Set(no, Prop.Enabled, 0) == Vera20k.Status.Ok && Is(no, Prop.Enabled, 0);
            var on = Sim.Set(no, Prop.Enabled, 1) == Vera20k.Status.Ok && Is(no, Prop.Enabled, 1);
            Check("triggers.prop-enabled", off && on, "Enabled did not read back");
            var foe = Enemy();
            var house = Is(no, Prop.House, foe) && Sim.Set(no, Prop.House, Player()) == Vera20k.Status.Refused && Is(no, Prop.House, foe);
            Check("triggers.prop-house", house, "House read wrong");
        }
        if (Have(TR_TIMER) && Have(TR_SET_VAR)) {
            long timer = Ld(TR_TIMER);
            var repeat = Is(timer, Prop.Repeat, 2) && Is(Ld(TR_SET_VAR), Prop.Repeat, 0) && Sim.Set(timer, Prop.Repeat, 0) == Vera20k.Status.Refused && Is(timer, Prop.Repeat, 2);
            Check("triggers.prop-repeat", repeat, "Repeat read wrong");
        }
    }

    public static void Initialize()
    {
    }
}
