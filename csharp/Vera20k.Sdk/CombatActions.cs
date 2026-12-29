namespace Vera20k;

public static partial class Actions
{
    private static Status Run(ActionKind kind, long target, ActionParams parameters = default)
    {
        Sim.Action(kind, target, parameters);
        return Sim.LastStatus;
    }

    /// <summary>Creates one projectile at an object or cell. Use type IDs, not references, in the spec.
    /// With Weapon = -1, supply a positive speed in leptons per frame.</summary>
    public static unsafe long CreateProjectile(long origin, ProjectileSpec spec, int speed = 0, long source = Refs.None)
    {
        if (spec.ProjectileType < 0 || spec.Weapon < -1 || speed < 0 || (spec.Weapon == -1 && speed == 0))
        {
            Sim.Check((int)Status.Refused);
            return Refs.None;
        }
        // The local copy is addressable for the entire synchronous call.
        return Sim.Action(ActionKind.CreateProjectile, origin, new ActionParams
        {
            Value = speed, Other = source, Extra = (int)&spec, ExtraLength = ProjectileSpec.ByteSize
        });
    }

    public static Status DetonateProjectile(long projectile) => Run(ActionKind.DetonateProjectile, projectile);
    public static Status RemoveProjectile(long projectile) => Run(ActionKind.RemoveProjectile, projectile);

    /// <summary>Zero selects each engine default. Health is per mille, with -1 disabling the health floor.
    /// Post is a cell reference. SpyApproach uses target as its building.</summary>
    public static Status AttachRoutine(long unit, RoutineKind kind, int healthFloor = 0, int standoffCells = 0,
        int radiusCells = 0, int holdFrames = 0, long post = Refs.None, long target = Refs.None)
    {
        if ((uint)kind > (uint)RoutineKind.AirSplit || healthFloor is < -1 or > 1000 ||
            (uint)standoffCells > 64 || (uint)radiusCells > 64 || (uint)holdFrames > 600)
            return Sim.Check((int)Status.Refused);
        return Run(ActionKind.AttachRoutine, unit, new ActionParams
        {
            Id = (int)kind, Arg = healthFloor, Arg2 = standoffCells, Value = radiusCells, Value2 = holdFrames,
            Cell = post, Other = target
        });
    }

    public static Status DetachRoutine(long unit) => Run(ActionKind.DetachRoutine, unit, new ActionParams { Id = -1 });
    public static Status DetachRoutine(long unit, RoutineKind kind) => (uint)kind <= (uint)RoutineKind.AirSplit
        ? Run(ActionKind.DetachRoutine, unit, new ActionParams { Id = (int)kind })
        : Sim.Check((int)Status.Refused);
}
