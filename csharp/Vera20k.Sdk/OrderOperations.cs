namespace Vera20k;

public sealed unsafe partial class Order
{
    public const int MaxUnits = 64;
    public static Order MoveTo(long[] units, long cell) => Move(cell, units);
    public static Order MoveToObject(long[] units, long target) => new(Command.MoveToObject, target, 0, units);
    public static Order Attack(long[] units, long target) => Attack(target, units);
    public static Order AttackMove(long[] units, long cell) => new(Command.AttackMove, cell, 0, units);
    public static Order Guard(long[] units, long target) => new(Command.Guard, target, 0, units);
    public static Order DeployMcv(long[] units) => new(Command.DeployMcv, 0, 0, units);
    public static Order SetRally(long[] factories, long cell) => new(Command.SetRally, cell, 0, factories);
    public static Order CancelProduction(long type) => new(Command.CancelProductionByType, 0, type);
    public static Order PlaceReadyBuilding(long type, long cell) => new(Command.PlaceReadyBuilding, cell, type);
    public static Order Sell(long[] buildings) => new(Command.SellBuilding, 0, 0, buildings);
    public static Order LaunchSuperWeapon(long type, long cell) => new(Command.LaunchSuperWeapon, cell, type);
    /// <summary>Release a ready product from the specified factory queue, not a Category.</summary>
    public static Order TakeProduct(FactoryKind kind) => TakeProduct((long)kind);
    public static Order TakeProduct(long kind) => new(Command.TakeProduct, 0, kind);
}
