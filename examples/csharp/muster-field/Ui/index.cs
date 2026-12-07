using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.MusterField.Shared.SharedCampModule;
using ContentApi = Examples.MusterField.Shared.SharedContentModule;
using static Examples.MusterField.Shared.SharedDataIndexModule;
using static Examples.MusterField.Shared.SharedLineModule;
using PerksApi = Examples.MusterField.Shared.SharedPerksModule;
using ProtoApi = Examples.MusterField.Shared.SharedProtoModule;
using WavesApi = Examples.MusterField.Shared.SharedWavesModule;
using static Examples.MusterField.Interface.VarsModule;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Interface;

internal static class EntryModule
{
    // ----------------------------------------------------------------- Layout
    public static long TOP_LEFT = 0;

    public static long TOP_RIGHT = 2;

    public static long MIDDLE = 4;

    public static long BOTTOM_LEFT = 6;

    public static long MARGIN = 8;

    /** Below the match's top tabs. */
    public static long TOP = 24;

    /** Left of the sidebar: the top left holds the game's message lines. */
    public static long SIDEBAR = 176;

    /** Above the command bar along the battlefield's bottom. */
    public static long BOTTOM = 44;

    public static long GAP = 2;

    public static long CARD_WIDTH = 136;

    public static long CARD_GAP = 14;

    /** How far a frame picture reaches past what it holds, each side. */
    public static long FRAME = 5;

    public static long BUTTON_HEIGHT = 20;

    public static long CONTROL_WIDTH = 120;

    public static long COMPANY_WIDTH = 150;

    public static long SUPPLY_WIDTH = 150;

    /** Between the middles of two supply cards. */
    public static long SUPPLY_STEP = 176;

    public static long BAR_WIDTH = 240;

    /** Below the game's message lines. */
    public static long COMPANY_TOP = 140;

    /** A second dismiss click counts within so many seconds, whatever the game speed. */
    public static float CONFIRM_SECONDS = 3.0f;

    // The panel picture behind the column, the column and its rows.
    public static Item HUD_PANEL = new Item();

    public static Item HUD_COLUMN = new Item();

    public static Item HUD_WAVE = new Item();

    public static Item HUD_STATUS = new Item();

    public static Item HUD_PERKS = new Item();

    public static Item HUD_PHASE = new Item();

    public static Item HUD_RAIDERS = new Item();

    public static Card[] CARDS = [new Card(), new Card(), new Card(), new Card(), new Card()];

    public static Item CONTROLS_PANEL = new Item();

    public static Item CONTROLS_COLUMN = new Item();

    public static Item CONTROLS_TITLE = new Item();

    public static Item CONTROLS_REDRAW = new Item();

    public static Item CONTROLS_IMPROVE = new Item();

    public static Item CONTROLS_START = new Item();

    public static Item COMPANY_COLUMN = new Item();

    public static Item COMPANY_TITLE = new Item();

    public static Item[] MEMBERS = [new Item(), new Item(), new Item(), new Item(), new Item(), new Item(), new Item(), new Item(), new Item(), new Item()];

    public static Item SUPPLIES_TITLE = new Item();

    public static SupplyCard[] SUPPLY_CARDS = [new SupplyCard(), new SupplyCard(), new SupplyCard()];

    /** The member a first dismiss click armed, and the seconds it has left; −1 for none. */
    public static int armed = -1;

    public static float armedLeft = 0;

    // ------------------------------------------------------------------ State
    public static long MUSTER = 1;

    public static long IN_BATTLE = 2;

    public static Camp CAMP = new Camp();

    public static string TierName(int tier)
    {
        return tier == 0 ? "一阶" : tier == 1 ? "二阶" : "三阶";
    }

    // ------------------------------------------------------------------ Start
    public static long Column(Item item, long hold, long x, long y)
    {
        return item.Create(NodeKind.Column, Refs.None, new NodeProperties().With(Prop.Hold, hold).With(Prop.X, x).With(Prop.Y, y).With(Prop.Gap, GAP));
    }

    public static long Text(Item item, long parent)
    {
        return item.Create(NodeKind.Text, parent, new NodeProperties());
    }

    /** A text on one of this module's pictures: no black under it. */
    public static long Plain(Item item, long parent)
    {
        return item.Create(NodeKind.Text, parent, new NodeProperties().With(Prop.Backdrop, 0));
    }

    /** A frame picture, made before what it frames so that it is drawn under. */
    public static long Picture(Item item, long hold, long x, long y)
    {
        return item.Create(NodeKind.Image, Refs.None, new NodeProperties().With(Prop.Hold, hold).With(Prop.X, x).With(Prop.Y, y));
    }

    /** A button on its plate picture; the engine draws the label over it. */
    public static void Button(Item item, long parent, long width, string plate)
    {
        item.Create(NodeKind.Button, parent, new NodeProperties().With(Prop.Width, width).With(Prop.Height, BUTTON_HEIGHT));
        item.Art(plate);
    }

    public static void Start()
    {
        Picture(HUD_PANEL, TOP_RIGHT, SIDEBAR - FRAME, TOP - FRAME);
        HUD_PANEL.Art("mfpanh.pcx");
        var hud = Column(HUD_COLUMN, TOP_RIGHT, SIDEBAR, TOP);
        Plain(HUD_WAVE, hud);
        Plain(HUD_STATUS, hud);
        Plain(HUD_PERKS, hud);
        Plain(HUD_PHASE, hud);
        HUD_RAIDERS.Create(NodeKind.Bar, hud, new NodeProperties().With(Prop.Width, BAR_WIDTH).With(Prop.Height, 8));
        Picture(CONTROLS_PANEL, BOTTOM_LEFT, MARGIN - FRAME, BOTTOM - FRAME);
        CONTROLS_PANEL.Art("mfpanq.pcx");
        var controls = Column(CONTROLS_COLUMN, BOTTOM_LEFT, MARGIN, BOTTOM);
        Plain(CONTROLS_TITLE, controls);
        Button(CONTROLS_REDRAW, controls, CONTROL_WIDTH, "mfb120s.pcx");
        Button(CONTROLS_IMPROVE, controls, CONTROL_WIDTH, "mfb120s.pcx");
        Button(CONTROLS_START, controls, CONTROL_WIDTH, "mfb120r.pcx");
        CONTROLS_TITLE.SetLabel("军需官");
        for (var at = 0; at < MAX_OFFERS; at++) {
            var card = CARDS[at];
            var x = MARGIN + CONTROL_WIDTH + CARD_GAP + (long)at * (CARD_WIDTH + CARD_GAP);
            Picture(card.frame, BOTTOM_LEFT, x - FRAME, BOTTOM - FRAME);
            var node = Column(card.column, BOTTOM_LEFT, x, BOTTOM);
            card.portrait.Create(NodeKind.Image, node, new NodeProperties());
            Plain(card.name, node);
            Plain(card.info, node);
            Plain(card.merge, node);
            Button(card.hire, node, CARD_WIDTH, "mfb136g.pcx");
            Button(card.keep, node, CARD_WIDTH, "mfb136s.pcx");
        }
        var company = Column(COMPANY_COLUMN, TOP_LEFT, MARGIN, COMPANY_TOP);
        Text(COMPANY_TITLE, company);
        for (var at = 0; at < MAX_COMPANY; at++) {
            Button(MEMBERS[at], company, COMPANY_WIDTH, "mfb150s.pcx");
        }
        SUPPLIES_TITLE.Create(NodeKind.Text, Refs.None, new NodeProperties().With(Prop.Hold, MIDDLE).With(Prop.Y, -110));
        for (var at = 0; at < 3; at++) {
            var card = SUPPLY_CARDS[at];
            var x = ((long)at - 1) * SUPPLY_STEP;
            Picture(card.frame, MIDDLE, x, 0);
            card.frame.Art("mfsup.pcx");
            var node = Column(card.column, MIDDLE, x, 0);
            card.emblem.Create(NodeKind.Image, node, new NodeProperties());
            Plain(card.name, node);
            Plain(card.effect, node);
            Button(card.pick, node, SUPPLY_WIDTH, "mfb150t.pcx");
            card.pick.SetLabel("选这个");
        }
        if (HUD_COLUMN.node == Refs.None) {
            Client.Log("佣兵点兵场界面：建不了面板。");
        }
    }

    // ----------------------------------------------------------------- Render
    public static void Render(float dt, float alpha)
    {
        var left = armedLeft - dt;
        armedLeft = left;
        if (left <= 0) {
            armed = -1;
        }
        var me = Client.Viewer();
        var known = me != Refs.None;
        if (known) {
            CAMP.Read(me);
        }
        var playing = known && (CAMP.phase == MUSTER || CAMP.phase == IN_BATTLE);
        HUD_PANEL.Show(playing);
        HUD_COLUMN.Show(playing);
        var muster = known && CAMP.phase == MUSTER;
        CONTROLS_PANEL.Show(muster);
        CONTROLS_COLUMN.Show(muster);
        COMPANY_COLUMN.Show(muster);
        for (var at = 0; at < MAX_OFFERS; at++) {
            var card = CARDS[at];
            var shown = known && muster && at < CAMP.Row() && ProtoApi.KindOf(CAMP.offers[at]) >= 0;
            card.frame.Show(shown);
            card.column.Show(shown);
        }
        var picking = known && muster && (CAMP.flags & ProtoApi.FLAG_TRUCKS) != 0 && (CAMP.choices[0] >= 0 || CAMP.choices[1] >= 0 || CAMP.choices[2] >= 0);
        SUPPLIES_TITLE.Show(picking);
        for (var at = 0; at < 3; at++) {
            var card = SUPPLY_CARDS[at];
            var shown = picking && CAMP.choices[at] >= 0;
            card.frame.Show(shown);
            card.column.Show(shown);
        }
        if (!playing) {
            return;
        }
        Hud(CAMP);
        if (muster) {
            Controls(CAMP);
            Cards(CAMP);
            CompanyPanel(CAMP);
        }
        if (picking) {
            Supplies(CAMP);
        }
    }

    public static void Hud(Camp camp)
    {
        var number = Math.Min(Math.Max(camp.wave, 1), (long)WavesApi.WAVES);
        var wave = WavesApi.Get(number);
        HUD_WAVE.SetLabel(new Line().Text("第").Num(number).Text("/").Num((long)WavesApi.WAVES).Text("波【").Text(wave.name).Text("】自").Text(FRONT_NAMES[camp.front]).Text("来：").Text(wave.hint).Str);
        var status = new Line().Text("军旗 ").Num(camp.banners).Text("，营地 ").Num((long)(camp.rank + 1)).Text(" 级，队伍 ").Num((long)camp.Members()).Text("/").Num((long)camp.Places()).Text("，每杀 ").Num((long)wave.bounty);
        if (camp.picks > 0) {
            status.Text("，待选补给 ").Num(camp.picks);
        }
        HUD_STATUS.SetLabel(status.Str);
        var taken = new Line().Text("补给：");
        var any = false;
        for (var perk = 0; perk < PerksApi.PERKS; perk++) {
            var count = ProtoApi.Taken(camp.taken, perk);
            if (count > 0) {
                taken.TextIf(any, " ").Text(PerksApi.Name(perk));
                if (count > 1) {
                    taken.Text("x").Num(count);
                }
                any = true;
            }
        }
        HUD_PERKS.SetLabel(taken.Str);
        HUD_PERKS.Show(any);
        var ours = ProtoApi.Unbattle(camp.battle, 0);
        var theirs = ProtoApi.Unbattle(camp.battle, 1);
        var arrived = ProtoApi.Unbattle(camp.battle, 2);
        if (camp.phase == IN_BATTLE) {
            HUD_PHASE.SetLabel(new Line().Text("交战中：我方 ").Num(ours).Text(" 人，袭击者 ").Num(theirs).Text("/").Num(arrived).Str);
            var left = arrived > 0 ? (theirs * 100) / arrived : 0;
            HUD_RAIDERS.Fill((int)Math.Min(Math.Max(left, 0), 100));
            HUD_RAIDERS.Show(arrived > 0);
        }
        else {
            var result = ProtoApi.LastResult(camp.last);
            var line = new Line();
            if (result == 1 || result == 2) {
                line.Text("点兵中，上一战").Text(result == 1 ? "胜" : "败").Text("，歼 ").Num(ProtoApi.LastKills(camp.last)).Text("，得 ").Num(ProtoApi.LastPaid(camp.last)).TextIf(ProtoApi.LastSupply(camp.last), "+补给");
            }
            else {
                line.Text("点兵中：雇佣佣兵，三个同种合成精锐，准备好就开战");
            }
            HUD_PHASE.SetLabel(line.Str);
            HUD_RAIDERS.Show(false);
        }
    }

    public static void Controls(Camp camp)
    {
        var officer = (camp.flags & ProtoApi.FLAG_OFFICER) != 0;
        var free = false;
        for (var at = 0; at < camp.Row(); at++) {
            var offer = camp.offers[at];
            if (ProtoApi.KindOf(offer) >= 0 && !ProtoApi.BitA(offer)) {
                free = true;
            }
        }
        CONTROLS_REDRAW.SetLabel(new Line().Text("换货 ¥").Num((long)REDRAW).Str);
        CONTROLS_REDRAW.Button(true, free && camp.money >= (long)REDRAW);
        if (camp.rank < IMPROVE.Length) {
            var cost = IMPROVE[camp.rank];
            CONTROLS_IMPROVE.SetLabel(new Line().Text("升到 ").Num((long)(camp.rank + 2)).Text(" 级 ¥").Num((long)cost).Str);
            CONTROLS_IMPROVE.Button(true, officer && camp.money >= (long)cost);
        }
        else {
            CONTROLS_IMPROVE.SetLabel("营地已满级");
            CONTROLS_IMPROVE.Button(true, false);
        }
        var standing = 0;
        for (var at = 0; at < MAX_COMPANY; at++) {
            if (ProtoApi.Standing(camp.company[at])) {
                standing++;
            }
        }
        CONTROLS_START.SetLabel(new Line().Text("开战（").Num((long)standing).Text(" 人）").Str);
        CONTROLS_START.Button(true, true);
    }

    public static void Cards(Camp camp)
    {
        var room = camp.Members() < camp.Places();
        for (var at = 0; at < MAX_OFFERS && at < camp.Row(); at++) {
            var card = CARDS[at];
            var offer = camp.offers[at];
            var kind = ProtoApi.KindOf(offer);
            if (kind < 0) {
                continue;
            }
            var kept = ProtoApi.BitA(offer);
            var standing = ProtoApi.Standing(offer);
            var merc = ContentApi.Merc(kind);
            card.portrait.Art(new Line().Text("mfp_").Text(merc.id).Text(".pcx").Str);
            card.frame.Art(kept ? "mfcardk.pcx" : merc.tier == 0 ? "mfcard0.pcx" : merc.tier == 1 ? "mfcard1.pcx" : "mfcard2.pcx");
            card.name.SetLabel(new Line().Text(merc.name).TextIf(kept, "【留】").Str);
            var sort = (merc.tags & ContentApi.VEHICLE) != 0 ? "载具" : "步兵";
            card.info.SetLabel(new Line().Text("¥").Num((long)merc.price).Text(" ").Text(TierName(merc.tier)).Text(sort).Str);
            var same = camp.Same(kind);
            var merges = same >= 2;
            var merge = merges ? "再雇一个合成精锐！" : same == 1 ? "已有 1 个，凑三合一" : !standing ? "保留中，等空位" : "";
            // Always a row, so every card is as tall as its frame.
            card.merge.SetLabel(merge.Length == 0 ? " " : merge);
            var affordable = camp.money >= (long)merc.price;
            card.hire.SetLabel(merges ? "雇佣并合成" : "雇佣");
            card.hire.Button(true, standing && affordable && (room || merges));
            card.keep.SetLabel(kept ? "取消保留" : "保留");
            card.keep.Button(true, standing);
        }
    }

    public static void CompanyPanel(Camp camp)
    {
        var members = camp.Members();
        COMPANY_TITLE.SetLabel(new Line().Text("队伍 ").Num((long)members).Text("/").Num((long)camp.Places()).Text(members > 0 ? "（点两下遣散）" : "").Str);
        for (var at = 0; at < MAX_COMPANY; at++) {
            var item = MEMBERS[at];
            var member = camp.company[at];
            var kind = ProtoApi.KindOf(member);
            if (kind < 0) {
                item.Button(false, false);
                continue;
            }
            var champion = ProtoApi.BitA(member);
            var standing = ProtoApi.Standing(member);
            var merc = ContentApi.Merc(kind);
            var label = new Line();
            if (armed == at) {
                label.Text("遣散？退 ¥").Num((long)Refund(merc.price, champion));
            }
            else {
                label.TextIf(champion, "精锐 ").Text(merc.name).TextIf(!standing, "（缺阵）");
            }
            item.SetLabel(label.Str);
            item.Button(true, standing);
        }
    }

    public static void Supplies(Camp camp)
    {
        SUPPLIES_TITLE.SetLabel(new Line().Text("选一项补给，全队生效（还可选 ").Num(camp.picks).Text(" 次）").Str);
        for (var at = 0; at < 3; at++) {
            var card = SUPPLY_CARDS[at];
            var perk = camp.choices[at];
            if (perk < 0) {
                continue;
            }
            var taken = ProtoApi.Taken(camp.taken, perk);
            card.emblem.Art(new Line().Text("mfk_").Num((long)perk).Text(".pcx").Str);
            card.name.SetLabel(new Line().Text(PerksApi.Name(perk)).TextIf(taken > 0, "（已有）").Str);
            card.effect.SetLabel(PerksApi.Effect(perk, taken));
            card.pick.Button(true, true);
        }
    }

    // ----------------------------------------------------------------- Clicks
    public static byte[] MESSAGE = new byte[2];

    public static void Send(byte what, int index)
    {
        MESSAGE[0] = what;
        MESSAGE[1] = (byte)index;
        if (Client.SendMessage(MESSAGE) != Vera20k.Status.Ok) {
            // Spectators, a replay, or too many clicks at once.
            Client.Log("佣兵点兵场界面：操作没有发出。");
        }
    }

    public static void OnClick(ClientEventRecord @event)
    {
        var node = @event.Reference;
        if (CONTROLS_REDRAW.Is(node)) {
            Send(ProtoApi.MSG_REDRAW, 0);
            return;
        }
        if (CONTROLS_IMPROVE.Is(node)) {
            Send(ProtoApi.MSG_IMPROVE, 0);
            return;
        }
        if (CONTROLS_START.Is(node)) {
            Send(ProtoApi.MSG_START, 0);
            return;
        }
        for (var at = 0; at < MAX_OFFERS; at++) {
            var card = CARDS[at];
            if (card.hire.Is(node)) {
                Send(ProtoApi.MSG_HIRE, at);
                return;
            }
            if (card.keep.Is(node)) {
                Send(ProtoApi.MSG_KEEP, at);
                return;
            }
        }
        for (var at = 0; at < 3; at++) {
            if (SUPPLY_CARDS[at].pick.Is(node)) {
                Send(ProtoApi.MSG_PICK, at);
                return;
            }
        }
        for (var at = 0; at < MAX_COMPANY; at++) {
            if (MEMBERS[at].Is(node)) {
                if (armed == at) {
                    armed = -1;
                    Send(ProtoApi.MSG_DISMISS, at);
                }
                else {
                    armed = at;
                    armedLeft = CONFIRM_SECONDS;
                }
                return;
            }
        }
    }

    public static void Initialize()
    {
    }
}

internal sealed class Item
{
    public long node = Refs.None;

    public string label = "";

    public bool labelled = false;

    public string picture = "";

    public bool pictured = false;

    public int state = -1;

    public int filled = -1;

    public long Create(NodeKind kind, long parent, NodeProperties props)
    {
        var node = Ui.CreateWith(kind, parent, props);
        if (kind == NodeKind.Button && node != Refs.None) {
            Node.SetClickable(node, true);
        }
        this.node = node;
        return node;
    }

    public void SetLabel(string text)
    {
        if (this.labelled && this.label == text) {
            return;
        }
        if (Node.SetLabel(this.node, text) == Vera20k.Status.Ok) {
            this.label = text;
            this.labelled = true;
        }
    }

    public void Art(string name)
    {
        if (this.pictured && this.picture == name) {
            return;
        }
        if (Node.SetArt(this.node, name) == Vera20k.Status.Ok) {
            this.picture = name;
            this.pictured = true;
        }
    }

    public void Show(bool visible)
    {
        var state = visible ? 1 : 0;
        if (this.state != state && Node.SetVisible(this.node, visible) == Vera20k.Status.Ok) {
            this.state = state;
        }
    }

    public void Button(bool visible, bool enabled)
    {
        var state = (visible ? 1 : 0) | (enabled ? 2 : 0);
        if (this.state == state) {
            return;
        }
        if (Node.SetVisible(this.node, visible) == Vera20k.Status.Ok && Node.SetEnabled(this.node, enabled) == Vera20k.Status.Ok) {
            this.state = state;
        }
    }

    public void Fill(int percent)
    {
        if (this.filled != percent && Node.SetFill(this.node, percent) == Vera20k.Status.Ok) {
            this.filled = percent;
        }
    }

    public bool Is(long node)
    {
        return node != Refs.None && this.node == node;
    }
}

internal sealed class Card
{
    public Item frame = new Item();

    public Item column = new Item();

    public Item portrait = new Item();

    public Item name = new Item();

    public Item info = new Item();

    public Item merge = new Item();

    public Item hire = new Item();

    public Item keep = new Item();
}

internal sealed class SupplyCard
{
    public Item frame = new Item();

    public Item column = new Item();

    public Item emblem = new Item();

    public Item name = new Item();

    public Item effect = new Item();

    public Item pick = new Item();
}

internal sealed class Camp
{
    public long phase = 0;

    public long wave = 0;

    public long banners = 0;

    public int rank = 0;

    public long picks = 0;

    public long flags = 0;

    public byte[] offers = new byte[MAX_OFFERS];

    public int[] choices = new int[3];

    public byte[] company = new byte[MAX_COMPANY];

    public long taken = 0;

    public long battle = 0;

    public int front = 0;

    public long last = 0;

    public long money = 0;

    public void Read(long me)
    {
        var offers = MfOffers.Get(me);
        var choices = MfChoices.Get(me);
        var low = MfCompanyLow.Get(me);
        var high = MfCompanyHigh.Get(me);
        for (var at = 0; at < MAX_COMPANY; at++) {
            this.company[at] = ProtoApi.Byte(at < 5 ? low : high, at % 5);
        }
        for (var at = 0; at < MAX_OFFERS; at++) {
            this.offers[at] = ProtoApi.Byte(offers, at);
        }
        for (var at = 0; at < 3; at++) {
            var @byte = ProtoApi.Byte(choices, at);
            this.choices[at] = @byte > 0 ? (int)@byte - 1 : -1;
        }
        this.phase = MfPhase.Get(me);
        this.wave = MfWave.Get(me);
        this.banners = MfBanners.Get(me);
        this.rank = SharedCampModule.Rank(MfRank.Get(me));
        this.picks = MfPicks.Get(me);
        this.flags = MfFlags.Get(me);
        this.taken = MfTaken.Get(me);
        this.battle = MfBattle.Get(me);
        var front = MfFront.Get(me);
        this.front = (int)Math.Min(Math.Max(front, 0), (long)(FRONT_NAMES.Length - 1));
        this.last = MfLast.Get(me);
        var money = Client.Get(me, Prop.Money);
        this.money = Client.LastStatus == Vera20k.Status.Ok ? money : 0;
    }

    public int Members()
    {
        var count = 0;
        for (var at = 0; at < MAX_COMPANY; at++) {
            if (ProtoApi.KindOf(this.company[at]) >= 0) {
                count++;
            }
        }
        return count;
    }

    public int Places()
    {
        return PLACES[this.rank];
    }

    public int Row()
    {
        return ROW[this.rank];
    }

    public int Same(int kind)
    {
        var count = 0;
        for (var at = 0; at < MAX_COMPANY; at++) {
            var member = this.company[at];
            if (ProtoApi.KindOf(member) == kind && !ProtoApi.BitA(member)) {
                count++;
            }
        }
        return count;
    }
}
