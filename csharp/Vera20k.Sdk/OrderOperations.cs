using System;

namespace Vera20k;

public sealed unsafe partial class Order
{
    /// <summary>Engine ABI entries per order; per-frame limits are enforced separately by the host.</summary>
    public const int MaxUnits = 1024;
    public static Order MoveTo(ReadOnlyMemory<long> units, long cell) => new(Command.Move, cell, 0, units);
    public static Order MoveToObject(ReadOnlyMemory<long> units, long target) => new(Command.MoveToObject, target, 0, units);
    /// <summary>Borrows the unit list. Changes to the underlying array before encoding affect the order.</summary>
    public static Order Attack(ReadOnlyMemory<long> units, long target) => new(Command.Attack, target, 0, units);
    /// <summary>Copies the unit list so the caller can reuse its buffer immediately.</summary>
    public static Order AttackCopy(ReadOnlySpan<long> units, long target) => new(Command.Attack, target, 0, units);
    public static Order AttackMove(ReadOnlyMemory<long> units, long cell) => new(Command.AttackMove, cell, 0, units);
    public static Order Guard(ReadOnlyMemory<long> units, long target) => new(Command.Guard, target, 0, units);
    public static Order DeployMcv(ReadOnlyMemory<long> units) => new(Command.DeployMcv, 0, 0, units);
    public static Order UndeployBuilding(ReadOnlyMemory<long> buildings) => new(Command.UndeployBuilding, 0, 0, buildings);
    public static Order SuspendProduction(long type) => new(Command.SuspendProduction, 0, type);
    public static Order ToggleRepair(ReadOnlyMemory<long> buildings) => new(Command.ToggleRepair, 0, 0, buildings);
    public static Order UnloadPassengers(ReadOnlyMemory<long> units) => new(Command.UnloadPassengers, 0, 0, units);
    public static Order CaptureBuilding(ReadOnlyMemory<long> units, long building) => new(Command.CaptureBuilding, building, 0, units);
    public static Order PlantC4(ReadOnlyMemory<long> units, long building) => new(Command.PlantC4, building, 0, units);
    public static Order ToggleInfantryDeploy(ReadOnlyMemory<long> units) => new(Command.ToggleInfantryDeploy, 0, 0, units);
    public static Order ForceAttackCell(ReadOnlyMemory<long> units, long cell) => new(Command.ForceAttackCell, cell, 0, units);
    public static Order SellWallAtCell(long cell) => new(Command.SellWallAtCell, cell);
    public static Order Scatter(ReadOnlyMemory<long> units) => new(Command.Scatter, 0, 0, units);
    public static Order TogglePrimaryFactory(ReadOnlyMemory<long> factories) => new(Command.TogglePrimaryFactory, 0, 0, factories);
    public static Order Enter(ReadOnlyMemory<long> units, long target) => new(Command.Enter, target, 0, units);
    public static Order Harvest(ReadOnlyMemory<long> units, long cell) => new(Command.Harvest, cell, 0, units);
    public static Order SetRally(ReadOnlyMemory<long> factories, long cell) => new(Command.SetRally, cell, 0, factories);
    public static Order CancelProduction(long type) => new(Command.CancelProductionByType, 0, type);
    public static Order PlaceReadyBuilding(long type, long cell) => new(Command.PlaceReadyBuilding, cell, type);
    public static Order Sell(ReadOnlyMemory<long> buildings) => new(Command.SellBuilding, 0, 0, buildings);
    public static Order LaunchSuperWeapon(long type, long cell) => new(Command.LaunchSuperWeapon, cell, type);
    /// <summary>Release a ready product from the specified factory queue, not a Category.</summary>
    public static Order TakeProduct(FactoryKind kind) => TakeProduct((long)kind);
    public static Order TakeProduct(long kind) => new(Command.TakeProduct, 0, kind);

    /// <summary>Add a Planning Mode waypoint. The host accepts Move, MoveToObject, Attack,
    /// AttackMove, Guard (with a target), CaptureBuilding, PlantC4, ForceAttackCell, Enter or Harvest.
    /// Simulation orders only, for computer houses with their own command source. Ok means queued;
    /// execution can still raise OrderRefused. Each path holds at most 16 waypoints.</summary>
    public static Order PlanWaypoint(Command command, long target, params ReadOnlySpan<long> units)
        => new(Command.PlanWaypoint, target, (long)command, units);

    /// <summary>Connect units to an existing planned cell/object waypoint, joining a path or
    /// closing a loop of at least three waypoints. Simulation orders only.</summary>
    public static Order PlanConnect(long waypoint, params ReadOnlySpan<long> units)
        => new(Command.PlanConnect, waypoint, 0, units);

    /// <summary>Start the computer house's waiting Planning Mode paths. Simulation orders only;
    /// Client.SendOrder returns Unsupported for all three Planning Mode commands.</summary>
    public static Order PlanCommit() => new(Command.PlanCommit);
}
