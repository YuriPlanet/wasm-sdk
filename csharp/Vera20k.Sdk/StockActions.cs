namespace Vera20k;

public static partial class Actions
{
    public static Status DeclareWinner(string country)
        => Run(ActionKind.DeclareWinner, Refs.None, country);
    public static Status DeclareLoser(string country)
        => Run(ActionKind.DeclareLoser, Refs.None, country);
    public static Status AnnounceWin()
        => Run(ActionKind.AnnounceWin, Refs.None);
    public static Status AnnounceLose()
        => Run(ActionKind.AnnounceLose, Refs.None);
    public static Status EndScenario()
        => Run(ActionKind.EndScenario, Refs.None);

    public static Status DestroyTrigger(string id)
        => Run(ActionKind.DestroyTrigger, Refs.None, id);
    public static Status ForceTrigger(string id)
        => Run(ActionKind.ForceTrigger, Refs.None, id);
    public static Status EnableTrigger(string id)
        => Run(ActionKind.EnableTrigger, Refs.None, id);
    public static Status DisableTrigger(string id)
        => Run(ActionKind.DisableTrigger, Refs.None, id);
    public static Status DestroyTag(string id)
        => Run(ActionKind.DestroyTag, Refs.None, id);

    public static Status TimerStart()
        => Run(ActionKind.TimerStart, Refs.None);
    public static Status TimerStop()
        => Run(ActionKind.TimerStop, Refs.None);
    public static Status TimerExtend(int seconds)
        => Run(ActionKind.TimerExtend, Refs.None, new ActionParams { Value = seconds });
    public static Status TimerShorten(int seconds)
        => Run(ActionKind.TimerShorten, Refs.None, new ActionParams { Value = seconds });
    public static Status TimerSet(int seconds)
        => Run(ActionKind.TimerSet, Refs.None, new ActionParams { Value = seconds });
    public static Status TimerText(string label)
        => Run(ActionKind.TimerText, Refs.None, label);

    public static Status SetGlobal(int n)
        => Run(ActionKind.SetGlobal, Refs.None, new ActionParams { Value = n });
    public static Status ClearGlobal(int n)
        => Run(ActionKind.ClearGlobal, Refs.None, new ActionParams { Value = n });
    public static Status SetLocal(int n)
        => Run(ActionKind.SetLocal, Refs.None, new ActionParams { Value = n });
    public static Status ClearLocal(int n)
        => Run(ActionKind.ClearLocal, Refs.None, new ActionParams { Value = n });

    public static Status CreateTeam(long team)
        => Run(ActionKind.CreateTeam, Refs.None, new ActionParams { Id = Types.Id(team) });
    public static Status DestroyTeams(long team)
        => Run(ActionKind.DestroyTeams, Refs.None, new ActionParams { Id = Types.Id(team) });
    public static Status Reinforce(long team)
        => Run(ActionKind.Reinforce, Refs.None, new ActionParams { Id = Types.Id(team) });
    public static Status ReinforceAt(long team, long at)
        => Run(ActionKind.ReinforceAt, at, new ActionParams { Id = Types.Id(team) });
    public static Status ReinforceByChrono(long team, long at)
        => Run(ActionKind.ReinforceByChrono, at, new ActionParams { Id = Types.Id(team) });
    public static Status FlashTeam(long teamType, int frames)
        => Run(ActionKind.FlashTeam, Refs.None, new ActionParams { Id = Types.Id(teamType), Value = frames });
    public static Status TalkBubble(long teamType, int frames)
        => Run(ActionKind.TalkBubble, Refs.None, new ActionParams
        {
            Id = teamType == Refs.None ? -1 : Types.Id(teamType), Value = frames
        });

    public static Status ChangeHouse(long target, long house)
        => Run(ActionKind.ChangeHouse, target, new ActionParams { House = house });
    public static Status DestroyObject(long target)
        => Run(ActionKind.DestroyObject, target);
    public static Status SellBuilding(long target)
        => Run(ActionKind.SellBuilding, target);
    public static Status TurnOffBuilding(long target)
        => Run(ActionKind.TurnOffBuilding, target);
    public static Status TurnOnBuilding(long target)
        => Run(ActionKind.TurnOnBuilding, target);
    public static Status CreateBuildingAt(long at, long kind, long house)
        => Run(ActionKind.CreateBuildingAt, at, new ActionParams { Id = Types.Id(kind), House = house });
    public static Status SetGroup(long target, int group)
        => Run(ActionKind.SetGroup, target, new ActionParams { Value = group });

    public static Status SetTechLevel(long kind, int level)
        => Run(ActionKind.SetTechLevel, Refs.None, new ActionParams { Id = Types.Id(kind), Value = level });
    public static Status AutoBaseBuilding(long house, bool on)
        => Run(ActionKind.AutoBaseBuilding, house, new ActionParams { Value = on ? 1 : 0 });
    public static Status WakeGroup(int group)
        => Run(ActionKind.WakeGroup, Refs.None, new ActionParams { Value = group });
    public static Status WakeSleepers(long house)
        => Run(ActionKind.WakeSleepers, house);
    public static Status WakeHarmless(long house)
        => Run(ActionKind.WakeHarmless, house);

    public static Status RatioAiTriggers(long house, int value)
        => Run(ActionKind.RatioAiTriggers, house, new ActionParams { Value = value });
    public static Status RatioAircraft(long house, int value)
        => Run(ActionKind.RatioAircraft, house, new ActionParams { Value = value });
    public static Status RatioInfantry(long house, int value)
        => Run(ActionKind.RatioInfantry, house, new ActionParams { Value = value });
    public static Status RatioUnits(long house, int value)
        => Run(ActionKind.RatioUnits, house, new ActionParams { Value = value });

    public static Status PreferredTarget(long house, int value)
        => Run(ActionKind.PreferredTarget, house, new ActionParams { Value = value });
    public static Status SetPreferredTargetCell(long house, long at)
        => Run(ActionKind.SetPreferredTargetCell, house, new ActionParams { Cell = at });
    public static Status ClearPreferredTargetCell(long house)
        => Run(ActionKind.ClearPreferredTargetCell, house);
    public static Status SetDefensiveTargetCell(long house, long at)
        => Run(ActionKind.SetDefensiveTargetCell, house, new ActionParams { Cell = at });
    public static Status ClearDefensiveTargetCell(long house)
        => Run(ActionKind.ClearDefensiveTargetCell, house);
    public static Status SetAlternateBase(long house, long at)
        => Run(ActionKind.SetAlternateBase, house, new ActionParams { Cell = at });
    public static Status ClearAlternateBase(long house)
        => Run(ActionKind.ClearAlternateBase, house);

    public static Status OneTimeSuperWeapon(long house, long kind)
        => Run(ActionKind.OneTimeSuperWeapon, house, new ActionParams { Id = Types.Id(kind) });
    public static Status RepeatingSuperWeapon(long house, long kind)
        => Run(ActionKind.RepeatingSuperWeapon, house, new ActionParams { Id = Types.Id(kind) });
    public static Status SuperWeaponSetCharge(long house, long kind, int percent)
        => Run(ActionKind.SuperWeaponSetCharge, house, new ActionParams { Id = Types.Id(kind), Value = percent });
    public static Status SuperWeaponSetRecharge(long house, long kind, int frames)
        => Run(ActionKind.SuperWeaponSetRecharge, house, new ActionParams { Id = Types.Id(kind), Value = frames });
    public static Status SuperWeaponResetRecharge(long house, long kind)
        => Run(ActionKind.SuperWeaponResetRecharge, house, new ActionParams { Id = Types.Id(kind) });
    public static Status SuperWeaponReset(long house, long kind)
        => Run(ActionKind.SuperWeaponReset, house, new ActionParams { Id = Types.Id(kind) });

    public static Status FirestormOn(long house)
        => Run(ActionKind.FirestormOn, house);
    public static Status FirestormOff(long house)
        => Run(ActionKind.FirestormOff, house);
    public static Status IronCurtainAt(long at)
        => Run(ActionKind.IronCurtainAt, at);
    public static Status TeleportAll(long house, long to)
        => Run(ActionKind.TeleportAll, house, new ActionParams { Cell = to });

    public static Status IonStormStart(int duration)
        => Run(ActionKind.IonStormStart, Refs.None, new ActionParams { Value = duration });
    public static Status IonStormStop()
        => Run(ActionKind.IonStormStop, Refs.None);
    public static Status LightningStrike(long at)
        => Run(ActionKind.LightningStrike, at);
    public static Status LightningStormStrike(long at, long house)
        => Run(ActionKind.LightningStormStrike, at, new ActionParams { House = house });
    public static Status IonCannonStrike(long at)
        => Run(ActionKind.IonCannonStrike, at);
    public static Status NukeStrike(long at)
        => Run(ActionKind.NukeStrike, at);
    public static Status ChemStrike(long at)
        => Run(ActionKind.ChemStrike, at);
    public static Status MeteorShower(long at, int intensity)
        => Run(ActionKind.MeteorShower, at, new ActionParams { Value = intensity });

    public static Status RevealAll()
        => Run(ActionKind.RevealAll, Refs.None);
    public static Status RevealAround(long at)
        => Run(ActionKind.RevealAround, at);
    public static Status RevealZone(long at)
        => Run(ActionKind.RevealZone, at);
    public static Status GrowShroud()
        => Run(ActionKind.GrowShroud, Refs.None);
    public static Status Reshroud(long house)
        => Run(ActionKind.Reshroud, house);
    public static Status ReshroudAt(long at)
        => Run(ActionKind.ReshroudAt, at);

    public static Status CreateCrate(long at, int kind)
        => Run(ActionKind.CreateCrate, at, new ActionParams { Value = kind });
    public static Status DamageBridgeAt(long at)
        => Run(ActionKind.DamageBridgeAt, at);
    public static Status ReduceOre(long at)
        => Run(ActionKind.ReduceOre, at);
    public static Status OreGrowth(int value)
        => Run(ActionKind.OreGrowth, Refs.None, new ActionParams { Value = value });
    public static Status VeinGrowth(int value)
        => Run(ActionKind.VeinGrowth, Refs.None, new ActionParams { Value = value });
    public static Status IceGrowth(int value)
        => Run(ActionKind.IceGrowth, Refs.None, new ActionParams { Value = value });
    public static Status ToggleTrainCargo()
        => Run(ActionKind.ToggleTrainCargo, Refs.None);

    public static Status SetAmbientLight(int value)
        => Run(ActionKind.SetAmbientLight, Refs.None, new ActionParams { Value = value });
    public static Status SetAmbientStep(int value)
        => Run(ActionKind.SetAmbientStep, Refs.None, new ActionParams { Value = value });
    public static Status SetAmbientRate(int value)
        => Run(ActionKind.SetAmbientRate, Refs.None, new ActionParams { Value = value });
    public static Status RetintRed(int value)
        => Run(ActionKind.RetintRed, Refs.None, new ActionParams { Value = value });
    public static Status RetintGreen(int value)
        => Run(ActionKind.RetintGreen, Refs.None, new ActionParams { Value = value });
    public static Status RetintBlue(int value)
        => Run(ActionKind.RetintBlue, Refs.None, new ActionParams { Value = value });

    public static Status DropZoneFlare(long at)
        => Run(ActionKind.DropZoneFlare, at);
    public static Status LightFlashSmall(long at)
        => Run(ActionKind.LightFlashSmall, at);
    public static Status LightFlashMedium(long at)
        => Run(ActionKind.LightFlashMedium, at);
    public static Status LightFlashLarge(long at)
        => Run(ActionKind.LightFlashLarge, at);
    public static Status ChronoScreenEffect(int duration)
        => Run(ActionKind.ChronoScreenEffect, Refs.None, new ActionParams { Value = duration });

    public static Status PlayAnimAt(long at, int anim)
        => Run(ActionKind.PlayAnimAt, at, new ActionParams { Id = anim });
    public static Status PlayVoxelAnimAt(long at, int id)
        => Run(ActionKind.PlayVoxelAnimAt, at, new ActionParams { Id = id });
    public static Status DetonateWeaponAt(long at, int weapon)
        => Run(ActionKind.DetonateWeaponAt, at, new ActionParams { Id = weapon });
    public static Status CreateParticleSystem(long at, int id)
        => Run(ActionKind.CreateParticleSystem, at, new ActionParams { Id = id });
    public static Status RemoveParticleSystems(long at)
        => Run(ActionKind.RemoveParticleSystems, at);
    public static Status ClearSmudges()
        => Run(ActionKind.ClearSmudges, Refs.None);

    public static Status CenterCamera(long at, int speed)
        => Run(ActionKind.CenterCamera, at, new ActionParams { Value = speed });
    public static Status JumpCamera(long at)
        => Run(ActionKind.JumpCamera, at);
    public static Status HomeCamera()
        => Run(ActionKind.HomeCamera, Refs.None);
    public static Status RadarEvent(long at, int eventType)
        => Run(ActionKind.RadarEvent, at, new ActionParams { Value = eventType });
    public static Status RadarBlackout(long house, int frames)
        => Run(ActionKind.RadarBlackout, house, new ActionParams { Value = frames });

    public static Status PlayMovie(int movie)
        => Run(ActionKind.PlayMovie, Refs.None, new ActionParams { Value = movie });
    public static Status PlayRadarMovie(int movie)
        => Run(ActionKind.PlayRadarMovie, Refs.None, new ActionParams { Value = movie });
    public static Status PlayRadarMovieAndPause(int movie)
        => Run(ActionKind.PlayRadarMovieAndPause, Refs.None, new ActionParams { Value = movie });
    public static Status PlayTheme(string theme)
        => Run(ActionKind.PlayTheme, Refs.None, theme);
    public static Status PlaySpeech(string eva)
        => Run(ActionKind.PlaySpeech, Refs.None, eva);
    public static Status SetEvaVoice(int value)
        => Run(ActionKind.SetEvaVoice, Refs.None, new ActionParams { Value = value });
    public static Status StopSoundsAt(long at)
        => Run(ActionKind.StopSoundsAt, at);

    public static Status ShowText(string label)
        => Run(ActionKind.ShowText, Refs.None, label);
    public static Status FlashCameo(long kind, int frames)
        => Run(ActionKind.FlashCameo, Refs.None, new ActionParams { Id = Types.Id(kind), Value = frames });
    public static Status FlashBuildings(long house, long kind, int frames)
        => Run(ActionKind.FlashBuildings, house, new ActionParams { Id = Types.Id(kind), Value = frames });
    public static Status SetSidebarTab(int tab)
        => Run(ActionKind.SetSidebarTab, Refs.None, new ActionParams { Value = tab });
    public static Status PauseGame(int duration)
        => Run(ActionKind.PauseGame, Refs.None, new ActionParams { Value = duration });
    public static Status LockInput()
        => Run(ActionKind.LockInput, Refs.None);
    public static Status UnlockInput()
        => Run(ActionKind.UnlockInput, Refs.None);
}
