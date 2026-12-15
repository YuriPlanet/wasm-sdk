using System;
using System.Collections.Generic;
namespace Vera20k;

/// <summary>INI registration and deterministic ASCII parsing.</summary>
public static class Ini
{
    public static Status Key(string name, IniSection section, Action<EventRecord> handler)
    {
        Sim.IniRegister((int)IniKind.Key, (int)section, name, Dispatch.OnEvent(handler));
        return Sim.LastStatus;
    }
    public static Status Registry(string name, Action<EventRecord> handler)
    {
        Sim.IniRegister((int)IniKind.Registry, 0, name, Dispatch.OnEvent(handler));
        return Sim.LastStatus;
    }
    public static int Event(string name, EventScope scope) => Sim.IniRegister((int)IniKind.Event, (int)scope, name, -1);
    private static string Trim(string value) => value.Trim(' ', '\t', '\n', '\f', '\r');
    public static List<string> Split(string value)
    {
        var parts = new List<string>(value.Split(','));
        for (int i = 0; i < parts.Count; i++) parts[i] = Trim(parts[i]);
        return parts;
    }
    public static string StripComment(string value)
    {
        int comment = value.IndexOf(';');
        return Trim(comment < 0 ? value : value.Substring(0, comment));
    }
    public static long Int(string text, long otherwise = 0)
    {
        string value = Trim(text);
        int index = 0;
        bool negative = false;
        if (value.Length > 0 && (value[0] == '-' || value[0] == '+'))
        {
            negative = value[0] == '-';
            index = 1;
        }
        if (index == value.Length) return Bad(otherwise);
        long result = 0;
        for (; index < value.Length; index++)
        {
            int digit = value[index] - '0';
            if (digit < 0 || digit > 9 || result < (long.MinValue + digit) / 10) return Bad(otherwise);
            result = result * 10 - digit;
        }
        if (!negative)
        {
            if (result == long.MinValue) return Bad(otherwise);
            result = -result;
        }
        Sim.Check((int)Status.Ok);
        return result;
    }
    public static bool YesNo(string text, bool otherwise = false)
    {
        string value = Trim(text);
        if (value.Length > 0)
        {
            char c = value[0];
            if (c == 'y' || c == 'Y' || c == 't' || c == 'T' || c == '1') { Sim.Check(0); return true; }
            if (c == 'n' || c == 'N' || c == 'f' || c == 'F' || c == '0') { Sim.Check(0); return false; }
        }
        Sim.Check((int)Status.NotFound);
        return otherwise;
    }
    public static int Ints(string text, Span<long> output, long otherwise = 0)
    {
        List<string> parts = Split(text);
        int mask = 0;
        for (int i = 0; i < output.Length; i++)
        {
            if (i >= parts.Count) { output[i] = otherwise; continue; }
            output[i] = Int(parts[i], otherwise);
            if (Sim.LastStatus == Status.Ok && i < 32) mask |= 1 << i;
        }
        return mask;
    }
    private static long Bad(long otherwise) { Sim.Check((int)Status.NotFound); return otherwise; }
}
