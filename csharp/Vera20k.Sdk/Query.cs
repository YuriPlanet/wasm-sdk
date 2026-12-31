using System;
using System.Collections.Generic;
namespace Vera20k;

public sealed unsafe partial class Query
{
    internal const int MaxClauses = 16;
    internal const int MaxEncodedSize = QueryHeader.ByteSize + MaxClauses * Clause.ByteSize;
    private QueryHeader header;
    private readonly List<Clause> clauses = new();

    internal bool CanSubmit(bool client)
    {
        if (clauses.Count > MaxClauses) return false;
        if (header.Type == 0 || header.Scope is not (QueryScope.Cells or QueryScope.Objects or QueryScope.SuperWeapons))
            return true;
        if (header.Type >> 48 != 1) return false;
        var kind = Refs.TypeKind(header.Type);
        if (header.Scope == QueryScope.SuperWeapons) return kind == NameKind.SuperWeapon;
        if (kind == NameKind.TechnoType) return true;
        if (kind != NameKind.SuperWeapon || client) return false;

        // Invalid clauses on a superweapon targeting query stop the guest in the host.
        foreach (var clause in clauses)
        {
            if (clause.Subject != (byte)FilterSubject.Subject) return false;
            var prop = (Prop)clause.Prop;
            if (header.Scope == QueryScope.Cells
                ? prop != Prop.SuperTargetAdmits
                : prop is not (Prop.SuperAffected or Prop.SuperCaptureEligible or Prop.Owner))
                return false;
        }
        return true;
    }

    public Query(QueryScope scope) { header.Scope = scope; }
    public Query(int scope) : this((QueryScope)scope) { }
    public static Query Objects() => new(QueryScope.Objects);
    public static Query Houses() => new(QueryScope.Houses);
    public static Query Cells() => new(QueryScope.Cells);
    public static Query Types(long type) => new Query(QueryScope.Types).OfType(type);
    public Query Near(long cell, int radius) { header.Area = QueryArea.Circle; header.Cell = cell; header.Radius = radius; return this; }
    public Query Within(long cell, int width, int height) { header.Area = QueryArea.Rect; header.Cell = cell; header.Radius = width; header.Height = height; return this; }
    public Query OfType(long type) { header.Type = type; return this; }
    public Query OwnedBy(long house) { header.Owner = house; return this; }
    public Query SeenBy(long house) { header.Viewpoint = house; return this; }
    public Query Where(Prop property, Op op, long value)
    {
        clauses.Add(new Clause { Prop = (int)property, Op = (byte)op, Value = value });
        return this;
    }

    public Query ClearFilters() { clauses.Clear(); return this; }

    public byte[] Encode(long after = 0)
    {
        byte[] bytes = GC.AllocateUninitializedArray<byte>(QueryHeader.ByteSize + clauses.Count * Clause.ByteSize);
        Encode(bytes, after);
        return bytes;
    }

    public int Encode(Span<byte> destination, long after = 0)
    {
        int size = QueryHeader.ByteSize + clauses.Count * Clause.ByteSize;
        if (destination.Length < size) return 0;
        QueryHeader current = header;
        current.After = after;
        current.ClauseCount = clauses.Count;
        fixed (byte* pointer = destination)
        {
            *(QueryHeader*)pointer = current;
            for (int i = 0; i < clauses.Count; i++)
                *(Clause*)(pointer + QueryHeader.ByteSize + i * Clause.ByteSize) = clauses[i];
        }
        return size;
    }
}
