using System;
using System.Collections.Generic;
using System.Text;
namespace Vera20k;

public sealed class TriggerEvent
{
    public EventDef Definition;
    public readonly List<Clause> Clauses = new();
    public TriggerEvent(EventKind kind, int id = -1, long value = 0, Op op = Op.Eq, int interval = 0)
    {
        Definition = new EventDef { Kind = kind, Id = id, Value = value, Op = op, Interval = interval };
    }
    public TriggerEvent Where(Prop property, Op op, long value, FilterSubject subject = FilterSubject.Subject)
    {
        Clauses.Add(new Clause { Subject = (byte)subject, Prop = (int)property, Op = (byte)op, Value = value });
        return this;
    }
}

public sealed unsafe partial class Trigger
{
    private TriggerHeader header = new() { Repeat = TagRepeat.Repeating, Difficulty = 7, DecideKey = -1 };
    private readonly List<TriggerEvent> events = new();
    private readonly List<(ActionDef Definition, string? Text)> actions = new();
    private readonly List<long> bindings = new();

    public static Trigger On(EventKind kind) => new Trigger().And(new TriggerEvent(kind));
    public Trigger And(TriggerEvent definition) { events.Add(definition); return this; }
    public Trigger Bind(long reference) { bindings.Add(reference); return this; }
    public Trigger ForHouse(long house) { header.House = house; return this; }
    public Trigger Repeat(TagRepeat mode) { header.Repeat = mode; return this; }
    public Trigger Repeat(int mode) => Repeat((TagRepeat)mode);
    public Trigger Flags(int flags) { header.Flags = flags; return this; }
    public Trigger Do(ActionKind kind, Target target, ActionParams parameters = default)
    {
        actions.Add((new ActionDef { Kind = kind, Target = (int)target, Params = parameters }, null));
        return this;
    }
    public Trigger Do(ActionKind kind, Target target, ActionParams parameters, string text)
    {
        actions.Add((new ActionDef { Kind = kind, Target = (int)target, Params = parameters }, text));
        return this;
    }

    public Trigger Enqueue(int handlerKey, Target target = Target.Subject) => Do(ActionKind.Module, target, new ActionParams { Id = handlerKey });
    public Trigger Decide(int handlerKey) { header.DecideKey = handlerKey; return this; }

    private static long Refuse()
    {
        Sim.Check((int)Status.Refused);
        return 0;
    }

    public long Create()
    {
        // Invalid counts or oversized UTF-8 operands fault the instance in the engine.
        if (events.Count is < 1 or > 16 || actions.Count > 32 || (actions.Count == 0 && header.DecideKey == -1))
            return Refuse();
        header.EventCount = events.Count;
        header.ActionCount = actions.Count;
        int size = TriggerHeader.ByteSize + actions.Count * ActionDef.ByteSize;
        foreach (var entry in events)
        {
            if (entry.Clauses.Count > 16) return Refuse();
            size += EventDef.ByteSize + entry.Clauses.Count * Clause.ByteSize;
        }
        int textSize = 0;
        foreach (var action in actions)
        {
            if (action.Text == null) continue;
            int length = Encoding.UTF8.GetByteCount(action.Text);
            if (length > 1024) return Refuse();
            textSize += length;
        }
        Span<byte> textBytes = textSize <= 1024 ? stackalloc byte[textSize] : GC.AllocateUninitializedArray<byte>(textSize);
        Span<byte> bytes = size <= 1024 ? stackalloc byte[size] : GC.AllocateUninitializedArray<byte>(size);
        long trigger = 0;
        fixed (byte* pointer = bytes)
        fixed (byte* textPointer = textBytes)
        {
            *(TriggerHeader*)pointer = header;
            int offset = TriggerHeader.ByteSize;
            for (int i = 0; i < events.Count; i++)
            {
                TriggerEvent entry = events[i];
                EventDef definition = entry.Definition;
                definition.ClauseCount = entry.Clauses.Count;
                *(EventDef*)(pointer + offset) = definition;
                offset += EventDef.ByteSize;
                for (int j = 0; j < entry.Clauses.Count; j++)
                {
                    *(Clause*)(pointer + offset) = entry.Clauses[j];
                    offset += Clause.ByteSize;
                }
            }
            int textOffset = 0;
            for (int i = 0; i < actions.Count; i++)
            {
                ActionDef definition = actions[i].Definition;
                string? text = actions[i].Text;
                if (text != null)
                {
                    int length = Encoding.UTF8.GetBytes(text, textBytes[textOffset..]);
                    definition.Params.Text = length == 0 ? 0 : (int)(textPointer + textOffset);
                    definition.Params.TextLength = length;
                    textOffset += length;
                }
                *(ActionDef*)(pointer + offset) = definition;
                offset += ActionDef.ByteSize;
            }
            Sim.Check(SimImports.TriggerCreate((int)pointer, bytes.Length, (int)&trigger));
        }
        if (Sim.LastStatus != Status.Ok) return 0;
        for (int i = 0; i < bindings.Count; i++)
        {
            if (Sim.TriggerBind(trigger, bindings[i]) != Status.Ok)
            {
                Status failed = Sim.LastStatus;
                Sim.TriggerRemove(trigger);
                Sim.Check((int)failed);
                return 0;
            }
        }
        return trigger;
    }
}
