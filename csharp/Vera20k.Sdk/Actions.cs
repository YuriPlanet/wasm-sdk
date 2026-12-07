using System;
using System.Collections.Generic;
namespace Vera20k;

/// <summary>Typed simulation actions. Text and binary parameters are owned by the SDK.</summary>
public static class Actions
{
    public static Status RunText(int kind, long target, string text)
    {
        Sim.Action((ActionKind)kind, target, default, text);
        return Sim.LastStatus;
    }

    public static Status LaunchSuperWeapon(long house, long kind, long at)
    {
        ActionParams p = default;
        p.Id = Types.Id(kind);
        p.Cell = at;
        Sim.Action((ActionKind)ActionKind.LaunchSuperWeapon, house, p);
        return Sim.LastStatus;
    }

    public static Status Remove(long target)
    {
        Sim.Action((ActionKind)ActionKind.Remove, target, default);
        return Sim.LastStatus;
    }

    public static Status Kill(long target, long source)
    {
        ActionParams p = default;
        p.Other = source;
        Sim.Action((ActionKind)ActionKind.Kill, target, p);
        return Sim.LastStatus;
    }

    public static Status Damage(long target, int amount, long warhead, long source = Refs.None)
    {
        ActionParams p = default;
        p.Id = Types.Id(warhead);
        p.Value = (long)amount;
        p.Other = source;
        Sim.Action((ActionKind)ActionKind.Damage, target, p);
        return Sim.LastStatus;
    }

    public static long CreateObject(long at, long kind, long house)
    {
        ActionParams p = default;
        p.Id = Types.Id(kind);
        p.Arg = 255;
        p.House = house;
        return Sim.Action((ActionKind)ActionKind.CreateObject, at, p);
    }

    public static Status ClearTarget(long target)
    {
        Sim.Action((ActionKind)ActionKind.ClearTarget, target, default);
        return Sim.LastStatus;
    }

    public static Status AddMoney(long house, int amount)
    {
        ActionParams p = default;
        p.Value = (long)amount;
        Sim.Action((ActionKind)ActionKind.AddMoney, house, p);
        return Sim.LastStatus;
    }

    public static Status SetOwner(long target, long house)
    {
        ActionParams p = default;
        p.House = house;
        Sim.Action((ActionKind)ActionKind.SetOwner, target, p);
        return Sim.LastStatus;
    }

    public static Status DetonateWarhead(long at, long warhead, int damage)
    {
        ActionParams p = default;
        p.Id = Types.Id(warhead);
        p.Value = (long)damage;
        Sim.Action((ActionKind)ActionKind.DetonateWarhead, at, p);
        return Sim.LastStatus;
    }

    public static Status EndFor(long house, Outcome outcome)
    {
        ActionParams p = default;
        p.Arg = (int)outcome;
        Sim.Action((ActionKind)ActionKind.EndFor, house, p);
        return Sim.LastStatus;
    }

    public static Status Log(string line)
    {
        Sim.Action((ActionKind)ActionKind.Log, 0, default, line);
        return Sim.LastStatus;
    }

    public static Status SpawnAnim(long at, int anim)
    {
        ActionParams p = default;
        p.Id = anim;
        Sim.Action((ActionKind)ActionKind.SpawnAnim, at, p);
        return Sim.LastStatus;
    }

    public static Status Heal(long target, int amount)
    {
        ActionParams p = default;
        p.Value = (long)amount;
        Sim.Action((ActionKind)ActionKind.Heal, target, p);
        return Sim.LastStatus;
    }

    public static Status SetMission(long target, Mission mission, long at = 0)
    {
        ActionParams p = default;
        p.Arg = (int)mission;
        p.Cell = at;
        Sim.Action((ActionKind)ActionKind.SetMission, target, p);
        return Sim.LastStatus;
    }

    public static Status SetMissionOn(long target, Mission mission, long on)
    {
        ActionParams p = default;
        p.Arg = (int)mission;
        p.Other = on;
        Sim.Action((ActionKind)ActionKind.SetMission, target, p);
        return Sim.LastStatus;
    }

    public static Status Teleport(long target, long to, Blocked blocked)
    {
        ActionParams p = default;
        p.Arg = (int)blocked;
        p.Cell = to;
        Sim.Action((ActionKind)ActionKind.Teleport, target, p);
        return Sim.LastStatus;
    }

    public static Status ClearDisguise(long target)
    {
        Sim.Action((ActionKind)ActionKind.ClearDisguise, target, default);
        return Sim.LastStatus;
    }

    public static Status ClearMindControl(long target)
    {
        Sim.Action((ActionKind)ActionKind.ClearMindControl, target, default);
        return Sim.LastStatus;
    }

    public static Status AddExperience(long target, int points)
    {
        ActionParams p = default;
        p.Value = (long)points;
        Sim.Action((ActionKind)ActionKind.AddExperience, target, p);
        return Sim.LastStatus;
    }

    public static Status AddAmmo(long target, int amount)
    {
        ActionParams p = default;
        p.Value = (long)amount;
        Sim.Action((ActionKind)ActionKind.AddAmmo, target, p);
        return Sim.LastStatus;
    }

    public static Status SetProperty(long target, Prop prop, long value)
    {
        ActionParams p = default;
        p.Id = (int)prop;
        p.Value = value;
        Sim.Action((ActionKind)ActionKind.SetProperty, target, p);
        return Sim.LastStatus;
    }

    public static long Modify(long target, Prop prop, ModifierOp op, long value, int frames, int group)
    {
        ActionParams p = default;
        p.Id = (int)prop;
        p.Arg = (int)op;
        p.Arg2 = group;
        p.Value = value;
        p.Value2 = (long)frames;
        return Sim.Action((ActionKind)ActionKind.Modify, target, p);
    }

    public static Status RemoveModifiers(long target, int group, Prop prop = (Prop)(-1))
    {
        ActionParams p = default;
        p.Id = (int)prop;
        p.Arg2 = group;
        Sim.Action((ActionKind)ActionKind.RemoveModifiers, target, p);
        return Sim.LastStatus;
    }

    public static Status DetonateWeapon(long at, long weapon, long source)
    {
        ActionParams p = default;
        p.Id = Types.Id(weapon);
        p.Other = source;
        Sim.Action((ActionKind)ActionKind.DetonateWeapon, at, p);
        return Sim.LastStatus;
    }

    public static Status SetScore(long house, int score)
    {
        ActionParams p = default;
        p.Value = (long)score;
        Sim.Action((ActionKind)ActionKind.SetScore, house, p);
        return Sim.LastStatus;
    }

    public static Status AddScore(long house, int score)
    {
        ActionParams p = default;
        p.Value = (long)score;
        Sim.Action((ActionKind)ActionKind.AddScore, house, p);
        return Sim.LastStatus;
    }

    public static Status Convert(long target, long kind, int frames = 0)
    {
        ActionParams p = default;
        p.Id = Types.Id(kind);
        p.Value2 = (long)frames;
        Sim.Action((ActionKind)ActionKind.Convert, target, p);
        return Sim.LastStatus;
    }

    public static Status Push(long target, long toward, int distance, int frames)
    {
        ActionParams p = default;
        p.Cell = toward;
        p.Value = (long)distance;
        p.Value2 = (long)frames;
        Sim.Action((ActionKind)ActionKind.Push, target, p);
        return Sim.LastStatus;
    }

    public static Status SetFacing(long target, int facing)
    {
        ActionParams p = default;
        p.Value = (long)(facing & 0xff);
        Sim.Action((ActionKind)ActionKind.SetFacing, target, p);
        return Sim.LastStatus;
    }

    public static Status FireWeapon(long shooter, int slot, long at = Refs.None, long cell = 0)
    {
        ActionParams p = default;
        p.Id = -1;
        p.Value = (long)slot;
        p.Other = at;
        p.Cell = cell;
        Sim.Action((ActionKind)ActionKind.FireWeapon, shooter, p);
        return Sim.LastStatus;
    }

    public static Status AttachAnim(long target, int anim, long frames = 0)
    {
        ActionParams p = default;
        p.Id = anim;
        p.Value2 = frames;
        Sim.Action((ActionKind)ActionKind.AttachAnim, target, p);
        return Sim.LastStatus;
    }

    public static Status DetachAnim(long target, int anim = -1)
    {
        ActionParams p = default;
        p.Id = anim;
        Sim.Action((ActionKind)ActionKind.DetachAnim, target, p);
        return Sim.LastStatus;
    }

    public static Status AllowType(long house, long kind, bool allow)
    {
        ActionParams p = default;
        p.Id = Types.Id(kind);
        p.Value = allow ? 1 : 0;
        Sim.Action((ActionKind)ActionKind.AllowType, house, p);
        return Sim.LastStatus;
    }

    public static Status AddPassenger(long transport, long passenger)
    {
        ActionParams p = default;
        p.Other = passenger;
        Sim.Action((ActionKind)ActionKind.AddPassenger, transport, p);
        return Sim.LastStatus;
    }

    public static Status RaiseEvent(int @event, long target, long other, long value, long value2, long house = Refs.None)
    {
        ActionParams p = default;
        p.Id = @event;
        p.Other = other;
        p.Value = value;
        p.Value2 = value2;
        p.House = house;
        Sim.Action((ActionKind)ActionKind.RaiseEvent, target, p);
        return Sim.LastStatus;
    }

    public static Status DeclareWinner(string country)
    {
        return RunText(1, 0, country);
    }

    public static Status DeclareLoser(string country)
    {
        return RunText(2, 0, country);
    }

    public static Status ShowText(string label)
    {
        return RunText(11, 0, label);
    }

    public static Status DestroyTrigger(string id)
    {
        return RunText(12, 0, id);
    }

    public static Status PlayTheme(string theme)
    {
        return RunText(20, 0, theme);
    }

    public static Status PlaySpeech(string eva)
    {
        return RunText(21, 0, eva);
    }

    public static Status ForceTrigger(string id)
    {
        return RunText(22, 0, id);
    }

    public static Status EnableTrigger(string id)
    {
        return RunText(53, 0, id);
    }

    public static Status DisableTrigger(string id)
    {
        return RunText(54, 0, id);
    }

    public static Status DestroyTag(string id)
    {
        return RunText(70, 0, id);
    }

    public static Status TimerText(string label)
    {
        return RunText(103, 0, label);
    }

    public static Status Bare(int kind)
    {
        Sim.Action((ActionKind)kind, 0, default);
        return Sim.LastStatus;
    }

    public static Status RevealAll()
    {
        return Bare(16);
    }

    public static Status TimerStart()
    {
        return Bare(23);
    }

    public static Status TimerStop()
    {
        return Bare(24);
    }

    public static Status GrowShroud()
    {
        return Bare(31);
    }

    public static Status IonStormStop()
    {
        return Bare(45);
    }

    public static Status LockInput()
    {
        return Bare(46);
    }

    public static Status UnlockInput()
    {
        return Bare(47);
    }

    public static Status AnnounceWin()
    {
        return Bare(67);
    }

    public static Status AnnounceLose()
    {
        return Bare(68);
    }

    public static Status EndScenario()
    {
        return Bare(69);
    }

    public static Status ToggleTrainCargo()
    {
        return Bare(97);
    }

    public static Status ClearSmudges()
    {
        return Bare(118);
    }

    public static Status HomeCamera()
    {
        return Bare(145);
    }

    public static Status Valued(int kind, long target, long value)
    {
        ActionParams p = default;
        p.Value = value;
        Sim.Action((ActionKind)kind, target, p);
        return Sim.LastStatus;
    }

    public static Status PlayMovie(int movie)
    {
        return Valued(10, 0, movie);
    }

    public static Status TimerExtend(int seconds)
    {
        return Valued(25, 0, seconds);
    }

    public static Status TimerShorten(int seconds)
    {
        return Valued(26, 0, seconds);
    }

    public static Status TimerSet(int seconds)
    {
        return Valued(27, 0, seconds);
    }

    public static Status SetGlobal(int n)
    {
        return Valued(28, 0, n);
    }

    public static Status ClearGlobal(int n)
    {
        return Valued(29, 0, n);
    }

    public static Status IonStormStart(int duration)
    {
        return Valued(44, 0, duration);
    }

    public static Status SetLocal(int n)
    {
        return Valued(56, 0, n);
    }

    public static Status ClearLocal(int n)
    {
        return Valued(57, 0, n);
    }

    public static Status SetAmbientLight(int value)
    {
        return Valued(73, 0, value);
    }

    public static Status WakeGroup(int group)
    {
        return Valued(84, 0, group);
    }

    public static Status PlayRadarMovie(int movie)
    {
        return Valued(100, 0, movie);
    }

    public static Status PauseGame(int duration)
    {
        return Valued(110, 0, duration);
    }

    public static Status SetSidebarTab(int tab)
    {
        return Valued(114, 0, tab);
    }

    public static Status ChronoScreenEffect(int duration)
    {
        return Valued(127, 0, duration);
    }

    public static Status Teamed(int kind, long target, long team)
    {
        ActionParams p = default;
        p.Id = Types.Id(team);
        Sim.Action((ActionKind)kind, target, p);
        return Sim.LastStatus;
    }

    public static Status CreateTeam(long team)
    {
        return Teamed(4, 0, team);
    }

    public static Status DestroyTeams(long team)
    {
        return Teamed(5, 0, team);
    }

    public static Status Reinforce(long team)
    {
        return Teamed(7, 0, team);
    }

    public static Status ReinforceAt(long team, long at)
    {
        return Teamed(80, at, team);
    }

    public static Status ReinforceByChrono(long team, long at)
    {
        return Teamed(107, at, team);
    }

    public static Status DropZoneFlare(long at)
    {
        Sim.Action((ActionKind)8, at, default);
        return Sim.LastStatus;
    }

    public static Status RevealAround(long at)
    {
        Sim.Action((ActionKind)17, at, default);
        return Sim.LastStatus;
    }

    public static Status RevealZone(long at)
    {
        Sim.Action((ActionKind)18, at, default);
        return Sim.LastStatus;
    }

    public static Status LightningStrike(long at)
    {
        Sim.Action((ActionKind)90, at, default);
        return Sim.LastStatus;
    }

    public static Status IonCannonStrike(long at)
    {
        Sim.Action((ActionKind)94, at, default);
        return Sim.LastStatus;
    }

    public static Status NukeStrike(long at)
    {
        Sim.Action((ActionKind)95, at, default);
        return Sim.LastStatus;
    }

    public static Status ChemStrike(long at)
    {
        Sim.Action((ActionKind)96, at, default);
        return Sim.LastStatus;
    }

    public static Status ReshroudAt(long at)
    {
        Sim.Action((ActionKind)101, at, default);
        return Sim.LastStatus;
    }

    public static Status IronCurtainAt(long at)
    {
        Sim.Action((ActionKind)109, at, default);
        return Sim.LastStatus;
    }

    public static Status JumpCamera(long at)
    {
        Sim.Action((ActionKind)112, at, default);
        return Sim.LastStatus;
    }

    public static Status PlayAnimAt(long at, int anim)
    {
        ActionParams p = default;
        p.Id = anim;
        Sim.Action((ActionKind)41, at, p);
        return Sim.LastStatus;
    }

    public static Status DetonateWeaponAt(long at, int weapon)
    {
        ActionParams p = default;
        p.Id = weapon;
        Sim.Action((ActionKind)42, at, p);
        return Sim.LastStatus;
    }

    public static Status CenterCamera(long at, int speed)
    {
        return Valued(48, at, speed);
    }

    public static Status MeteorShower(long at, int intensity)
    {
        return Valued(58, at, intensity);
    }

    public static Status CreateCrate(long at, int kind)
    {
        return Valued(108, at, kind);
    }

    public static Status LightningStormStrike(long at, long house)
    {
        ActionParams p = default;
        p.House = house;
        Sim.Action((ActionKind)102, at, p);
        return Sim.LastStatus;
    }

    public static Status CreateBuildingAt(long at, long kind, long house)
    {
        ActionParams p = default;
        p.Id = Types.Id(kind);
        p.House = house;
        Sim.Action((ActionKind)125, at, p);
        return Sim.LastStatus;
    }

    public static Status SetTechLevel(long kind, int level)
    {
        ActionParams p = default;
        p.Id = Types.Id(kind);
        p.Value = (long)level;
        Sim.Action((ActionKind)106, 0, p);
        return Sim.LastStatus;
    }

    public static Status FlashCameo(long kind, int frames)
    {
        ActionParams p = default;
        p.Id = Types.Id(kind);
        p.Value = (long)frames;
        Sim.Action((ActionKind)115, 0, p);
        return Sim.LastStatus;
    }

    public static Status AutoBaseBuilding(long house, bool on)
    {
        return Valued(30, house, on ? 1 : 0);
    }

    public static Status Reshroud(long house)
    {
        Sim.Action((ActionKind)51, house, default);
        return Sim.LastStatus;
    }

    public static Status WakeSleepers(long house)
    {
        Sim.Action((ActionKind)82, house, default);
        return Sim.LastStatus;
    }

    public static Status WakeHarmless(long house)
    {
        Sim.Action((ActionKind)83, house, default);
        return Sim.LastStatus;
    }

    public static Status RadarBlackout(long house, int frames)
    {
        return Valued(139, house, frames);
    }

    public static Status OneTimeSuperWeapon(long house, long kind)
    {
        return Teamed(33, house, kind);
    }

    public static Status RepeatingSuperWeapon(long house, long kind)
    {
        return Teamed(34, house, kind);
    }

    public static Status SuperWeaponSetCharge(long house, long kind, int percent)
    {
        ActionParams p = default;
        p.Id = Types.Id(kind);
        p.Value = (long)percent;
        Sim.Action((ActionKind)129, house, p);
        return Sim.LastStatus;
    }

    public static Status SuperWeaponReset(long house, long kind)
    {
        return Teamed(134, house, kind);
    }

    public static Status TeleportAll(long house, long to)
    {
        ActionParams p = default;
        p.Cell = to;
        Sim.Action((ActionKind)128, house, p);
        return Sim.LastStatus;
    }

    public static Status SetAlternateBase(long house, long at)
    {
        ActionParams p = default;
        p.Cell = at;
        Sim.Action((ActionKind)137, house, p);
        return Sim.LastStatus;
    }

    public static Status ClearAlternateBase(long house)
    {
        Sim.Action((ActionKind)138, house, default);
        return Sim.LastStatus;
    }

    public static Status FlashBuildings(long house, long kind, int frames)
    {
        ActionParams p = default;
        p.Id = Types.Id(kind);
        p.Value = (long)frames;
        Sim.Action((ActionKind)131, house, p);
        return Sim.LastStatus;
    }

    public static Status ChangeHouse(long target, long house)
    {
        ActionParams p = default;
        p.House = house;
        Sim.Action((ActionKind)14, target, p);
        return Sim.LastStatus;
    }

    public static Status DestroyObject(long target)
    {
        Sim.Action((ActionKind)32, target, default);
        return Sim.LastStatus;
    }

    public static Status SellBuilding(long target)
    {
        Sim.Action((ActionKind)60, target, default);
        return Sim.LastStatus;
    }

    public static Status TurnOffBuilding(long target)
    {
        Sim.Action((ActionKind)61, target, default);
        return Sim.LastStatus;
    }

    public static Status TurnOnBuilding(long target)
    {
        Sim.Action((ActionKind)62, target, default);
        return Sim.LastStatus;
    }

}
