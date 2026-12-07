using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ControlBench.Simulation.BenchModule;
using static Examples.ControlBench.Simulation.FinaleModule;
using static Examples.ControlBench.Simulation.StateModule;

namespace Examples.ControlBench.Simulation;

internal static class RecordsModule
{
    /** A type slot's ID within its kind. */
    public static int IdOf(int slot)
    {
        return (int)Ld(slot);
    }

    public static void OnTakeDamage(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (Have(WARHEAD_AP) && r.Subject == Ld(DUMMY) && r.Value > 0) {
            Check("triggers.ev-take-damage", r.Id == IdOf(WARHEAD_AP), "the warhead is not AP");
        }
    }

    public static void OnKilled(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (Have(WARHEAD_AP) && r.Id == IdOf(WARHEAD_AP)) {
            Mark("triggers.ev-killed-warhead");
        }
        else {
            if (r.Subject == Ld(KILLED)) {
                BenchFail("triggers.ev-killed-warhead", "no AP warhead on the kill");
            }
        }
    }

    public static void OnFire(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (r.Subject == Ld(SHOOTER) && Have(WEAPON_105)) {
            Check("triggers.ev-fire", r.Id == IdOf(WEAPON_105), "the weapon is not 105mm");
        }
    }

    /**
     * The global `Timer`: its record names the previous period's frame; then
     * the trigger is removed (`trigger_remove`) and no longer reads.
     */
    public static void OnTimer(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Check("triggers.ev-timer", r.Value < (long)r.Frame, "the last frame is not before this one");
        if (Marked("triggers.remove") || !Have(TR_TIMER)) {
            return;
        }
        long timer = Ld(TR_TIMER);
        var removed = TriggerRef.Remove(timer) == Vera20k.Status.Ok;
        if (removed) {
            Sim.Get(timer, Prop.Enabled);
            removed = Sim.LastStatus != Vera20k.Status.Ok;
        }
        Check("triggers.remove", removed, "the removed trigger still reads");
    }

    /**
     * Both events latch on the dummy's instance; whichever comes second
     * completes it and is the record.
     */
    public static void OnTimerObject(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if ((r.Kind == (int)EventKind.TakeDamage || r.Kind == (int)EventKind.Timer) && r.Subject == Ld(DUMMY) && r.Holder == Ld(DUMMY)) {
            Mark("triggers.ev-timer-object");
        }
    }

    public static void OnAttackedBy(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (r.Subject == Ld(VICTIM) && r.Other != Refs.None) {
            Mark("triggers.ev-attacked-by");
        }
    }

    public static void OnBirth(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (Have(BAIT) && r.Subject == Ld(BAIT)) {
            Mark("triggers.ev-birth");
            Retire(BAIT);
        }
    }

    /** A transport record on `subject` naming `other`. */
    public static void Transport(EventRecord r, int subject, int other, string name)
    {
        if (Have(subject) && r.Subject == Ld(subject)) {
            Check(name, r.Other == Ld(other), "the other object is wrong");
        }
    }

    public static void OnEntered(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Transport(r, RIDER, IFV, "triggers.ev-transport-entered");
    }

    public static void OnAdded(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Transport(r, IFV, RIDER, "triggers.ev-passenger-added");
    }

    public static void OnExited(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Transport(r, RIDER, IFV, "triggers.ev-transport-exited");
    }

    public static void OnRemoved(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Transport(r, IFV, RIDER, "triggers.ev-passenger-removed");
    }

    /**
     * `HouseTransferred`: the GI given away (value 0, old house the player),
     * then the engineer the Yuri took (value 1, old house the player),
     * released at once. The release is a mind-control transfer too, which is
     * left alone.
     */
    public static void OnTransferred(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (Have(SWITCHED) && r.Subject == Ld(SWITCHED)) {
            Check("triggers.ev-house-transferred", r.Value == 0 && r.House == Player(), "the cause or old house is wrong");
        }
        else {
            if (Have(CONTROLLED) && r.Subject == Ld(CONTROLLED) && r.Value == 1 && r.House == Player()) {
                Mark("triggers.ev-mind-control");
                var controlled = Unit(CONTROLLED);
                var freed = Actions.ClearMindControl(controlled) == Vera20k.Status.Ok && Is(controlled, Prop.Owner, Player());
                Check("triggers.act-clear-mind-control", freed, "the engineer did not return");
                Retire(YURI);
                Retire(CONTROLLED);
            }
        }
    }

    public static void OnSuperWeaponLaunched(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (r.House == Player() && Have(SUPER)) {
            Check("triggers.ev-sw-launched", r.Id == IdOf(SUPER), "the superweapon type is wrong");
        }
    }

    public static void OnModStart(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (Have(MODIFIER) && r.Modifier == Ld(MODIFIER)) {
            Check("triggers.ev-mod-start", r.Value == (long)Prop.FirepowerMultiplier, "the property is wrong");
        }
    }

    public static void OnModStacks(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (r.Subject == Ld(DUMMY)) {
            Check("triggers.ev-mod-stacks", r.Value >= 1, "the group count is wrong");
        }
    }

    public static void OnModExpire(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (Have(MODIFIER) && r.Modifier == Ld(MODIFIER)) {
            Mark("triggers.ev-mod-expire");
        }
    }

    /**
     * The ping trigger's immediate actions ran before its module action: the
     * dummy healed by 30, the player paid 7.
     */
    public static void OnPing(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (r.Subject != Ld(DUMMY)) {
            return;
        }
        Check("triggers.ev-module-event", r.Value == 1 && r.Value2 == 2, "the raised values are wrong");
        Check("triggers.imm-heal", Health(Unit(DUMMY)) == Ld(PING_HEALTH) + 30, "Heal did not add 30");
        Check("triggers.imm-add-money", Money() == Ld(PING_MONEY) + 7, "AddMoney did not pay 7");
    }

    public static void OnPong(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (r.Subject == Ld(DUMMY)) {
            Check("triggers.chain", r.Value == 5, "the chained value is wrong");
        }
    }

    public static void OnGlobalEvent(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Check("triggers.ev-module-global", r.Value == 3 && r.Value2 == 4, "the values are wrong");
    }

    public static void OnStockAttacked(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (r.Subject == Ld(VICTIM)) {
            Mark("triggers.ev-stock-attacked");
        }
    }

    public static void OnStockDestroyed(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (r.Subject == Ld(VICTIM)) {
            Mark("triggers.ev-stock-destroyed");
        }
    }

    public static void OnStockHouse(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Check("triggers.ev-stock-house", r.Frame % 8 == 0 && r.House == Player(), "not the player on an eighth frame");
    }

    public static void OnStockLogic(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Mark("triggers.ev-stock-logic");
    }

    public static void OnCellRow(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Check("triggers.ev-cell-row", r.Holder == Ld(CELL_ROW), "not the bound cell");
    }

    public static void OnCellColumn(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Check("triggers.ev-cell-column", r.Holder == Ld(CELL_COLUMN), "not the bound cell");
    }

    public static void OnPollProperty(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Check("triggers.poll-property", r.Value < 300, "the reading is not below 300");
    }

    public static void OnPollVariable(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Check("triggers.poll-variable", r.Value == 1, "the reading is not 1");
    }

    public static void OnPollPower(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Mark("triggers.poll-power");
    }

    public static void OnPollModCount(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Check("triggers.poll-modifier-count", r.Value >= 1, "the count is below 1");
    }

    public static void OnPollDistance(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Check("triggers.poll-distance", r.Value > 512, "the reading is not past 512");
    }

    public static void OnPollMoney(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Check("triggers.poll-money", r.Value >= 0, "the reading is negative");
    }

    public static void OnFilterSubject(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (r.Subject == Ld(DUMMY)) {
            St(SUBJECT_YES, 1);
        }
        else {
            if (r.Subject == Ld(FOOT)) {
                St(SUBJECT_NO, 1);
                BenchFail("triggers.filter-subject", "the clause let the GI through");
            }
        }
    }

    public static void OnFilterOther(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (r.Other == Ld(FOOT)) {
            St(OTHER_YES, 1);
        }
        else {
            if (r.Other == Ld(DUMMY)) {
                St(OTHER_NO, 1);
                BenchFail("triggers.filter-other", "the clause let a vehicle through");
            }
        }
    }

    public static void OnFilterHouseYes(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        St(HOUSE_YES, 1);
    }

    public static void OnFilterHouseNo(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        St(HOUSE_NO, 1);
        BenchFail("triggers.filter-house", "the clause let a computer house through");
    }

    public static void OnUnbind(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (r.Subject == Ld(DUMMY)) {
            St(UNBIND_YES, 1);
        }
        else {
            if (r.Subject == Ld(FOOT)) {
                St(UNBIND_NO, 1);
                BenchFail("triggers.unbind", "an unbound object raised the event");
            }
        }
    }

    public static void OnSetVar(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Check("triggers.act-set-var", Var.Local(87).Get() == 1, "local 87 did not read back");
    }

    /** A `Fire` record of a weapon, warhead or projectile binding: marked, then that trigger is removed. */
    public static void TypedFire(EventRecord r, int slot, string name)
    {
        if (r.Subject != Refs.None) {
            Mark(name);
        }
        if (Have(slot)) {
            TriggerRef.Remove(Ld(slot));
            St(slot, 0);
        }
    }

    public static void OnFireWeaponType(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        TypedFire(r, TR_WEAPON, "triggers.bind-weapon");
    }

    public static void OnFireWarheadType(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        TypedFire(r, TR_WARHEAD, "triggers.bind-warhead");
    }

    public static void OnFireProjectileType(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        TypedFire(r, TR_PROJECTILE, "triggers.bind-projectile");
    }

    /** `Commanded` on the ordered Rhinos and the Yuri, by command. */
    public static void OnCommanded(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        var ours = (Have(ORDERED_1) && r.Subject == Ld(ORDERED_1)) || (Have(ORDERED_2) && r.Subject == Ld(ORDERED_2)) || (Have(YURI) && r.Subject == Ld(YURI));
        if (!ours) {
            return;
        }
        var v = r.Value;
        if (v == (long)Command.Move) {
            Mark("triggers.order-move");
        }
        else {
            if (v == (long)Command.Guard) {
                Mark("triggers.order-guard");
            }
            else {
                if (v == (long)Command.Attack) {
                    Mark("triggers.order-attack");
                }
                else {
                    if (v == (long)Command.Stop) {
                        Mark("triggers.order-stop");
                    }
                    else {
                        if (v == (long)Command.Scatter) {
                            Mark("triggers.order-scatter");
                        }
                    }
                }
            }
        }
    }

    public static void OnOrderRefused(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        if (r.House == Enemy() && r.Value == (long)Command.TakeProduct) {
            Mark("triggers.order-rejected");
        }
    }

    /** The INI trigger's `Wasm:benchIniDog(Subject,dog)` action. */
    public static void IniDog(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Check("triggers.ini-trigger", r.ArgsText == "dog", "the action text is wrong");
        if (Have(DOG) && r.Subject == Ld(DOG)) {
            Retire(DOG);
        }
    }

    public static void Initialize()
    {
    }
}
