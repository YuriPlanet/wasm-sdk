using System;
using System.Text;
namespace Vera20k;

/// <summary>Player-local API with host visibility checks.</summary>
public static unsafe partial class Client
{
    public static Status LastStatus { get; private set; }

    public static Status Check(int status)
    {
        LastStatus = status >= 0 && status <= 4 ? (Status)status : Status.Unsupported;
        return LastStatus;
    }

    public static int Frame() => ClientImports.ClientFrame();

    /// <summary>Operations left after this query. OnEvents and OnRender share the frame budget.</summary>
    public static int BudgetLeft() => ClientImports.ClientBudgetLeft();

    public static int Random(int low, int high)
    {
        int value = 0;
        Check(ClientImports.ClientRandom(low, high, (int)&value));
        return value;
    }

    public static void Log(string line)
    {
        int byteCount = Encoding.UTF8.GetByteCount(line);
        Span<byte> bytes = byteCount <= 1024 ? stackalloc byte[byteCount] : GC.AllocateUninitializedArray<byte>(byteCount);
        Encoding.UTF8.GetBytes(line, bytes);
        fixed (byte* pointer = bytes) ClientImports.ClientLog((int)pointer, bytes.Length);
    }

    public static bool HasKind(int table, int id) => ClientImports.ClientHasKind(table, id) != 0;
    public static bool HasKind(Table table, int id) => HasKind((int)table, id);

    public static int Lookup(NameKind kind, string name)
    {
        int id = -1;
        int byteCount = Encoding.UTF8.GetByteCount(name);
        Span<byte> bytes = byteCount <= 1024 ? stackalloc byte[byteCount] : GC.AllocateUninitializedArray<byte>(byteCount);
        Encoding.UTF8.GetBytes(name, bytes);
        fixed (byte* pointer = bytes) Check(ClientImports.ClientLookup((int)kind, (int)pointer, bytes.Length, (int)&id));
        return LastStatus == Status.Ok ? id : -1;
    }

    public static string NameOf(NameKind kind, int id)
    {
        int length = 0;
        Span<byte> bytes = stackalloc byte[1024];
        fixed (byte* pointer = bytes) Check(ClientImports.ClientNameOf((int)kind, id, (int)pointer, bytes.Length, (int)&length));
        if (LastStatus != Status.Ok) return "";
        if (length > bytes.Length)
        {
            bytes = GC.AllocateUninitializedArray<byte>(length);
            fixed (byte* pointer = bytes) Check(ClientImports.ClientNameOf((int)kind, id, (int)pointer, bytes.Length, (int)&length));
        }
        return LastStatus == Status.Ok && length >= 0 && length <= bytes.Length ? Encoding.UTF8.GetString(bytes[..length]) : "";
    }

    public static string Text(int id) => id == 0 ? "" : NameOf(NameKind.String, id);

    /// <summary>
    /// Reads a visible value from the match's merged rules after OnInit.
    /// An empty string with LastStatus == Status.Ok is a present, empty value.
    /// Other empty results report NotFound, Refused or Unsupported through LastStatus.
    /// </summary>
    public static string RulesGet(string section, string key)
    {
        byte[] sectionBytes = Encoding.UTF8.GetBytes(section);
        byte[] keyBytes = Encoding.UTF8.GetBytes(key);
        Span<byte> output = stackalloc byte[1024];
        int length = -1;
        fixed (byte* sectionPtr = sectionBytes)
        fixed (byte* keyPtr = keyBytes)
        {
            fixed (byte* ptr = output)
                Check(ClientImports.ClientRulesGet((int)sectionPtr, sectionBytes.Length, (int)keyPtr, keyBytes.Length,
                    (int)ptr, output.Length, (int)&length));
            if (LastStatus != Status.Ok) return "";
            // A short buffer receives only the required UTF-8 byte count.
            if (length > output.Length)
            {
                output = GC.AllocateUninitializedArray<byte>(length);
                fixed (byte* ptr = output)
                    Check(ClientImports.ClientRulesGet((int)sectionPtr, sectionBytes.Length, (int)keyPtr, keyBytes.Length,
                        (int)ptr, output.Length, (int)&length));
            }
        }
        return LastStatus == Status.Ok && length >= 0 && length <= output.Length ? Encoding.UTF8.GetString(output[..length]) : "";
    }

    /// <summary>Own object only. Returns the weapon index or -1 when unarmed.</summary>
    public static int ActiveWeapon(long unit) => (int)Get(unit, Prop.ActiveWeapon);
    public static long OccupiedReach(long building) => Get(building, Prop.OccupiedReach);

    public static long Get(long reference, Prop property)
    {
        long value = 0;
        Check(ClientImports.ClientGet(reference, (int)property, (int)&value));
        return value;
    }

    /// <summary>Reads whether an object is on the map, subject to the viewer's visibility.</summary>
    public static bool OnMap(long reference) => Get(reference, Prop.OnMap) != 0;

    /// <summary>Whether a visible object stands on a high bridge deck. Check LastStatus for hidden objects.</summary>
    public static bool OnBridge(long reference) => Get(reference, Prop.OnBridge) != 0;

    /// <summary>Standing bridge deck: 0 none, 1 high bridge, 2 low bridge. Requires current sight; check LastStatus.</summary>
    public static int BridgeDeck(long cell) => (int)Get(cell, Prop.BridgeDeck);

    public static string GetText(long reference, Prop property)
    {
        int id = (int)Get(reference, property);
        return LastStatus == Status.Ok ? Text(id) : "";
    }

    public static Status Set(long reference, Prop property, long value) => Check(ClientImports.ClientSet(reference, (int)property, value));

    public static int GetMany(ReadOnlySpan<long> references, ReadOnlySpan<Prop> properties, Span<long> output)
    {
        if ((long)references.Length * properties.Length > output.Length) { Check((int)Status.Refused); return 0; }
        int count = 0;
        fixed (long* refs = references)
        fixed (Prop* props = properties)
        fixed (long* values = output)
            Check(ClientImports.ClientGetMany((int)refs, references.Length, (int)props, properties.Length, (int)values, (int)&count));
        return LastStatus == Status.Ok ? count : 0;
    }

    public static long VarGet(long scope, int id)
    {
        // Lookup returns -1 for a missing name, which the engine rejects as an invalid variable ID.
        if (id < 0) { Check((int)Status.NotFound); return 0; }
        long value = 0;
        Check(ClientImports.ClientVarGet(scope, id, (int)&value));
        return value;
    }

    public static FindResult Find(Query query, Span<long> output, long after = 0)
    {
        if (!query.CanSubmit(client: true)) { Check((int)Status.Refused); return default; }
        Span<byte> buffer = stackalloc byte[Query.MaxEncodedSize];
        int length = query.Encode(buffer, after);
        FindResult result = default;
        fixed (byte* pointer = buffer)
        fixed (long* values = output)
            Check(ClientImports.ClientFind((int)pointer, length, (int)values, output.Length, (int)&result));
        return result;
    }
}
