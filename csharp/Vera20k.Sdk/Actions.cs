namespace Vera20k;

/// <summary>Typed simulation actions. Text and binary parameters are owned by the SDK.</summary>
public static partial class Actions
{
    private static Status Run(ActionKind kind, long target, ActionParams parameters = default)
    {
        Sim.Action(kind, target, parameters);
        return Sim.LastStatus;
    }

    private static Status Run(ActionKind kind, long target, string text)
    {
        Sim.Action(kind, target, default, text);
        return Sim.LastStatus;
    }

    public static Status LaunchSuperWeapon(long house, long kind, long at)
        => Run(ActionKind.LaunchSuperWeapon, house, new ActionParams { Id = Types.Id(kind), Cell = at });
    // A weapon ID of -1 selects the shooter's slot in Value.
    public static Status FireWeapon(long shooter, int slot, long at = Refs.None, long cell = 0)
        => Run(ActionKind.FireWeapon, shooter, new ActionParams
        {
            Id = -1, Value = slot, Other = at, Cell = cell
        });
    public static Status DetonateWeapon(long at, long weapon, long source)
        => Run(ActionKind.DetonateWeapon, at, new ActionParams { Id = Types.Id(weapon), Other = source });
    public static Status DetonateWarhead(long at, long warhead, int damage)
        => Run(ActionKind.DetonateWarhead, at, new ActionParams { Id = Types.Id(warhead), Value = damage });

    public static long CreateObject(long at, long kind, long house)
        => Sim.Action(ActionKind.CreateObject, at, new ActionParams
        {
            Id = Types.Id(kind), Arg = (int)Mission.None, House = house
        });
    public static Status Remove(long target)
        => Run(ActionKind.Remove, target);
    public static Status Kill(long target, long source)
        => Run(ActionKind.Kill, target, new ActionParams { Other = source });
    /// <summary>Applies damage using a warhead reference from <see cref="Rules.Warhead"/> or <see cref="Refs.Type"/>.</summary>
    public static Status Damage(long target, int amount, long warhead, long source = Refs.None)
        => Run(ActionKind.Damage, target, DamageParameters(amount, warhead, source));
    internal static ActionParams DamageParameters(int amount, long warhead, long source = Refs.None)
        => new() { Id = Types.Id(warhead), Value = amount, Other = source };
    public static Status Heal(long target, int amount)
        => Run(ActionKind.Heal, target, new ActionParams { Value = amount });
    public static Status Convert(long target, long kind, int frames = 0)
        => Run(ActionKind.Convert, target, new ActionParams { Id = Types.Id(kind), Value2 = frames });
    public static Status SetOwner(long target, long house)
        => Run(ActionKind.SetOwner, target, new ActionParams { House = house });
    public static Status AddPassenger(long transport, long passenger)
        => Run(ActionKind.AddPassenger, transport, new ActionParams { Other = passenger });

    public static Status SetMission(long target, Mission mission, long at = 0)
        => Run(ActionKind.SetMission, target, new ActionParams { Arg = (int)mission, Cell = at });
    public static Status SetMissionOn(long target, Mission mission, long on)
        => Run(ActionKind.SetMission, target, new ActionParams { Arg = (int)mission, Other = on });
    public static Status ClearTarget(long target)
        => Run(ActionKind.ClearTarget, target);
    public static Status Teleport(long target, long to, Blocked blocked)
        => Run(ActionKind.Teleport, target, new ActionParams { Arg = (int)blocked, Cell = to });
    public static Status Push(long target, long toward, int distance, int frames)
        => Run(ActionKind.Push, target, new ActionParams { Cell = toward, Value = distance, Value2 = frames });
    public static Status SetFacing(long target, int facing)
        => Run(ActionKind.SetFacing, target, new ActionParams { Value = facing & 0xff });

    public static Status ClearDisguise(long target)
        => Run(ActionKind.ClearDisguise, target);
    public static Status ClearMindControl(long target)
        => Run(ActionKind.ClearMindControl, target);
    public static Status AddExperience(long target, int points)
        => Run(ActionKind.AddExperience, target, new ActionParams { Value = points });
    public static Status AddAmmo(long target, int amount)
        => Run(ActionKind.AddAmmo, target, new ActionParams { Value = amount });

    public static Status SetProperty(long target, Prop prop, long value)
        => Run(ActionKind.SetProperty, target, new ActionParams { Id = (int)prop, Value = value });
    public static long Modify(long target, Prop prop, ModifierOp op, long value, int frames, int group)
        => Sim.Action(ActionKind.Modify, target, new ActionParams
        {
            Id = (int)prop, Arg = (int)op, Arg2 = group, Value = value, Value2 = frames
        });
    public static Status RemoveModifiers(long target, int group, Prop prop = (Prop)(-1))
        => Run(ActionKind.RemoveModifiers, target, new ActionParams { Id = (int)prop, Arg2 = group });

    public static Status SpawnAnim(long at, int anim)
        => Run(ActionKind.SpawnAnim, at, new ActionParams { Id = anim });
    public static Status AttachAnim(long target, int anim, long frames = 0)
        => Run(ActionKind.AttachAnim, target, new ActionParams { Id = anim, Value2 = frames });
    public static Status DetachAnim(long target, int anim = -1)
        => Run(ActionKind.DetachAnim, target, new ActionParams { Id = anim });

    public static Status AddMoney(long house, int amount)
        => Run(ActionKind.AddMoney, house, new ActionParams { Value = amount });
    public static Status SetScore(long house, int score)
        => Run(ActionKind.SetScore, house, new ActionParams { Value = score });
    public static Status AddScore(long house, int score)
        => Run(ActionKind.AddScore, house, new ActionParams { Value = score });
    public static Status AllowType(long house, long kind, bool allow)
        => Run(ActionKind.AllowType, house, new ActionParams { Id = Types.Id(kind), Value = allow ? 1 : 0 });
    public static Status EndFor(long house, Outcome outcome)
        => Run(ActionKind.EndFor, house, new ActionParams { Arg = (int)outcome });

    public static Status RaiseEvent(int @event, long target, long other, long value, long value2, long house = Refs.None)
        => Run(ActionKind.RaiseEvent, target, new ActionParams
        {
            Id = @event, Other = other, Value = value, Value2 = value2, House = house
        });
    public static Status Log(string line)
        => Run(ActionKind.Log, Refs.None, line);

    // Compatibility entry points for callers that supply numeric action IDs.
    public static Status RunText(int kind, long target, string text)
        => Run((ActionKind)kind, target, text);
    public static Status Bare(int kind)
        => Run((ActionKind)kind, Refs.None);
    public static Status Valued(int kind, long target, long value)
        => Run((ActionKind)kind, target, new ActionParams { Value = value });
    public static Status Teamed(int kind, long target, long team)
        => Run((ActionKind)kind, target, new ActionParams { Id = Types.Id(team) });
}
