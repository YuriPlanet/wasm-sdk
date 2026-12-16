using System;
using System.Text;
using Vera20k;

public sealed class Mod : RulesModule
{
    public override void OnRules() => Sim.Log("rules hook");
    public override void OnScenarioStart()
    {
        if (Globals.SeatHouse() == Refs.None && Techno.OnMap(101) && !Techno.OnMap(102))
            Sim.Log("rules properties ok");
    }

    public override void OnMessage(long from, ReadOnlySpan<byte> data)
    {
        // Runtime input prevents constant folding; 8..16 chars use NetWasm's
        // overlapping 128-bit literal reads, including the span overloads.
        string value = Encoding.UTF8.GetString(data);
        int result = 0;
        if (value == "abcdefgh") result |= 1;
        if (value == "abcdefghi") result |= 2;
        if (value == "abcdefghij") result |= 4;
        if (value == "abcdefghijk") result |= 8;
        if (value == "abcdefghijkl") result |= 16;
        if (value == "abcdefghijklm") result |= 32;
        if (value == "abcdefghijklmn") result |= 64;
        if (value == "abcdefghijklmno") result |= 128;
        if (value == "abcdefghijklmnop") result |= 256;
        if (value.StartsWith("abcdefgh", StringComparison.Ordinal)) result |= 512;
        if (value.EndsWith("abcdefgh", StringComparison.Ordinal)) result |= 1024;
        if (string.Equals(value, "abcdefghijklmnop", StringComparison.Ordinal)) result |= 2048;
        if (value.Equals("abcdefghi")) result |= 4096;
        if (value.AsSpan().SequenceEqual("abcdefghij".AsSpan())) result |= 8192;
        if (value.AsSpan().StartsWith("abcdefghijk".AsSpan(), StringComparison.Ordinal)) result |= 16384;
        if (value.AsSpan().EndsWith("abcdefghijkl".AsSpan(), StringComparison.Ordinal)) result |= 32768;
        if (value.AsSpan().Equals("abcdefghijklm".AsSpan(), StringComparison.Ordinal)) result |= 65536;
        if (value != "abcdefghijklmn") result |= 131072;
        if ("abcdefghijklmno" == value) result |= 262144;
        Sim.Log(result.ToString());
    }
}
