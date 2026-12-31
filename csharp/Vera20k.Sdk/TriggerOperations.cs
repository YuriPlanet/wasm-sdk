namespace Vera20k;

public sealed unsafe partial class Trigger
{
    private TriggerEvent Latest => events[events.Count - 1];
    public static Trigger Every(int interval) => On(EventKind.Timer).Interval(interval);
    public static Trigger OnModuleEvent(int id) => On(EventKind.ModuleEvent).Id(id);
    public static Trigger OnProperty(Prop prop, Op op, long value, int interval) => On(EventKind.PropertyPoll).Poll((int)prop, op, value, interval);
    public static Trigger OnVariable(Var variable, Op op, long value, int interval) => On(EventKind.VariablePoll).Poll(variable.Id, op, value, interval);
    public static Trigger OnHousePower(Op op, long value, int interval) => On(EventKind.HousePowerPoll).Poll(-1, op, value, interval);
    public static Trigger OnModifierCount(int group, Op op, long value, int interval) => On(EventKind.ModifierCountPoll).Poll(group, op, value, interval);
    public static Trigger OnDistance(long cell, Op op, int leptons, int interval) => On(EventKind.DistancePoll).Poll(leptons, op, cell, interval);
    private Trigger Interval(int frames) { Latest.Definition.Interval = frames; return this; }
    private Trigger Poll(int id, Op op, long value, int interval)
    {
        Latest.Definition.Id = id;
        Latest.Definition.Op = op;
        Latest.Definition.Value = value;
        Latest.Definition.Interval = interval;
        return this;
    }
    public Trigger And(EventKind kind) => And(new TriggerEvent(kind));
    public Trigger Id(int id) { Latest.Definition.Id = id; return this; }
    public Trigger Value(long value) { Latest.Definition.Value = value; return this; }
    public Trigger Once() => Repeat(TagRepeat.OneTimeOr);
    public Trigger House(long house) => ForHouse(house);
    public Trigger Difficulty(int mask) { header.Difficulty = mask; return this; }
    public Trigger Disabled() { header.Flags |= 1; return this; }
    public Trigger Where(Prop property, Op op, long value) { Latest.Where(property, op, value); return this; }
    public Trigger WhereOther(Prop property, Op op, long value) { Latest.Where(property, op, value, FilterSubject.Other); return this; }
    public Trigger WhereHouse(Prop property, Op op, long value) { Latest.Where(property, op, value, FilterSubject.House); return this; }
    public Trigger EnqueueWith(int handlerKey, Target target, string text) => Do(ActionKind.Module, target, new ActionParams { Id = handlerKey }, text);
    public Trigger Immediate(TriggerAction action)
    {
        if (action.Text == null) return Do(action.Kind, action.Target, action.Parameters);
        return Do(action.Kind, action.Target, action.Parameters, action.Text);
    }
}

/// <summary>An action definition whose text is retained until trigger creation.</summary>
public sealed partial class TriggerAction
{
    internal ActionKind Kind;
    internal Target Target;
    internal ActionParams Parameters;
    internal string? Text;
    public static TriggerAction Raw(int kind, Target target) => new() { Kind = (ActionKind)kind, Target = target };
    public static TriggerAction Raw(ActionKind kind, Target target) => Raw((int)kind, target);
    public TriggerAction Id(int value) { Parameters.Id = value; return this; }
    public TriggerAction Arg(int value) { Parameters.Arg = value; return this; }
    public TriggerAction Arg2(int value) { Parameters.Arg2 = value; return this; }
    public TriggerAction Value(long value) { Parameters.Value = value; return this; }
    public TriggerAction Value2(long value) { Parameters.Value2 = value; return this; }
    public TriggerAction Cell(long value) { Parameters.Cell = value; return this; }
    public TriggerAction House(long value) { Parameters.House = value; return this; }
    public TriggerAction Other(long value) { Parameters.Other = value; return this; }
    /// <summary>Credits the specified house. Pass <see cref="Refs.None"/> to use the event's house.</summary>
    public static TriggerAction AddMoneyTo(long house, int amount) => Raw(ActionKind.AddMoney, Target.House).Value(amount).House(house);
    public static TriggerAction Heal(Target target, int amount) => Raw(ActionKind.Heal, target).Value(amount);
    /// <summary>Uses the same amount and warhead reference order as <see cref="Actions.Damage"/>.</summary>
    public static TriggerAction DealDamage(Target target, int amount, long warhead)
        => new() { Kind = ActionKind.Damage, Target = target, Parameters = Actions.DamageParameters(amount, warhead) };
    public static TriggerAction SetProperty(Target target, Prop property, long value) => Raw(ActionKind.SetProperty, target).Id((int)property).Value(value);
    public static TriggerAction SetVar(Target target, Var variable, long value) => Raw(ActionKind.SetVar, target).Id(variable.Id).Value(value);
    public static TriggerAction RaiseEvent(Target target, int id, long value, long value2) => Raw(ActionKind.RaiseEvent, target).Id(id).Value(value).Value2(value2);
    public static TriggerAction Module(System.Action<EventRecord> handler, Target target = Target.Subject, string text = "")
    {
        var action = Raw(ActionKind.Module, target).Id(Dispatch.OnEvent(handler));
        action.Text = text;
        return action;
    }
    public static TriggerAction Log(string text)
    {
        var action = Raw(ActionKind.Log, Target.Subject);
        action.Text = text;
        return action;
    }
}
