using System;
namespace Vera20k;

public static class Rules
{
    private static long Named(NameKind kind, string name)
    {
        int id = Sim.Lookup(kind, name);
        return id < 0 ? Refs.None : Refs.Type(kind, id);
    }
    public static long TechnoType(string name) => Named(NameKind.TechnoType, name);
    public static long Weapon(string name) => Named(NameKind.Weapon, name);
    public static long Warhead(string name) => Named(NameKind.Warhead, name);
    public static long Projectile(string name) => Named(NameKind.Projectile, name);
    public static long SuperWeaponType(string name) => Named(NameKind.SuperWeapon, name);
    public static long Country(string name) => Named(NameKind.Country, name);
    public static long TeamType(string name) => Named(NameKind.TeamType, name);
    public static int Anim(string name) => Sim.Lookup(NameKind.Anim, name);
    public static string Get(string section, string key) => Sim.RulesGet(section, key);
    public static Status Set(string section, string key, string value) => Sim.RulesSet(section, key, value);
}

public static partial class Types
{
    public static long BuildCost(long type) => Sim.Get(type, Prop.BuildCost);
    public static long Make(NameKind kind, int id) => Refs.Type(kind, id);
    public static long Any(NameKind kind) => Refs.Type(kind, -1);
    public static int Id(long reference) => Refs.TypeId(reference);
    public static NameKind Kind(long reference) => Refs.TypeKind(reference);
}

public static partial class Cell
{
    /// <summary>一个地图格的宽度，以世界坐标单位（lepton）计。 The width of one map cell in world-coordinate units (leptons).</summary>
    public const int LeptonsPerCell = 256;

    public static long At(int x, int y) => Refs.Cell(x, y);
    public static int X(long cell) => Refs.CellX(cell);
    public static int Y(long cell) => Refs.CellY(cell);
    public static long LandType(long cell) => Sim.Get(cell, Prop.LandType);
    public static long Height(long cell) => Sim.Get(cell, Prop.Height);
    public static long Overlay(long cell) => Sim.Get(cell, Prop.Overlay);
    public static long Ore(long cell) => Sim.Get(cell, Prop.Ore);
    public static long Waypoint(long cell) => Sim.Get(cell, Prop.Waypoint);
    /// <summary>Standing bridge deck: 0 none, 1 high bridge, 2 low bridge.</summary>
    public static int BridgeDeck(long cell) => (int)Sim.Get(cell, Prop.BridgeDeck);
    public static bool Passable(long cell, SpeedType speed) => Sim.Get(cell, (Prop)((int)Prop.Passable_Foot + (int)speed)) != 0;
}

public static class Waypoint
{
    public static long Number(int number) => Refs.Waypoint(number);
    public static long Cell(int number) => Refs.Waypoint(number);
}

public static class Modifier
{
    public static long Create(long target, Prop property, ModifierOp op, long value, int frames, long source = 0, int group = 0)
        => Sim.Modify(target, property, op, value, frames, source, group);
    public static long Add(long target, Prop property, long value, int frames) => Create(target, property, ModifierOp.Add, value, frames);
    public static long Multiply(long target, Prop property, long value, int frames) => Create(target, property, ModifierOp.Multiply, value, frames);
    public static long OverrideWith(long target, Prop property, long value, int frames) => Create(target, property, ModifierOp.Override, value, frames);
    public static Status Remove(long modifier) => Sim.Unmodify(modifier);
}

public static class TriggerRef
{
    public static Status Bind(long trigger, long reference) => Sim.TriggerBind(trigger, reference);
    public static Status Unbind(long trigger, long reference) => Sim.TriggerUnbind(trigger, reference);
    public static Status Remove(long trigger) => Sim.TriggerRemove(trigger);
    public static Status SetEnabled(long trigger, bool enabled) => Sim.Set(trigger, Prop.Enabled, enabled ? 1 : 0);
    public static int BindAllTypes(long trigger, NameKind kind)
    {
        Span<long> types = stackalloc long[64];
        Query query = Query.Types(Types.Any(kind));
        long after = 0;
        int count = 0;
        do
        {
            FindResult page = query.Page(types, after);
            if (Sim.LastStatus != Status.Ok) return count;
            for (int i = 0; i < page.Count; i++)
            {
                if (Bind(trigger, types[i]) != Status.Ok) return count;
                count++;
            }
            after = page.Next;
        } while (after != 0);
        return count;
    }
}

public static class ModuleEvent
{
    public static int Named(string name) => Sim.Lookup(NameKind.ModuleEvent, name);
}

public static class Notifications
{
    public static int Named(string name) => Sim.Lookup(NameKind.Notify, name);
    public static Status Send(long house, int id, ReadOnlySpan<byte> data) => Sim.SendNotify(house, id, data);
}
