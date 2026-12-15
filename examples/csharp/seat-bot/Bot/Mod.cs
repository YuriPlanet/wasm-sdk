using System;
using System.Collections.Generic;
using Vera20k;

// 完整流程演示：展开基地车 → 建设基础设施 → 补充矿车与军队 → 侦察和进攻。
// 只通过玩家命令操作自己的席位，不直接加钱、生成物体或修改规则。
public sealed class Mod : BotModule
{
    // 每 15 帧只做一种工作，建设、生产、战斗轮转，避免单帧集中查询。
    private const int TickFrames = 15;
    private const int AttackSize = 6;
    private const int AttackInterval = 450;
    private const int ScoutTimeout = 3000;
    private const int MaxPages = 8;
    private const int InfantryLimit = 24;
    private const int TankLimit = 24;
    private const int MinerLimit = 2;
    private const int Mcv = 0, Yard = 1, Power = 2, Refinery = 3,
        Barracks = 4, WarFactory = 5, Infantry = 6, Tank = 7, Miner = 8;

    // 此示例支持原版苏军、盟军。尤里使用奴隶矿场，不能照搬普通矿厂经济。
    // 类型从当前规则中解析，绝不假设规则里的数字 ID 固定。
    private readonly string[][] names =
    [
        [UnitNames.SovietMcv, BuildingNames.SovietConstructionYard,
         BuildingNames.TeslaReactor, BuildingNames.SovietOreRefinery,
         BuildingNames.SovietBarracks, BuildingNames.SovietWarFactory,
         UnitNames.Conscript, UnitNames.RhinoTank, UnitNames.WarMiner],
        [UnitNames.AlliedMcv, BuildingNames.AlliedConstructionYard,
         BuildingNames.AlliedPowerPlant, BuildingNames.AlliedOreRefinery,
         BuildingNames.AlliedBarracks, BuildingNames.AlliedWarFactory,
         UnitNames.GI, UnitNames.GrizzlyTank, UnitNames.ChronoMiner]
    ];
    private readonly long[][] types = [new long[9], new long[9]];
    private readonly long[] one = new long[1];
    private readonly Dictionary<long, long> ownedResults = new();
    private long pendingOwnedType, pendingOwnedAfter;
    private bool ownedAcrossFrames;
    private readonly long[] page = new long[64];
    private readonly long[] army = new long[Order.MaxUnits];
    private readonly long[] miners = new long[8];
    private readonly long[] places = new long[64 * MaxPages];

    // 普通实例字段随模块状态保存；不依赖系统时间或外部随机数。
    private long house, scoutTarget, placingType, infantryRallyFactory, vehicleRallyFactory;
    private int side = -1, visits, refusedKey, placeFailures, nextStart;
    private int lastDeploy = -60, lastAttack = -AttackInterval, scoutSince;
    private bool unsupportedLogged;

    public override void OnInit()
    {
        // 派发键在初始化阶段固定下来；读档时不能重新注册出另一组键。
        refusedKey = Dispatch.OnEvent(OnOrderRefused);
    }

    public override void OnScenarioStart()
    {
        house = Globals.SeatHouse();
        if (house == Refs.None)
        {
            Sim.Log("seat-bot: no seat");
            return;
        }
        for (int s = 0; s < names.Length; s++)
            for (int i = 0; i < names[s].Length; i++)
                types[s][i] = Rules.TechnoType(names[s][i]);

        // Bot 只能创建向自身模块派发的普通触发器，不能注册决策干预。
        Trigger.On(EventKind.OrderRefused).ForHouse(house).Enqueue(refusedKey).Create();
        if (Sim.LastStatus != Status.Ok) Sim.Log("seat-bot: refusal trigger unavailable");
        Sim.Log("seat-bot: ready");
    }

    public override void OnFrame()
    {
        int frame = Sim.Frame();
        if (house == Refs.None || (pendingOwnedType == Refs.None && frame % TickFrames != 0)) return;
        if (!Read(house, Prop.IsDefeated, out long defeated) || defeated != 0)
        {
            ResetOwnedSearch();
            return;
        }

        if (pendingOwnedType != Refs.None)
        {
            // 续查帧专门处理一页，扫描上限较高时也不会叠加其他查询的开销。
            ScanOwnedPage(pendingOwnedType, pendingOwnedAfter, out _);
            if (Sim.LastStatus != Status.Ok) ResetOwnedSearch();
            return;
        }

        Act(frame);
        if (pendingOwnedType == Refs.None) ResetOwnedSearch();
    }

    private void Act(int frame)
    {
        if (side < 0 && !DetectSide()) return;
        if (!Owned(Type(Yard), out long yard)) return;
        if (yard == Refs.None) { Deploy(frame); return; }
        if (!Read(yard, Prop.Cell, out long home) || home == Refs.None) return;

        switch (visits % 3)
        {
            case 0: Build(home); break;
            case 1: Train(home); break;
            default: Attack(home, frame); break;
        }
        if (pendingOwnedType == Refs.None) visits++;
    }

    private long Type(int slot) => types[side][slot];
    private static bool Read(long reference, Prop prop, out long value)
    {
        value = Sim.Get(reference, prop);
        return Sim.LastStatus == Status.Ok;
    }

    // OnMap 排除生产线里尚未出场的成品；正生命值排除死亡动画中的单位。
    private Query OwnQuery(long type) => Query.Objects().OwnedBy(house).SeenBy(house)
        .OfType(type).Where(Prop.OnMap, Op.Eq, 1).Where(Prop.HealthPercent, Op.Gt, 0);

    private bool Owned(long type, out long result)
    {
        result = Refs.None;
        if (type == Refs.None) return true;
        if (ownedResults.TryGetValue(type, out result))
        {
            // 跨帧期间，已找到的对象可能离场、被摧毁或换了所有者。
            if (!ownedAcrossFrames || result == Refs.None ||
                (Read(result, Prop.Owner, out long owner) && owner == house &&
                 Read(result, Prop.Type, out long actualType) && actualType == type &&
                 Read(result, Prop.OnMap, out long onMap) && onMap == 1 &&
                 Read(result, Prop.HealthPercent, out long health) && health > 0)) return true;
            ownedResults.Remove(type);
        }

        if (!ownedAcrossFrames) return ScanOwnedPage(type, 0, out result);
        pendingOwnedType = type;
        pendingOwnedAfter = 0;
        return false;
    }

    private bool ScanOwnedPage(long type, long after, out long result)
    {
        result = Refs.None;
        var found = OwnQuery(type).Page(one, after);
        if (Sim.LastStatus != Status.Ok) return false;
        if (found.Count == 0 && found.Next != 0)
        {
            // 扫描达到上限时可能一项也没匹配到。只有 Next 为零才表示已查完。
            ownedAcrossFrames = true;
            pendingOwnedType = type;
            pendingOwnedAfter = found.Next;
            return false;
        }
        if (found.Count > 0) result = one[0];
        ownedResults[type] = result;
        pendingOwnedType = Refs.None;
        return true;
    }

    private void ResetOwnedSearch()
    {
        ownedResults.Clear();
        pendingOwnedType = Refs.None;
        pendingOwnedAfter = 0;
        ownedAcrossFrames = false;
    }

    private bool DetectSide()
    {
        for (int s = 0; s < types.Length; s++)
        {
            if (!Owned(types[s][Mcv], out long mcv) || !Owned(types[s][Yard], out long yard)) return false;
            if (mcv == Refs.None && yard == Refs.None) continue;
            foreach (long type in types[s])
                if (type == Refs.None)
                {
                    if (!unsupportedLogged) Sim.Log("seat-bot: required rules type missing");
                    unsupportedLogged = true;
                    return false;
                }
            side = s;
            Sim.Log(s == 0 ? "seat-bot: Soviet build order" : "seat-bot: Allied build order");
            return true;
        }
        if (!unsupportedLogged) Sim.Log("seat-bot: waiting for a Soviet/Allied MCV or yard");
        unsupportedLogged = true;
        return false;
    }

    private void Deploy(int frame)
    {
        if (frame - lastDeploy < 60 || !Owned(Type(Mcv), out long mcv) || mcv == Refs.None) return;
        // Ok 只是成功入队，实际命令下一帧执行；不能立即假定建造厂已经出现。
        lastDeploy = frame;
        House.Order(house, Order.DeployMcv(new[] { mcv }));
    }

    private void Build(long home)
    {
        if (!Read(house, Prop.Factory_Building_Ready, out long ready)) return;
        if (ready != 0)
        {
            if (Read(house, Prop.Factory_Building_Type, out long product) && product != Refs.None)
                Place(product, home);
            return;
        }
        placingType = Refs.None;
        placeFailures = 0;
        if (!Read(house, Prop.Factory_Building_Queued, out long queued) || queued != 0) return;
        if (!Read(house, Prop.LowPower, out long lowPower)) return;

        // 先保证经济，再造兵营和战车工厂。被摧毁的关键建筑也会被补建。
        long next = lowPower != 0 ? Type(Power) : Refs.None;
        for (int slot = Power; next == Refs.None && slot <= WarFactory; slot++)
        {
            if (!Owned(Type(slot), out long building)) return;
            if (building == Refs.None) next = Type(slot);
        }
        if (next != Refs.None && Affordable(next, 0))
            House.Order(house, Order.QueueProduction(next));
    }

    private bool Affordable(long type, int reserve)
        => Read(house, Prop.Money, out long money) && Read(type, Prop.Cost, out long cost)
            && cost >= 0 && money >= cost + reserve;

    private void Place(long product, long home)
    {
        if (placingType != product) { placingType = product; placeFailures = 0; }
        // OfType 是被放置建筑的类型，SeenBy 是建造者；Placeable 由宿主校验地形、占用和邻接。
        var query = Query.Cells().Near(home, 12 * Cell.LeptonsPerCell).OfType(product)
            .SeenBy(house).Where(Prop.Placeable, Op.Eq, 1);
        if (!Collect(query, places, 0, places.Length, out int count) || count == 0) return;
        int best = 0;
        long bestScore = long.MaxValue;
        for (int i = 0; i < count; i++)
        {
            // 留一点间距，避免所有建筑都紧贴建造厂出口。
            long score = Math.Abs(Distance2(places[i], home) - 20);
            if (score < bestScore) { best = i; bestScore = score; }
        }
        // 入队后仍可能失败；收到 CannotPlace 时换候选格，不能永远撞同一个位置。
        int candidate = (int)((best + (long)placeFailures) % count);
        if (House.Order(house, Order.PlaceReadyBuilding(product, places[candidate])) != Status.Ok)
            AdvancePlacement();
    }

    private void OnOrderRefused(EventRecord record)
    {
        if (record.House == house && record.Value == (long)Command.PlaceReadyBuilding
            && record.Value2 == (long)RefuseReason.CannotPlace) AdvancePlacement();
    }

    private void AdvancePlacement()
    {
        placeFailures = placeFailures == int.MaxValue ? 0 : placeFailures + 1;
    }

    private void Train(long home)
    {
        if (!Owned(Type(Refinery), out long refinery) || refinery == Refs.None) return;
        if (!Owned(Type(Barracks), out long barracks) || !Owned(Type(WarFactory), out long factory)) return;
        if (!Collect(OwnQuery(Type(Miner)), miners, 0, miners.Length, out int minerCount)) return;
        SendIdleMiners(home, minerCount);
        if (!Read(house, Prop.Money, out long budget)) return;

        // 先给基础建设留钱；停留在贫穷阶段时，矿车比坦克重要。
        int reserve = factory == Refs.None ? 1500 : 500;
        // 载具线优先处理，防止步兵抢走重建第一辆矿车所需的最后资金。
        if (factory != Refs.None)
        {
            Rally(factory, home, ref vehicleRallyFactory);
            long unit = minerCount < MinerLimit ? Type(Miner) : Type(Tank);
            int limit = minerCount < MinerLimit ? MinerLimit : TankLimit;
            TrainLine(unit, limit, FactoryKind.Vehicle, Prop.Factory_Vehicle_Queued,
                Prop.Factory_Vehicle_Ready, minerCount == 0 ? 0 : reserve, ref budget);
        }
        if (barracks != Refs.None && minerCount > 0)
        {
            Rally(barracks, home, ref infantryRallyFactory);
            TrainLine(Type(Infantry), InfantryLimit, FactoryKind.Infantry, Prop.Factory_Infantry_Queued,
                Prop.Factory_Infantry_Ready, reserve, ref budget);
        }
    }

    private void Rally(long factory, long home, ref long previous)
    {
        if (previous != factory && House.Order(house, Order.SetRally(new[] { factory }, home)) == Status.Ok)
            previous = factory;
    }

    private void TrainLine(long type, int limit, FactoryKind kind, Prop queuedProp, Prop readyProp, int reserve, ref long budget)
    {
        if (!Read(house, readyProp, out long ready) || !Read(house, queuedProp, out long queued)) return;
        // 即使不能再消费，也要把已完成的单位放出来。
        if (ready != 0) House.Order(house, Order.TakeProduct(kind));
        if (queued >= 2) return;
        if (!Collect(OwnQuery(type), army, 0, limit, out int count) || count + queued >= limit) return;
        if (!Read(type, Prop.Cost, out long cost) || cost < 0 || budget < cost + reserve) return;
        if (House.Order(house, Order.QueueProduction(type)) == Status.Ok) budget -= cost;
    }

    private void SendIdleMiners(long home, int count)
    {
        int idle = 0;
        for (int i = 0; i < count; i++)
            if (Read(miners[i], Prop.Mission, out long mission)
                && (mission == (long)Mission.Guard || mission == (long)Mission.Sleep || mission == (long)Mission.Stop))
                miners[idle++] = miners[i];
        if (idle == 0) return;
        // 已在采矿、返厂或移动的矿车不重置任务；仅唤醒闲置矿车。
        var query = Query.Cells().Near(home, 24 * Cell.LeptonsPerCell).SeenBy(house)
            .Where(Prop.Revealed, Op.Eq, 1).Where(Prop.Ore, Op.Gt, 0);
        var found = query.Page(one);
        if (Sim.LastStatus != Status.Ok || found.Count == 0) return;
        House.Order(house, new Order(Command.Harvest, one[0], 0, Slice(miners, idle)));
    }

    private void Attack(long home, int frame)
    {
        if (frame - lastAttack < AttackInterval) return;
        if (!Collect(OwnQuery(Type(Infantry)), army, 0, InfantryLimit, out int count)
            || !Collect(OwnQuery(Type(Tank)), army, count, count + TankLimit, out count)
            || count < AttackSize) return;
        // Relation 必须相对自己判断，不能把“不是自己”当成敌人，否则会攻击盟友。
        if (!VisibleEnemy(home, true, out long target)) return;
        if (target == Refs.None && !VisibleEnemy(home, false, out target)) return;
        if (target != Refs.None) scoutTarget = Refs.None;
        else target = Scout(home, count, frame);
        if (target == Refs.None) return;
        if (House.Order(house, Order.AttackMove(Slice(army, count), target)) == Status.Ok)
        {
            lastAttack = frame;
            Sim.Log("seat-bot: attack/scout order");
        }
    }

    private bool VisibleEnemy(long home, bool buildingsOnly, out long target)
    {
        var query = Query.Objects().SeenBy(house).Where(Prop.Relation, Op.Eq, (long)Relation.Enemy)
            .Where(Prop.Visible, Op.Eq, 1).Where(Prop.OnMap, Op.Eq, 1).Where(Prop.HealthPercent, Op.Gt, 0);
        if (buildingsOnly) query.Where(Prop.Category, Op.Eq, (long)Category.Building);
        target = Refs.None;
        long after = 0, distance = long.MaxValue;
        for (int p = 0; p < MaxPages; p++)
        {
            var found = query.Page(page, after);
            if (Sim.LastStatus != Status.Ok) return false;
            for (int i = 0; i < found.Count; i++)
                if (Read(page[i], Prop.Cell, out long cell) && cell != Refs.None && Distance2(cell, home) < distance)
                { target = cell; distance = Distance2(cell, home); }
            if (found.Next == 0) break;
            after = found.Next;
        }
        return true;
    }

    private long Scout(long home, int count, int frame)
    {
        if (scoutTarget != Refs.None)
        {
            bool reached = false;
            for (int i = 0; i < count && !reached; i++)
                reached = Read(army[i], Prop.Cell, out long cell) && Distance2(cell, scoutTarget) <= 36;
            // 不要每次发令就换目标：保持到有单位抵达，或超时跳过不可达起点。
            if (!reached && frame - scoutSince < ScoutTimeout) return scoutTarget;
        }
        scoutTarget = Refs.None;
        for (int i = 0; i < 8; i++)
        {
            int start = nextStart;
            nextStart = (nextStart + 1) % 8;
            if (Read(Refs.Waypoint(start), Prop.Cell, out long cell) && cell != Refs.None
                && Distance2(cell, home) > 400)
            { scoutTarget = cell; scoutSince = frame; break; }
        }
        return scoutTarget;
    }

    private bool Collect(Query query, long[] output, int offset, int limit, out int count)
    {
        count = offset;
        long after = 0;
        limit = Math.Min(limit, output.Length);
        for (int p = 0; p < MaxPages && count < limit; p++)
        {
            var found = query.Page(page, after);
            if (Sim.LastStatus != Status.Ok) return false;
            for (int i = 0; i < found.Count && count < limit; i++) output[count++] = page[i];
            if (found.Next == 0) break;
            after = found.Next;
        }
        return true;
    }

    private static long[] Slice(long[] source, int count)
    {
        var selected = new long[count];
        for (int i = 0; i < count; i++) selected[i] = source[i];
        return selected;
    }

    private static long Distance2(long a, long b)
    {
        long dx = Cell.X(a) - Cell.X(b), dy = Cell.Y(a) - Cell.Y(b);
        return dx * dx + dy * dy;
    }
}
