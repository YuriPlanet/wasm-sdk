using System;
using System.Collections.Generic;
namespace Vera20k;

public sealed unsafe partial class Query
{
    internal const int MaxClauses = 16;
    internal const int MaxEncodedSize = QueryHeader.ByteSize + MaxClauses * Clause.ByteSize;
    internal bool CanEncode => clauses.Count <= MaxClauses;
    private QueryHeader header;
    private readonly List<Clause> clauses = new();

    public Query(QueryScope scope) : this((int)scope) { }
    public Query(int scope) { header.Scope = scope; }
    public static Query Objects() => new(QueryScope.Objects);
    public static Query Houses() => new(QueryScope.Houses);
    public static Query Cells() => new(QueryScope.Cells);
    public static Query Types(long type) => new Query(QueryScope.Types).OfType(type);
    public Query Near(long cell, int radius) { header.Area = (int)QueryArea.Circle; header.Cell = cell; header.Radius = radius; return this; }
    public Query Within(long cell, int width, int height) { header.Area = (int)QueryArea.Rect; header.Cell = cell; header.Radius = width; header.Height = height; return this; }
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
