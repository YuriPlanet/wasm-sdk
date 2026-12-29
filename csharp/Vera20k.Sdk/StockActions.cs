namespace Vera20k;

public static partial class Actions
{
    public static Status PreferredTarget(long house, int value)
        => Run(ActionKind.PreferredTarget, house, new ActionParams { Value = value });
    public static Status PlayVoxelAnimAt(long at, int id)
        => Run(ActionKind.PlayVoxelAnimAt, at, new ActionParams { Id = id });
    public static Status RadarEvent(long at, int eventType)
        => Run(ActionKind.RadarEvent, at, new ActionParams { Value = eventType });
    public static Status ReduceOre(long at)
        => Run(ActionKind.ReduceOre, at);
    public static Status DamageBridgeAt(long at)
        => Run(ActionKind.DamageBridgeAt, at);
    public static Status LightFlashSmall(long at)
        => Run(ActionKind.LightFlashSmall, at);
    public static Status LightFlashMedium(long at)
        => Run(ActionKind.LightFlashMedium, at);
    public static Status LightFlashLarge(long at)
        => Run(ActionKind.LightFlashLarge, at);
    public static Status SetAmbientStep(int value)
        => Run(ActionKind.SetAmbientStep, 0, new ActionParams { Value = value });
    public static Status SetAmbientRate(int value)
        => Run(ActionKind.SetAmbientRate, 0, new ActionParams { Value = value });
    public static Status RatioAiTriggers(long house, int value)
        => Run(ActionKind.RatioAiTriggers, house, new ActionParams { Value = value });
    public static Status RatioAircraft(long house, int value)
        => Run(ActionKind.RatioAircraft, house, new ActionParams { Value = value });
    public static Status RatioInfantry(long house, int value)
        => Run(ActionKind.RatioInfantry, house, new ActionParams { Value = value });
    public static Status RatioUnits(long house, int value)
        => Run(ActionKind.RatioUnits, house, new ActionParams { Value = value });
    public static Status VeinGrowth(int value)
        => Run(ActionKind.VeinGrowth, 0, new ActionParams { Value = value });
    public static Status OreGrowth(int value)
        => Run(ActionKind.OreGrowth, 0, new ActionParams { Value = value });
    public static Status IceGrowth(int value)
        => Run(ActionKind.IceGrowth, 0, new ActionParams { Value = value });
    public static Status CreateParticleSystem(long at, int id)
        => Run(ActionKind.CreateParticleSystem, at, new ActionParams { Id = id });
    public static Status RemoveParticleSystems(long at)
        => Run(ActionKind.RemoveParticleSystems, at);
    public static Status FirestormOn(long house)
        => Run(ActionKind.FirestormOn, house);
    public static Status FirestormOff(long house)
        => Run(ActionKind.FirestormOff, house);
    public static Status FlashTeam(long teamType, int frames)
        => Run(ActionKind.FlashTeam, 0, new ActionParams { Id = Types.Id(teamType), Value = frames });
    public static Status TalkBubble(long teamType, int frames)
        => Run(ActionKind.TalkBubble, 0, new ActionParams { Id = teamType == Refs.None ? -1 : Types.Id(teamType), Value = frames });
    public static Status StopSoundsAt(long at)
        => Run(ActionKind.StopSoundsAt, at);
    public static Status PlayRadarMovieAndPause(int movie)
        => Run(ActionKind.PlayRadarMovieAndPause, 0, new ActionParams { Value = movie });
    public static Status SuperWeaponSetRecharge(long house, long kind, int frames)
        => Run(ActionKind.SuperWeaponSetRecharge, house, new ActionParams { Id = Types.Id(kind), Value = frames });
    public static Status SuperWeaponResetRecharge(long house, long kind)
        => Run(ActionKind.SuperWeaponResetRecharge, house, new ActionParams { Id = Types.Id(kind) });
    public static Status SetPreferredTargetCell(long house, long at)
        => Run(ActionKind.SetPreferredTargetCell, house, new ActionParams { Cell = at });
    public static Status ClearPreferredTargetCell(long house)
        => Run(ActionKind.ClearPreferredTargetCell, house);
    public static Status SetDefensiveTargetCell(long house, long at)
        => Run(ActionKind.SetDefensiveTargetCell, house, new ActionParams { Cell = at });
    public static Status ClearDefensiveTargetCell(long house)
        => Run(ActionKind.ClearDefensiveTargetCell, house);
    public static Status RetintRed(int value)
        => Run(ActionKind.RetintRed, 0, new ActionParams { Value = value });
    public static Status RetintGreen(int value)
        => Run(ActionKind.RetintGreen, 0, new ActionParams { Value = value });
    public static Status RetintBlue(int value)
        => Run(ActionKind.RetintBlue, 0, new ActionParams { Value = value });
    public static Status SetEvaVoice(int value)
        => Run(ActionKind.SetEvaVoice, 0, new ActionParams { Value = value });
    public static Status SetGroup(long target, int group)
        => Run(ActionKind.SetGroup, target, new ActionParams { Value = group });
}
