using System;
using System.Collections.Generic;
using Vera20k;
using CampApi = Examples.MusterField.Shared.SharedCampModule;
using ContentApi = Examples.MusterField.Shared.SharedContentModule;
using static Examples.MusterField.Shared.SharedContentModule;
using static Examples.MusterField.Shared.SharedDataIndexModule;
using ProtoApi = Examples.MusterField.Shared.SharedProtoModule;
using static Examples.MusterField.Simulation.InboxModule;
using PerksApi = Examples.MusterField.Simulation.PerksModule;
using StateApi = Examples.MusterField.Simulation.StateModule;
using static Examples.MusterField.Simulation.TextModule;
using WorldApi = Examples.MusterField.Simulation.WorldModule;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Simulation;

internal static class ShopModule
{
    /** The quartermaster; armed, or the Guard key would send no order. */
    public static string OFFICER = UnitNames.SecretService;

    /** What stands for a supply to pick. */
    public static string[] CRATES = [UnitNames.LoadedTruck, UnitNames.PickupTruck, UnitNames.SchoolBus];

    /** Cells between two offers. */
    public static int SPACING = 3;

    /** How far from the camp a member may stand, on either axis. */
    public static int REACH = 9;

    /** The row's dismiss zone on either side of its line. */
    public static int ROW_DEPTH = 1;

    public static int OFFICER_DY = -4;

    public static int SUPPLY_DY = -7;

    /** Orders in one batch at most. */
    public static int BATCH = 32;

    /**
     * Searches for a free cell that may fail in one frame: each is 121 host
     * calls, and the frame's operations are limited. The officer, created
     * first, may use them all.
     */
    public static long MAX_FAILS = 4;

    /** A unit needs this long to set off after it was ordered. */
    public static long SET_OFF = 15;

    // ------------------------------------------------------------------ State
    // A place in the row. A kept one may have a kind and no unit: it comes
    // back when there is room for it.
    public static long[] OFFER_KIND = new long[MAX_OFFERS];

    public static long[] OFFER_KEPT = new long[MAX_OFFERS];

    public static long[] OFFER_UNIT = new long[MAX_OFFERS];

    public static long[] OFFER_SPEED = new long[MAX_OFFERS];

    public static long[] OFFER_FIRE = new long[MAX_OFFERS];

    public static long officerUnit = Refs.None;

    public static long[] TRUCKS = new long[3];

    /**
     * The supply each truck stands for, or −1. A choice waits until it is
     * made, so waiting a muster does not draw another.
     */
    public static long[] CHOICES = [-1, -1, -1];

    /** The frame a member was last placed in this muster, or −1. */
    public static long[] PLACED = new long[MAX_COMPANY];

    public static long musters = 0;

    public static long fails = 0;

    public static bool IsKept(int at)
    {
        return OFFER_KEPT[at] == 1;
    }

    public static Merc OfferMerc(int at)
    {
        return ContentApi.Merc((int)Math.Max(OFFER_KIND[at], 0));
    }

    public static void ClearOffer(int at)
    {
        OFFER_KIND[at] = -1;
        OFFER_KEPT[at] = 0;
        OFFER_UNIT[at] = Refs.None;
    }

    public static void TakeAway(int at)
    {
        var unit = OFFER_UNIT[at];
        if (unit != Refs.None) {
            Actions.Remove(unit);
        }
        OFFER_UNIT[at] = Refs.None;
    }

    // Roles: what a camp unit is. Offers 0..4, members 10..19, the officer,
    // trucks 40..42; `NO_ROLE` for none.
    public static int NO_ROLE = -1;

    public static int ROLE_MEMBER = 10;

    public static int ROLE_OFFICER = 30;

    public static int ROLE_TRUCK = 40;

    public static bool IsOffer(int role)
    {
        return role >= 0 && role < ROLE_MEMBER;
    }

    public static bool IsMember(int role)
    {
        return role >= ROLE_MEMBER && role < ROLE_OFFICER;
    }

    public static bool IsTruck(int role)
    {
        return role >= ROLE_TRUCK;
    }

    public static int Role(long unit)
    {
        if (unit == Refs.None) {
            return NO_ROLE;
        }
        if (officerUnit == unit) {
            return ROLE_OFFICER;
        }
        for (var at = 0; at < MAX_OFFERS; at++) {
            if (OFFER_UNIT[at] == unit) {
                return at;
            }
        }
        for (var at = 0; at < MAX_COMPANY; at++) {
            if (!StateApi.IsEmpty(at) && StateApi.memberUnit[at] == unit) {
                return ROLE_MEMBER + at;
            }
        }
        for (var at = 0; at < 3; at++) {
            if (TRUCKS[at] == unit) {
                return ROLE_TRUCK + at;
            }
        }
        return NO_ROLE;
    }

    public static int CampRank()
    {
        return CampApi.Rank(StateApi.campRank);
    }

    public static int Places()
    {
        return CampApi.PLACES[CampRank()];
    }

    public static int Company()
    {
        var count = 0;
        for (var at = 0; at < MAX_COMPANY; at++) {
            if (!StateApi.IsEmpty(at)) {
                count++;
            }
        }
        return count;
    }

    /** The offers in the row: the first `row()` of them. */
    public static int Row()
    {
        return Math.Min(CampApi.ROW[CampRank()], MAX_OFFERS);
    }

    public static bool RowIsOut()
    {
        for (var at = 0; at < Row(); at++) {
            if (OFFER_UNIT[at] != Refs.None) {
                return false;
            }
        }
        return true;
    }

    /** `pair`'s two members. */
    public static int pairFirst = -1;

    public static int pairSecond = -1;

    /** Whether two members of `kind` stand that a third would merge with (`pairFirst`, `pairSecond`). */
    public static bool Pair(long kind)
    {
        pairFirst = -1;
        pairSecond = -1;
        for (var at = 0; at < MAX_COMPANY; at++) {
            if (StateApi.IsEmpty(at) || StateApi.IsChampion(at) || (long)StateApi.KindOf(at) != kind) {
                continue;
            }
            if (pairFirst < 0) {
                pairFirst = at;
            }
            else {
                pairSecond = at;
                return true;
            }
        }
        return false;
    }

    public static long UnitRank(int at)
    {
        // A rank outside 0..=2 would stop the module.
        var rank = PerksApi.Rank(at);
        return rank < 0 ? 0 : rank > 2 ? 2 : rank;
    }

    public static int Chebyshev(int dx, int dy)
    {
        return Math.Max(Math.Abs(dx), Math.Abs(dy));
    }

    // ----------------------------------------------------------------- Orders
    /** Whether `unit` is one of the camp's: offer, member, officer or supply. */
    public static bool Owns(long unit)
    {
        return Role(unit) != NO_ROLE;
    }

    /** What a player's order means in a muster. */
    public static int ALLOW = 0;

    public static int REFUSE = 1;

    public static int QUEUE = 2;

    /**
     * Runs inside `CommandAllowed`: it must not write to the game. Even a move
     * within the line is queued, as only the whole group tells a click into
     * the row from a destination spread into it.
     */
    public static int Judge(long unit)
    {
        return Role(unit) != NO_ROLE ? QUEUE : ALLOW;
    }

    // The units of one press of G.
    public static bool[] GUARDED_OFFERS = new bool[MAX_OFFERS];

    public static bool guardedOffer = false;

    public static bool guardedOfficer = false;

    public static bool guardedMember = false;

    public static void Guard(int role)
    {
        if (IsOffer(role)) {
            GUARDED_OFFERS[role] = true;
            guardedOffer = true;
        }
        else {
            if (role == ROLE_OFFICER) {
                guardedOfficer = true;
            }
            else {
                if (IsMember(role)) {
                    guardedMember = true;
                }
            }
        }
    }

    /** Carries out the `count` orders in `ORDER_*`; true when the battle shall start. */
    public static bool Apply(int count)
    {
        var len = Math.Min(Math.Min(count, BATCH), INBOX);
        fails = 0;
        // A key is read against the camp as the player saw it.
        var first = -1;
        for (var at = 0; at < len; at++) {
            if (Role(ORDER_UNIT[at]) != NO_ROLE) {
                first = at;
                break;
            }
        }
        if (first < 0) {
            return false;
        }
        var firstRole = Role(ORDER_UNIT[first]);
        for (var at = 0; at < MAX_OFFERS; at++) {
            GUARDED_OFFERS[at] = false;
        }
        guardedOffer = false;
        guardedOfficer = false;
        guardedMember = false;
        var stop = false;
        var scatter = false;
        var canStart = false;
        var listedSupplies = false;
        for (var at = 0; at < len; at++) {
            var r = Role(ORDER_UNIT[at]);
            if (r == NO_ROLE) {
                continue;
            }
            if (IsTruck(r)) {
                listedSupplies = true;
            }
            var command = ORDER_COMMAND[at];
            if (command == (int)Command.Guard && GuardsItself(at)) {
                Guard(r);
            }
            else {
                if (command == (int)Command.Stop) {
                    if (IsOffer(r) || r == ROLE_OFFICER) {
                        stop = true;
                    }
                }
                else {
                    if (command == (int)Command.Scatter) {
                        scatter = true;
                        if (r == ROLE_OFFICER || IsMember(r)) {
                            canStart = true;
                        }
                    }
                }
            }
        }
        ForgetTheLost();
        if (scatter && officerUnit == Refs.None) {
            canStart = true;
        }
        var said = Keep();
        var picks = StateApi.picks;
        if (Moves(len)) {
            said = true;
        }
        var fresh = Refill();
        if (ImproveGuarded()) {
            said = true;
        }
        if (stop && !fresh) {
            if (Redraw()) {
                said = true;
            }
        }
        if (canStart) {
            StartLine();
            return true;
        }
        if (scatter && !said) {
            StatusLine();
            said = true;
        }
        if (!said) {
            Refusal(ORDER_COMMAND[first], firstRole);
        }
        ShowSupplies();
        EnsureOfficer();
        var supplies = !fresh && (listedSupplies || StateApi.picks != picks);
        if (!(supplies && ChoiceLine())) {
            RowLine(fresh);
        }
        return false;
    }

    /** G guards where the unit is; guarding a place elsewhere is another order. */
    public static bool GuardsItself(int at)
    {
        var cell = ORDER_CELL[at];
        if (cell == Refs.None) {
            return true;
        }
        var here = WorldApi.CellOf(ORDER_UNIT[at]);
        if (here == Refs.None) {
            return false;
        }
        return Chebyshev(WorldApi.DeltaX(here, cell), WorldApi.DeltaY(here, cell)) <= 1;
    }

    public static void Refusal(int command, int role)
    {
        var moving = command == (int)Command.Move || command == (int)Command.MoveToObject || command == (int)Command.AttackMove;
        if (role == ROLE_OFFICER && moving) {
            Sim.Log("军需官不用移动：按 S 换货，G 升级，X 开战。");
        }
        else {
            if (IsTruck(role) && command == (int)Command.Move) {
                Sim.Log("选补给时只选一辆车，再把它移走。");
            }
            else {
                if (moving) {
                    Sim.Log("请用普通移动，落点选营地里的空地。");
                }
                else {
                    if (command == (int)Command.Stop) {
                        Sim.Log("S 换货：要选中货位佣兵或军需官。");
                    }
                    else {
                        if (command == (int)Command.Guard) {
                            Sim.Log("G 只对货位佣兵（保留）和军需官（升级）有用。");
                        }
                        else {
                            Sim.Log("营地里不能攻击、部署或进入：只用移动和 S、G、X。");
                        }
                    }
                }
            }
        }
    }

    public static bool Marked(int at)
    {
        return GUARDED_OFFERS[at] && OFFER_UNIT[at] != Refs.None;
    }

    /** A group is all kept, or all let go once all of it is kept. */
    public static bool Keep()
    {
        if (!guardedOffer) {
            return false;
        }
        var any = false;
        var keep = false;
        for (var at = 0; at < MAX_OFFERS; at++) {
            if (!Marked(at)) {
                continue;
            }
            any = true;
            if (!IsKept(at)) {
                keep = true;
            }
        }
        if (!any) {
            return false;
        }
        var line = new Line().Text(keep ? "保留" : "取消保留");
        var place = 0;
        for (var at = 0; at < MAX_OFFERS; at++) {
            if (!Marked(at)) {
                continue;
            }
            OFFER_KEPT[at] = keep ? 1 : 0;
            var unit = OFFER_UNIT[at];
            // The chevron is the cue on the field.
            if (unit != Refs.None) {
                Sim.Set(unit, Prop.Rank, keep ? 1 : 0);
            }
            line.Text(place == 0 ? " " : "、").Text(OfferMerc(at).name);
            place++;
        }
        line.Text("，共留 ").Num((long)Kept()).Text(" 个");
        line.Text(guardedOfficer ? "；升级请只选军需官。" : keep ? "（带军衔标记）。" : "。");
        Say(line);
        return true;
    }

    /** Costly and for good, so a group with more than the officer does not. */
    public static bool ImproveGuarded()
    {
        if (!guardedOfficer || guardedOffer) {
            return false;
        }
        if (guardedMember) {
            Sim.Log("升级营地请只选军需官，再按 G。");
            return true;
        }
        Improve();
        return true;
    }

    // ------------------------------------------------------------------ Moves
    public static long[] STEP_UNIT = new long[BATCH];

    public static int[] STEP_ROLE = new int[BATCH];

    public static long[] STEP_TO = new long[BATCH];

    public static int steps = 0;

    public static bool Moves(int len)
    {
        steps = 0;
        for (var at = 0; at < len; at++) {
            if (ORDER_COMMAND[at] != (int)Command.Move || ORDER_CELL[at] == Refs.None) {
                continue;
            }
            var unit = ORDER_UNIT[at];
            var r = Role(unit);
            if (r == NO_ROLE) {
                continue;
            }
            // Of two orders to one unit the later is meant.
            var found = -1;
            for (var step = 0; step < steps; step++) {
                if (STEP_UNIT[step] == unit) {
                    found = step;
                    break;
                }
            }
            if (found >= 0) {
                STEP_TO[found] = ORDER_CELL[at];
            }
            else {
                if (steps < BATCH) {
                    STEP_UNIT[steps] = unit;
                    STEP_ROLE[steps] = r;
                    STEP_TO[steps] = ORDER_CELL[at];
                    steps++;
                }
            }
        }
        if (steps == 0) {
            return false;
        }
        if (steps == 1 && IsTruck(STEP_ROLE[0])) {
            return Pick(STEP_ROLE[0] - ROLE_TRUCK);
        }
        if (InRow(Clicked())) {
            var dismissed = Dismiss();
            var offered = false;
            for (var step = 0; step < steps; step++) {
                if (IsOffer(STEP_ROLE[step])) {
                    offered = true;
                }
            }
            if (offered && !dismissed) {
                Sim.Log("把佣兵移到货位外面才算雇佣。");
            }
            return dismissed || offered;
        }
        var hired = Hire();
        var placed = Place(!hired);
        return placed || hired;
    }

    public static long[] AT_X = new long[BATCH];

    public static long[] AT_Y = new long[BATCH];

    public static long[] AT_TO = new long[BATCH];

    /**
     * Where the player clicked: the destination of the unit nearest the middle
     * of the group, of equals the last, as the engine's group spread picks it.
     */
    public static long Clicked()
    {
        var last = STEP_TO[steps - 1];
        if (steps == 1) {
            return last;
        }
        var len = 0;
        long sumX = 0;
        long sumY = 0;
        for (var step = 0; step < steps; step++) {
            var x = Sim.Get(STEP_UNIT[step], Prop.X);
            var xRead = Sim.LastStatus == Vera20k.Status.Ok;
            var y = Sim.Get(STEP_UNIT[step], Prop.Y);
            if (!xRead || Sim.LastStatus != Vera20k.Status.Ok) {
                continue;
            }
            AT_X[len] = x;
            AT_Y[len] = y;
            AT_TO[len] = STEP_TO[step];
            len++;
            sumX += x;
            sumY += y;
        }
        if (len == 0) {
            return last;
        }
        var middleX = sumX / (long)len;
        var middleY = sumY / (long)len;
        long bestFar = long.MaxValue;
        var best = last;
        for (var at = len - 1; at >= 0; at--) {
            var dx = AT_X[at] - middleX;
            var dy = AT_Y[at] - middleY;
            var far = dx * dx + dy * dy;
            if (far < bestFar) {
                bestFar = far;
                best = AT_TO[at];
            }
        }
        return best;
    }

    public static bool Dismiss()
    {
        long count = 0;
        int refund = 0;
        var oneKind = 0;
        bool oneChampion = false;
        var failed = false;
        for (var step = 0; step < steps; step++) {
            var unit = STEP_UNIT[step];
            var r = Role(unit);
            if (!IsMember(r)) {
                continue;
            }
            var at = r - ROLE_MEMBER;
            if (Actions.Remove(unit) != Vera20k.Status.Ok && WorldApi.Alive(unit)) {
                failed = true;
                continue;
            }
            oneKind = StateApi.KindOf(at);
            oneChampion = StateApi.IsChampion(at);
            refund += CampApi.Refund(ContentApi.Merc(StateApi.KindOf(at)).price, StateApi.IsChampion(at));
            count++;
            StateApi.ClearMember(at);
            PLACED[at] = -1;
        }
        if (count == 0) {
            if (failed) {
                Sim.Log("这名队员现在不能遣散。");
            }
            return failed;
        }
        var line = new Line().Text("遣散 ");
        if (count == 1) {
            line.Text(oneChampion ? "精锐" : "").Text(ContentApi.Merc(oneKind).name);
        }
        else {
            line.Num(count).Text(" 人");
        }
        if (WorldApi.Pay(refund)) {
            line.Text("，退 +").Num((long)refund);
        }
        else {
            line.Text("，退款失败");
        }
        Say(Purse(line).Text("。"));
        return true;
    }

    /** Moves members in the line. `tell` is off when a hire says it already. */
    public static bool Place(bool tell)
    {
        var count = 0;
        var stuck = 0;
        var clamped = false;
        for (var step = 0; step < steps; step++) {
            // A unit hired from these same steps has had its order.
            var r = STEP_ROLE[step];
            if (!IsMember(r)) {
                continue;
            }
            var at = r - ROLE_MEMBER;
            if (StateApi.memberUnit[at] != STEP_UNIT[step]) {
                continue;
            }
            var to = Stand(StateApi.KindOf(at), STEP_TO[step]);
            if (Send(at, to)) {
                count++;
                if (IsOutside(STEP_TO[step])) {
                    clamped = true;
                }
            }
            else {
                stuck++;
            }
        }
        if (!tell || count + stuck == 0) {
            return false;
        }
        var line = new Line();
        if (count == 0) {
            line.Text("走不到那里，队员留在原地");
        }
        else {
            line.Text("列阵 ").Num((long)count).Text(" 人，下一轮仍站那里");
        }
        if (clamped) {
            line.Text("（只能在营地 9 格内）");
        }
        Say(line.Text("。"));
        return true;
    }

    /** Orders member `at` to `to` and makes that its place in the line. */
    public static bool Send(int at, long to)
    {
        var unit = StateApi.memberUnit[at];
        if (unit == Refs.None) {
            return false;
        }
        if (Actions.SetMission(unit, Mission.Move, to) != Vera20k.Status.Ok) {
            return false;
        }
        StateApi.memberHome[at] = to;
        PLACED[at] = (long)Sim.Frame();
        return true;
    }

    public static int[] WANTED_AT = new int[MAX_OFFERS];

    public static long[] WANTED_TO = new long[MAX_OFFERS];

    public static int[] HIRED = new int[MAX_OFFERS];

    public static bool Hire()
    {
        var len = 0;
        for (var step = 0; step < steps; step++) {
            var r = STEP_ROLE[step];
            if (IsOffer(r) && len < MAX_OFFERS && OFFER_UNIT[r] != Refs.None && OFFER_UNIT[r] == STEP_UNIT[step]) {
                WANTED_AT[len] = r;
                WANTED_TO[len] = STEP_TO[step];
                len++;
            }
        }
        if (len == 0) {
            return false;
        }
        var count = 0;
        int cost = 0;
        var merged = -1;
        long mergesMade = 0;
        var clamped = false;
        var payFailed = false;
        // Merges first: they free places, and one hire can complete a pair.
        while (len > 0) {
            var money = WorldApi.Credits();
            var room = Company() < Places();
            var next = -1;
            for (var want = 0; want < len; want++) {
                var offerAt = WANTED_AT[want];
                if ((long)OfferMerc(offerAt).price <= money && Pair(OFFER_KIND[offerAt])) {
                    next = want;
                    break;
                }
            }
            if (next < 0) {
                for (var want = 0; want < len; want++) {
                    if (room && (long)OfferMerc(WANTED_AT[want]).price <= money) {
                        next = want;
                        break;
                    }
                }
            }
            if (next < 0) {
                break;
            }
            var at = WANTED_AT[next];
            var to = WANTED_TO[next];
            var kind = (int)OFFER_KIND[at];
            var price = OfferMerc(at).price;
            var made = Enlist(at, kind, to);
            if (made == ENLIST_FAILED) {
                payFailed = true;
            }
            else {
                if (count < MAX_OFFERS) {
                    HIRED[count] = kind;
                    count++;
                }
                cost += price;
                if (IsOutside(to)) {
                    clamped = true;
                }
                if (made == ENLIST_CHAMPION) {
                    merged = kind;
                    mergesMade++;
                }
            }
            for (var want = next; want + 1 < len; want++) {
                WANTED_AT[want] = WANTED_AT[want + 1];
                WANTED_TO[want] = WANTED_TO[want + 1];
            }
            len--;
        }
        Merc? left = len > 0 ? OfferMerc(WANTED_AT[0]) : null;
        if (count == 0) {
            if (left != null && (long)left.price > WorldApi.Credits()) {
                Short(new Line().Text("钱不够，").Text(left.name), left.price);
            }
            else {
                if (left != null && !payFailed) {
                    FullLine();
                }
                else {
                    Sim.Log("这名佣兵现在雇不了。");
                }
            }
            return true;
        }
        var line = new Line();
        if (merged >= 0 && count == 1) {
            line.Text("三合一！精锐").Text(ContentApi.Merc(HIRED[0]).name);
        }
        else {
            if (count <= 2) {
                line.Text("雇佣 ").Text(ContentApi.Merc(HIRED[0]).name);
                if (count == 2) {
                    line.Text("、").Text(ContentApi.Merc(HIRED[1]).name);
                }
            }
            else {
                line.Text("雇佣 ").Num((long)count).Text(" 人");
            }
        }
        line.Text(" -").Num((long)cost);
        if (merged >= 0) {
            if (count > 1) {
                line.Text("，合成精锐").Text(ContentApi.Merc(merged).name);
            }
            var waiting = false;
            for (var at = 0; at < 3; at++) {
                if (CHOICES[at] >= 0) {
                    waiting = true;
                }
            }
            if (waiting || AnyChoice()) {
                line.Text("，补给+").Num(mergesMade);
                // The free row takes the last line from the supplies.
                if (RowIsOut()) {
                    line.Text("（选车按 X 看）");
                }
            }
        }
        else {
            if (count == 1 && Pair((long)HIRED[0])) {
                line.Text("（同名 2/3）");
            }
        }
        Purse(line);
        // After a merge the line is long enough without it.
        if (left != null && merged < 0) {
            line.Text("；").Text(left.name);
            if ((long)left.price > WorldApi.Credits()) {
                line.Text("要 ").Num((long)left.price).Text("，钱不够");
            }
            else {
                line.Text("没位置了");
            }
        }
        else {
            if (clamped) {
                line.Text("（落点收回 9 格内）");
            }
        }
        Say(line.Text("。"));
        return true;
    }

    public static bool AnyChoice()
    {
        return PerksApi.Choices();
    }

    public static int ENLIST_FAILED = 0;

    public static int ENLIST_HIRED = 1;

    public static int ENLIST_CHAMPION = 2;

    /** One hire and the merge it makes: `ENLIST_CHAMPION` when a champion came of it, `ENLIST_FAILED` when it could not be done. */
    public static int Enlist(int offer, int kind, long to)
    {
        var unit = OFFER_UNIT[offer];
        if (unit == Refs.None) {
            return ENLIST_FAILED;
        }
        var paired = Pair((long)kind);
        var first = pairFirst;
        var second = pairSecond;
        var slot = -1;
        if (paired) {
            slot = first;
        }
        else {
            for (var at = 0; at < MAX_COMPANY; at++) {
                if (StateApi.IsEmpty(at)) {
                    slot = at;
                    break;
                }
            }
            if (slot < 0) {
                return ENLIST_FAILED;
            }
        }
        if (!WorldApi.Pay(-OfferMerc(offer).price)) {
            return ENLIST_FAILED;
        }
        WorldApi.Release(OFFER_SPEED[offer], OFFER_FIRE[offer]);
        ClearOffer(offer);
        if (paired) {
            for (var n = 0; n < 2; n++) {
                var at = n == 0 ? first : second;
                var old = StateApi.memberUnit[at];
                if (old != Refs.None) {
                    Actions.Remove(old);
                }
                StateApi.ClearMember(at);
                PLACED[at] = -1;
            }
        }
        StateApi.memberKind[slot] = (long)kind;
        StateApi.memberChampion[slot] = paired ? 1 : 0;
        StateApi.memberUnit[slot] = unit;
        var place = Stand(kind, to);
        StateApi.memberHome[slot] = place;
        PLACED[slot] = -1;
        Sim.Set(unit, Prop.Rank, UnitRank(slot));
        Send(slot, place);
        if (paired) {
            StateApi.SetPicks(StateApi.picks + 1);
        }
        return paired ? ENLIST_CHAMPION : ENLIST_HIRED;
    }

    public static void FullLine()
    {
        var line = new Line().Text("队伍已满");
        Fraction(line).Text("：先遣散");
        var rank = CampRank();
        if (rank < CampApi.IMPROVE.Length) {
            line.Text("，或选军需官按 G 升级（").Num((long)CampApi.IMPROVE[rank]).Text("）");
        }
        Say(line.Text("。"));
    }

    // --------------------------------------------------------------- Supplies
    public static bool Pick(int at)
    {
        var perk = CHOICES[at];
        if (StateApi.picks <= 0 || perk < 0) {
            return false;
        }
        // What this taking adds: after the grant it would be the next one's.
        var effect = PerksApi.Effect((int)perk);
        PerksApi.Grant((int)perk);
        StateApi.SetPicks(StateApi.picks - 1);
        // Trucks anew: a second order to the old ones picks nothing.
        for (var truck = 0; truck < 3; truck++) {
            var unit = TRUCKS[truck];
            if (unit != Refs.None) {
                Actions.Remove(unit);
            }
            TRUCKS[truck] = Refs.None;
            CHOICES[truck] = -1;
        }
        // A supply can change a rank.
        for (var member = 0; member < MAX_COMPANY; member++) {
            if (StateApi.IsEmpty(member)) {
                continue;
            }
            var unit = StateApi.memberUnit[member];
            if (unit != Refs.None) {
                Sim.Set(unit, Prop.Rank, UnitRank(member));
            }
        }
        var line = new Line().Text("获得补给：").Text(PerksApi.Name((int)perk)).Text("，").Text(effect);
        if (StateApi.picks > 0 && AnyChoice()) {
            line.Text("；还可选 ").Num(StateApi.picks).Text(" 次");
        }
        Say(line.Text("。"));
        return true;
    }

    /** Three trucks while there is a pick and something left to pick. */
    public static void ShowSupplies()
    {
        if (StateApi.picks <= 0) {
            return;
        }
        if (CHOICES[0] < 0 && CHOICES[1] < 0 && CHOICES[2] < 0) {
            PerksApi.Choices();
            for (var at = 0; at < 3; at++) {
                CHOICES[at] = (long)PerksApi.drawn[at];
            }
        }
        for (var at = 0; at < 3; at++) {
            if (CHOICES[at] < 0 || TRUCKS[at] != Refs.None) {
                continue;
            }
            var spot = WorldApi.Offset(StateApi.Camp(), (at - 1) * SPACING, SUPPLY_DY);
            var unit = Create(spot, CRATES[at]);
            if (unit != Refs.None) {
                WorldApi.Hold(unit);
                TRUCKS[at] = unit;
            }
        }
    }

    public static long[] UNITS = new long[MAX_OFFERS];

    /** The choice, if one is on the field. */
    public static bool ChoiceLine()
    {
        if (StateApi.picks <= 0 || (TRUCKS[0] == Refs.None && TRUCKS[1] == Refs.None && TRUCKS[2] == Refs.None)) {
            return false;
        }
        for (var at = 0; at < MAX_OFFERS; at++) {
            UNITS[at] = Refs.None;
        }
        for (var at = 0; at < 3; at++) {
            UNITS[at] = CHOICES[at] >= 0 ? TRUCKS[at] : Refs.None;
        }
        var len = LeftToRight();
        if (len == 0) {
            return false;
        }
        // Names and effects on two lines: on one, three of them are too wide.
        var names = new Line().Text("移走一辆车选补给，左起：");
        var effects = new Line().Text("效果：");
        for (var place = 0; place < len; place++) {
            var perk = (int)CHOICES[SHOWN_AT[place]];
            var gap = place == 0 ? "" : "｜";
            names.Text(gap).Text(PerksApi.Name(perk));
            effects.Text(gap).Text(PerksApi.Effect(perk));
        }
        Say(names);
        Say(effects);
        return true;
    }

    // ------------------------------------------------------------------- Camp
    public static int Kept()
    {
        var count = 0;
        for (var at = 0; at < Row(); at++) {
            if (IsKept(at)) {
                count++;
            }
        }
        return count;
    }

    public static int Draw()
    {
        var odds = CampRank() * 3;
        var roll = Sim.Random(1, 100);
        var tier = 0;
        var sum = CampApi.ODDS[odds];
        while (roll > sum && tier + 1 < 3) {
            tier++;
            sum += CampApi.ODDS[odds + tier];
        }
        var count = 0;
        for (var kind = 0; kind < ContentApi.MERCS.Length; kind++) {
            if (ContentApi.MERCS[kind].tier == tier) {
                count++;
            }
        }
        if (count == 0) {
            return Sim.Random(0, ContentApi.MERCS.Length - 1);
        }
        var nth = Sim.Random(0, count - 1);
        var seen = 0;
        for (var kind = 0; kind < ContentApi.MERCS.Length; kind++) {
            if (ContentApi.MERCS[kind].tier != tier) {
                continue;
            }
            if (seen == nth) {
                return kind;
            }
            seen++;
        }
        return 0;
    }

    /** Stands offer `at` on its spot: the one it keeps, or a draw. */
    public static void Stock(int at, bool drawNew)
    {
        if (drawNew && !IsKept(at)) {
            OFFER_KIND[at] = (long)Draw();
        }
        if (OFFER_KIND[at] < 0) {
            return;
        }
        var count = Row();
        var dx = at * SPACING - ((count - 1) * SPACING) / 2;
        var spot = WorldApi.Offset(StateApi.Camp(), dx, 0);
        var unit = Create(spot, OfferMerc(at).id);
        if (unit == Refs.None) {
            if (!IsKept(at)) {
                ClearOffer(at);
            }
            return;
        }
        OFFER_UNIT[at] = unit;
        WorldApi.Hold(unit);
        OFFER_SPEED[at] = WorldApi.heldSpeed;
        OFFER_FIRE[at] = WorldApi.heldFire;
        if (IsKept(at)) {
            Sim.Set(unit, Prop.Rank, 1);
        }
    }

    /** A row that was hired out is drawn new for nothing. */
    public static bool Refill()
    {
        if (!RowIsOut()) {
            return false;
        }
        for (var at = 0; at < Row(); at++) {
            Stock(at, true);
        }
        return !RowIsOut();
    }

    public static bool Redraw()
    {
        var free = Row() - Kept();
        if (free == 0) {
            Sim.Log("货位全都保留着：先选中按 G 取消保留。");
            return true;
        }
        if (WorldApi.Credits() < (long)CampApi.REDRAW) {
            Short(new Line().Text("钱不够，换货"), CampApi.REDRAW);
            return true;
        }
        if (!WorldApi.Pay(-CampApi.REDRAW)) {
            Sim.Log("现在不能换货。");
            return true;
        }
        for (var at = 0; at < Row(); at++) {
            if (IsKept(at)) {
                continue;
            }
            TakeAway(at);
            ClearOffer(at);
        }
        var drawn = false;
        for (var at = 0; at < Row(); at++) {
            if (IsKept(at)) {
                continue;
            }
            Stock(at, true);
            if (OFFER_UNIT[at] != Refs.None) {
                drawn = true;
            }
        }
        if (!drawn) {
            WorldApi.Pay(CampApi.REDRAW);
            Sim.Log("货位放不下新佣兵，换货的钱已退回。");
            return true;
        }
        var line = new Line().Text("换货 -").Num((long)CampApi.REDRAW);
        if (Kept() > 0) {
            line.Text("（保留的 ").Num((long)Kept()).Text(" 个不变）");
        }
        Say(Purse(line).Text("。"));
        return true;
    }

    public static void Improve()
    {
        var rank = CampRank();
        if (rank >= CampApi.IMPROVE.Length) {
            Say(Fraction(new Line().Text("营地已是最高 3 级：5 个货位，队伍")).Text("。"));
            return;
        }
        var cost = CampApi.IMPROVE[rank];
        if (WorldApi.Credits() < (long)cost) {
            Short(new Line().Text("钱不够，升级营地"), cost);
            return;
        }
        if (!WorldApi.Pay(-cost)) {
            Sim.Log("现在不能升级营地。");
            return;
        }
        // The row is centred, so every offer moves.
        for (var at = 0; at < MAX_OFFERS; at++) {
            TakeAway(at);
        }
        var old = Row();
        StateApi.SetCampRank((long)(rank + 1));
        for (var at = 0; at < Row(); at++) {
            Stock(at, at >= old);
        }
        // The row's zone grew over some of the line.
        for (var at = 0; at < MAX_COMPANY; at++) {
            if (StateApi.IsEmpty(at)) {
                continue;
            }
            var home = StateApi.memberHome[at];
            if (InRow(home)) {
                var to = Stand(StateApi.KindOf(at), home);
                if (!Send(at, to)) {
                    StateApi.memberHome[at] = to;
                }
            }
        }
        var line = new Line().Text("营地 ").Num((long)(rank + 2)).Text(" 级 -").Num((long)cost);
        Purse(line);
        if (rank + 1 < CampApi.IMPROVE.Length) {
            line.Text("，下次升级 ").Num((long)CampApi.IMPROVE[rank + 1]);
        }
        Say(line.Text("。"));
    }

    public static void EnsureOfficer()
    {
        if (officerUnit != Refs.None) {
            return;
        }
        // The camp's own cell held the player's first unit; and any armed unit of
        // the bound types will do rather than none.
        for (var n = 0; n < 4; n++) {
            var id = n < 3 ? OFFICER : ContentApi.MERCS[0].id;
            var dy = n == 0 ? OFFICER_DY : n == 1 ? -OFFICER_DY : 0;
            var unit = Create(WorldApi.Offset(StateApi.Camp(), 0, dy), id);
            if (unit != Refs.None) {
                WorldApi.Hold(unit);
                officerUnit = unit;
                return;
            }
        }
    }

    public static long Create(long spot, string id)
    {
        if (fails >= MAX_FAILS) {
            return Refs.None;
        }
        var made = WorldApi.CreateNear(spot, id, StateApi.Player());
        if (made == Refs.None) {
            fails++;
        }
        return made;
    }

    public static bool Lost(long unit)
    {
        return unit != Refs.None && !WorldApi.Alive(unit);
    }

    public static void ForgetTheLost()
    {
        for (var at = 0; at < MAX_OFFERS; at++) {
            if (Lost(OFFER_UNIT[at])) {
                if (IsKept(at)) {
                    OFFER_UNIT[at] = Refs.None;
                }
                else {
                    ClearOffer(at);
                }
            }
        }
        for (var at = 0; at < 3; at++) {
            if (Lost(TRUCKS[at])) {
                TRUCKS[at] = Refs.None;
            }
        }
        if (Lost(officerUnit)) {
            officerUnit = Refs.None;
        }
        for (var at = 0; at < MAX_COMPANY; at++) {
            if (Lost(StateApi.memberUnit[at])) {
                StateApi.memberUnit[at] = Refs.None;
            }
        }
    }

    // ----------------------------------------------------------------- Ground
    public static bool InRow(long cell)
    {
        if (cell == Refs.None) {
            return false;
        }
        var dx = WorldApi.DeltaX(StateApi.Camp(), cell);
        var dy = WorldApi.DeltaY(StateApi.Camp(), cell);
        var half = ((Row() - 1) * SPACING + 1) / 2;
        return Math.Abs(dy) <= ROW_DEPTH && Math.Abs(dx) <= half + 1;
    }

    public static bool IsOutside(long cell)
    {
        return Chebyshev(WorldApi.DeltaX(StateApi.Camp(), cell), WorldApi.DeltaY(StateApi.Camp(), cell)) > REACH;
    }

    public static int ClampReach(int value)
    {
        return value < -REACH ? -REACH : value > REACH ? REACH : value;
    }

    /** The closest place in the line to `wanted` that `kind` can stand on. */
    public static long Stand(int kind, long wanted)
    {
        var at = StateApi.Camp();
        var dx = WorldApi.DeltaX(at, wanted);
        var dy = WorldApi.DeltaY(at, wanted);
        if (InRow(wanted)) {
            dy = dy < 0 ? -ROW_DEPTH - 1 : ROW_DEPTH + 1;
        }
        var place = WorldApi.Offset(at, ClampReach(dx), ClampReach(dy));
        var speed = (ContentApi.Merc(kind).tags & ContentApi.FOOT) != 0 ? SpeedType.Foot : SpeedType.Track;
        for (var ring = 0; ring <= 3; ring++) {
            for (var y = -ring; y <= ring; y++) {
                for (var x = -ring; x <= ring; x++) {
                    var cell = WorldApi.Offset(place, x, y);
                    if (Chebyshev(x, y) == ring && !IsOutside(cell) && !InRow(cell) && Cell.Passable(cell, speed) && Sim.LastStatus == Vera20k.Status.Ok) {
                        return cell;
                    }
                }
            }
        }
        return place;
    }

    // -------------------------------------------------------------- Interface
    public static long FirstRowUnit()
    {
        for (var at = 0; at < Row(); at++) {
            if (OFFER_UNIT[at] != Refs.None) {
                return OFFER_UNIT[at];
            }
        }
        return Refs.None;
    }

    /**
     * Queues the order a player would give a camp unit for the interface's
     * message `what` (`ProtoApi.MSG_*`) about offer, truck or member `index`: a
     * button does what the order does, through `apply`. Nothing when the unit
     * it needs is not in camp.
     */
    public static void UiOrder(byte what, int index)
    {
        var offer = index < Row() ? OFFER_UNIT[index] : Refs.None;
        if (what == ProtoApi.MSG_HIRE) {
            if (offer != Refs.None) {
                Queue(offer, (int)Command.Move, FreePlace());
            }
        }
        else {
            if (what == ProtoApi.MSG_KEEP) {
                if (offer != Refs.None) {
                    Queue(offer, (int)Command.Guard, Refs.None);
                }
            }
            else {
                if (what == ProtoApi.MSG_REDRAW) {
                    // The officer, or any camp unit the same key works on.
                    var unit = officerUnit != Refs.None ? officerUnit : FirstRowUnit();
                    if (unit != Refs.None) {
                        Queue(unit, (int)Command.Stop, Refs.None);
                    }
                }
                else {
                    if (what == ProtoApi.MSG_IMPROVE) {
                        if (officerUnit != Refs.None) {
                            Queue(officerUnit, (int)Command.Guard, Refs.None);
                        }
                    }
                    else {
                        if (what == ProtoApi.MSG_START) {
                            var unit = officerUnit;
                            for (var at = 0; at < MAX_COMPANY && unit == Refs.None; at++) {
                                unit = StateApi.memberUnit[at];
                            }
                            if (unit == Refs.None) {
                                unit = FirstRowUnit();
                            }
                            if (unit != Refs.None) {
                                Queue(unit, (int)Command.Scatter, Refs.None);
                            }
                        }
                        else {
                            if (what == ProtoApi.MSG_PICK) {
                                var truck = index < 3 ? TRUCKS[index] : Refs.None;
                                if (truck != Refs.None) {
                                    Queue(truck, (int)Command.Move, WorldApi.Offset(StateApi.Camp(), 0, SUPPLY_DY - 2));
                                }
                            }
                            else {
                                if (what == ProtoApi.MSG_DISMISS) {
                                    // Into the row: a dismissal.
                                    var unit = index < MAX_COMPANY ? StateApi.memberUnit[index] : Refs.None;
                                    if (unit != Refs.None) {
                                        Queue(unit, (int)Command.Move, StateApi.Camp());
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    /** The first place of the starting line that no member calls home. */
    public static long FreePlace()
    {
        var at = StateApi.Camp();
        for (var n = 0; n < MAX_COMPANY; n++) {
            var spot = WorldApi.Offset(at, ((n % 5) - 2) * 2, 4 + (n / 5) * 2);
            var free = true;
            for (var member = 0; member < MAX_COMPANY; member++) {
                if (StateApi.memberHome[member] == spot) {
                    free = false;
                }
            }
            if (free) {
                return spot;
            }
        }
        return WorldApi.Offset(at, 0, 4);
    }

    // The camp as `proto` publishes it, written by `uiView`.
    public static long viewOffers = 0;

    public static long viewChoices = 0;

    public static long viewCompanyLow = 0;

    public static long viewCompanyHigh = 0;

    public static long viewFlags = 0;

    public static void UiView()
    {
        long offers = 0;
        for (var at = 0; at < Row(); at++) {
            var kind = OFFER_KIND[at];
            var packed = ProtoApi.PackOffer(kind >= 0 ? (int)kind : -1, IsKept(at), OFFER_UNIT[at] != Refs.None);
            offers = ProtoApi.WithByte(offers, at, packed);
        }
        var trucks = TRUCKS[0] != Refs.None || TRUCKS[1] != Refs.None || TRUCKS[2] != Refs.None;
        long choices = 0;
        for (var at = 0; at < 3; at++) {
            var perk = CHOICES[at];
            if (TRUCKS[at] != Refs.None && perk >= 0 && StateApi.picks > 0) {
                choices = ProtoApi.WithByte(choices, at, (byte)(perk + 1));
            }
        }
        long low = 0;
        long high = 0;
        for (var at = 0; at < MAX_COMPANY; at++) {
            var packed = ProtoApi.PackMember(StateApi.IsEmpty(at) ? -1 : StateApi.KindOf(at), StateApi.IsChampion(at), StateApi.memberUnit[at] != Refs.None);
            if (at < 5) {
                low = ProtoApi.WithByte(low, at % 5, packed);
            }
            else {
                high = ProtoApi.WithByte(high, at % 5, packed);
            }
        }
        long flags = 0;
        if (officerUnit != Refs.None) {
            flags |= ProtoApi.FLAG_OFFICER;
        }
        if (trucks && StateApi.picks > 0) {
            flags |= ProtoApi.FLAG_TRUCKS;
        }
        viewOffers = offers;
        viewChoices = choices;
        viewCompanyLow = low;
        viewCompanyHigh = high;
        viewFlags = flags;
    }

    // ----------------------------------------------------------------- Phases
    /** Puts the camp and the company on the cleared field. */
    public static void Open()
    {
        fails = 0;
        musters++;
        officerUnit = Refs.None;
        for (var at = 0; at < 3; at++) {
            TRUCKS[at] = Refs.None;
        }
        for (var at = 0; at < MAX_OFFERS; at++) {
            OFFER_UNIT[at] = Refs.None;
        }
        EnsureOfficer();
        for (var at = 0; at < Row(); at++) {
            Stock(at, true);
        }
        ShowSupplies();
        long missing = 0;
        var at0 = StateApi.Camp();
        for (var at = 0; at < MAX_COMPANY; at++) {
            PLACED[at] = -1;
            StateApi.memberUnit[at] = Refs.None;
            if (StateApi.IsEmpty(at)) {
                continue;
            }
            if (StateApi.memberHome[at] == Refs.None) {
                StateApi.memberHome[at] = WorldApi.Offset(at0, ((at % 5) - 2) * 2, 4 + (at / 5) * 2);
            }
            var id = ContentApi.Merc(StateApi.KindOf(at)).id;
            var made = Create(StateApi.memberHome[at], id);
            if (made == Refs.None) {
                made = Create(WorldApi.Offset(at0, 0, 4), id);
            }
            if (made != Refs.None) {
                StateApi.memberUnit[at] = made;
                Sim.Set(made, Prop.Rank, UnitRank(at));
            }
            else {
                missing++;
            }
        }
        Opening(missing);
    }

    /**
     * At most five lines, the row last: the newest line stays longest. The
     * first muster opens with the credit (README.md).
     */
    public static void Opening(long missing)
    {
        var muster = musters;
        if (muster == 1) {
            Sim.Log("玩法参考 B 站 UP 主 MK 的红警酒馆，致谢。");
            Sim.Log("把货位佣兵移到空地＝雇佣；队员移动＝列阵，移回货位＝遣散退半价。");
            Say(new Line().Text("军需官：S 换货 ").Num((long)CampApi.REDRAW).Text("、G 升级 ").Num((long)CampApi.IMPROVE[0]).Text("、X 开战（队员也行）；货位：G 保留、X 查看。"));
        }
        var noOfficer = officerUnit == Refs.None;
        if (noOfficer) {
            Sim.Log("军需官进不了场：选中任意单位按 X 开战。");
        }
        else {
            if (missing > 0) {
                Say(Fraction(new Line().Text("有 ").Num(missing).Text(" 人进不了场，本轮缺阵；队伍")).Text("。"));
            }
            else {
                if (StateApi.picks > 0) {
                }
                else {
                    if (muster == 2) {
                        Sim.Log("三名同种普通队员合成一名精锐并得一次补给，满员也能雇第三名。");
                    }
                    else {
                        if (muster == 3) {
                            Sim.Log("G 保留的佣兵换货和下轮都不走；队员站位会一直沿用。");
                        }
                    }
                }
            }
        }
        if (muster > 1 || (!noOfficer && missing == 0)) {
            StatusLine();
        }
        ChoiceLine();
        RowLine(false);
    }

    /** Takes down all but the company, and settles where each member stands. */
    public static void Close()
    {
        for (var at = 0; at < 4; at++) {
            var unit = at < 3 ? TRUCKS[at] : officerUnit;
            if (unit != Refs.None) {
                Actions.Remove(unit);
            }
            if (at < 3) {
                TRUCKS[at] = Refs.None;
            }
            else {
                officerUnit = Refs.None;
            }
        }
        for (var at = 0; at < MAX_OFFERS; at++) {
            TakeAway(at);
            if (!IsKept(at)) {
                ClearOffer(at);
            }
        }
        var now = (long)Sim.Frame();
        for (var at = 0; at < MAX_COMPANY; at++) {
            var placed = PLACED[at];
            PLACED[at] = -1;
            // One who was not ordered keeps the place, not where it was squeezed.
            var unit = StateApi.memberUnit[at];
            if (unit == Refs.None || placed < 0) {
                continue;
            }
            // One still on the way will stand where it was sent.
            if (now - placed < SET_OFF) {
                continue;
            }
            var moving = Sim.Get(unit, Prop.Moving);
            if (Sim.LastStatus == Vera20k.Status.Ok && moving == 1) {
                continue;
            }
            var cell = WorldApi.CellOf(unit);
            if (cell != Refs.None && cell != StateApi.memberHome[at]) {
                StateApi.memberHome[at] = Stand(StateApi.KindOf(at), cell);
            }
        }
    }

    // ------------------------------------------------------------------- Text
    public static Line Fraction(Line line)
    {
        return line.Text(" ").Num((long)Company()).Text("/").Num((long)Places());
    }

    /** The money left and the places used, after every action. */
    public static Line Purse(Line line)
    {
        return Fraction(line.Text("，余 ").Num(WorldApi.Credits()).Text("，队伍"));
    }

    public static void Short(Line line, int cost)
    {
        var money = WorldApi.Credits();
        Say(line.Text("要 ").Num((long)cost).Text("，余 ").Num(money).Text("（还差 ").Num((long)cost - money).Text("）。"));
    }

    public static void StartLine()
    {
        long ready = 0;
        for (var at = 0; at < MAX_COMPANY; at++) {
            if (StateApi.memberUnit[at] != Refs.None) {
                ready++;
            }
        }
        Say(Purse(new Line().Text("点兵结束，").Num(ready).Text(" 人出战")).Text("。"));
    }

    public static void StatusLine()
    {
        var rank = CampRank();
        var line = new Line().Text("营地 ").Num((long)(rank + 1)).Text(" 级");
        Purse(line).Text("；换货 ").Num((long)CampApi.REDRAW);
        if (rank < CampApi.IMPROVE.Length) {
            line.Text("，升级 ").Num((long)CampApi.IMPROVE[rank]);
        }
        else {
            line.Text("，已满级");
        }
        Say(line.Text("。"));
    }

    // `leftToRight`'s result: the places of `UNITS` as they stand on the
    // screen, where x − y grows to the right.
    public static int[] SHOWN_KEY = new int[MAX_OFFERS];

    public static int[] SHOWN_AT = new int[MAX_OFFERS];

    /** Sorts the units in `UNITS` left to right into `SHOWN_AT`; how many there are. */
    public static int LeftToRight()
    {
        var len = 0;
        for (var at = 0; at < MAX_OFFERS; at++) {
            var unit = UNITS[at];
            if (unit == Refs.None) {
                continue;
            }
            var cell = WorldApi.CellOf(unit);
            if (cell == Refs.None) {
                continue;
            }
            var x = WorldApi.DeltaX(StateApi.Camp(), cell);
            var y = WorldApi.DeltaY(StateApi.Camp(), cell);
            if (len < MAX_OFFERS) {
                SHOWN_KEY[len] = x - y;
                SHOWN_AT[len] = at;
                len++;
            }
        }
        for (var end = 1; end < len; end++) {
            var at = end;
            while (at > 0 && SHOWN_KEY[at] < SHOWN_KEY[at - 1]) {
                var key = SHOWN_KEY[at];
                SHOWN_KEY[at] = SHOWN_KEY[at - 1];
                SHOWN_KEY[at - 1] = key;
                var index = SHOWN_AT[at];
                SHOWN_AT[at] = SHOWN_AT[at - 1];
                SHOWN_AT[at - 1] = index;
                at--;
            }
        }
        return len;
    }

    public static void RowLine(bool fresh)
    {
        for (var at = 0; at < MAX_OFFERS; at++) {
            UNITS[at] = at < Row() ? OFFER_UNIT[at] : Refs.None;
        }
        var len = LeftToRight();
        if (len == 0) {
            Sim.Log("货位空着：选中军需官按 S 换货。");
            return;
        }
        var line = new Line().Text(fresh ? "免费新货左起：" : "货位左起：");
        for (var place = 0; place < len; place++) {
            var at = SHOWN_AT[place];
            var merc = OfferMerc(at);
            line.Text(place == 0 ? "" : " ").Text(merc.name).Num((long)merc.price);
            if (IsKept(at)) {
                line.Text("[留]");
            }
        }
        Say(line);
    }

    public static void Initialize()
    {
        for (var at = 0; at < MAX_OFFERS; at++) {
            OFFER_KIND[at] = -1;
        }
        for (var at = 0; at < MAX_COMPANY; at++) {
            PLACED[at] = -1;
        }
    }
}
