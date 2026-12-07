using System;
using System.Text;
namespace Vera20k;

public static unsafe partial class Sim
{
    public static Status VarSet(long scope, int id, long value)
        => id < 0 ? Check((int)Status.NotFound) : Check(SimImports.VarSet(scope, id, value));

    public static long Modify(long reference, Prop property, ModifierOp op, long value, int frames, long source = 0, int group = 0)
    {
        long handle = 0;
        Check(SimImports.Modify(reference, (int)property, (int)op, value, frames, source, group, (int)&handle));
        return handle;
    }

    public static Status Unmodify(long modifier) => Check(SimImports.Unmodify(modifier));
    public static Status TriggerBind(long trigger, long reference) => Check(SimImports.TriggerBind(trigger, reference));
    public static Status TriggerUnbind(long trigger, long reference) => Check(SimImports.TriggerUnbind(trigger, reference));
    public static Status TriggerRemove(long trigger) => Check(SimImports.TriggerRemove(trigger));

    public static long Action(ActionKind kind, long target, ActionParams parameters = default)
    {
        long result = 0;
        Check(SimImports.Action((int)kind, target, (int)&parameters, ActionParams.ByteSize, (int)&result));
        return result;
    }

    /// <summary>Pins the UTF-8 text for the duration of the host call.</summary>
    public static long Action(ActionKind kind, long target, ActionParams parameters, string text)
    {
        byte[] textBytes = Encoding.UTF8.GetBytes(text);
        fixed (byte* textPointer = textBytes)
        {
            parameters.Text = (int)textPointer;
            parameters.TextLength = textBytes.Length;
            return Action(kind, target, parameters);
        }
    }

    public static Status AddMoney(long house, int amount)
    {
        Action(ActionKind.AddMoney, house, new ActionParams { Value = amount });
        return LastStatus;
    }

    public static Status Heal(long target, int amount)
    {
        Action(ActionKind.Heal, target, new ActionParams { Value = amount });
        return LastStatus;
    }

    public static Status Damage(long target, int warhead, int amount)
    {
        Action(ActionKind.Damage, target, new ActionParams { Id = warhead, Value = amount });
        return LastStatus;
    }

    public static string RulesGet(string section, string key)
    {
        byte[] sectionBytes = Encoding.UTF8.GetBytes(section);
        byte[] keyBytes = Encoding.UTF8.GetBytes(key);
        byte[] output = new byte[1024];
        int length = 0;
        fixed (byte* sectionPtr = sectionBytes)
        fixed (byte* keyPtr = keyBytes)
        {
            fixed (byte* outputPtr = output) Check(SimImports.RulesGet((int)sectionPtr, sectionBytes.Length, (int)keyPtr, keyBytes.Length, (int)outputPtr, output.Length, (int)&length));
            if (LastStatus == Status.Ok && length > output.Length)
            {
                output = new byte[length];
                fixed (byte* outputPtr = output) Check(SimImports.RulesGet((int)sectionPtr, sectionBytes.Length, (int)keyPtr, keyBytes.Length, (int)outputPtr, output.Length, (int)&length));
            }
        }
        return LastStatus == Status.Ok && length >= 0 && length <= output.Length ? Encoding.UTF8.GetString(output, 0, length) : "";
    }

    public static Status RulesSet(string section, string key, string value)
    {
        byte[] s = Encoding.UTF8.GetBytes(section);
        byte[] k = Encoding.UTF8.GetBytes(key);
        byte[] v = Encoding.UTF8.GetBytes(value);
        fixed (byte* sp = s)
        fixed (byte* kp = k)
        fixed (byte* vp = v) return Check(SimImports.RulesSet((int)sp, s.Length, (int)kp, k.Length, (int)vp, v.Length));
    }

    public static Status SendNotify(long to, int id, byte[] data)
        => SendNotify(to, id, (ReadOnlySpan<byte>)data);

    public static Status SendNotify(long to, int id, ReadOnlySpan<byte> data)
    {
        fixed (byte* pointer = data)
            return Check(SimImports.SendNotify(to, id, (int)pointer, data.Length));
    }

    public static int IniRegister(int kind, int section, string name, int handlerKey = 0)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(name);
        int id = -1;
        fixed (byte* pointer = bytes) Check(SimImports.IniRegister(kind, section, (int)pointer, bytes.Length, handlerKey, (int)&id));
        return LastStatus == Status.Ok ? id : -1;
    }

    public static Status Order(long house, Order order)
    {
        byte[] bytes = order.Encode();
        if (bytes.Length == 0) return Check((int)Status.Refused);
        fixed (byte* pointer = bytes) return Check(SimImports.Order(house, (int)pointer, bytes.Length));
    }
}

/// <summary>A declared or stock variable. Scope is zero, a house reference, or an object reference.</summary>
public sealed class Variable
{
    public readonly string Name;
    private int id;
    public Variable(string name) { Name = name; id = -1; }
    public Variable(int stockId) { Name = ""; id = stockId; }
    public static Variable Local(int number) => new(number);
    public static Variable Global(int number) => new(100 + number);
    public int Id { get { if (id < 0 && Name.Length > 0) id = Sim.Lookup(NameKind.Variable, Name); return id; } }
    public long Get(long scope = 0) => Sim.VarGet(scope, Id);
    public Status Set(long value, long scope = 0) => Sim.VarSet(scope, Id, value);
}
