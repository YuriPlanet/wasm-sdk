using System.Collections.Generic;
namespace Vera20k;

public sealed unsafe partial class Query
{
    internal const int MaxClauses = 16;
    internal const int MaxEncodedSize = QueryHeader.ByteSize + MaxClauses * Clause.ByteSize;
    internal bool CanEncode => clauses.Count <= MaxClauses;
    private QueryHeader header;
    private readonly List<Clause> clauses = new();

    public Query(int scope) { header.Scope = scope; }
    public static Query Objects() => new(0);
    public static Query Houses() => new(1);
    public static Query Cells() => new(2);
    public static Query Types(long type) => new Query(3).OfType(type);
    public Query Near(long cell, int radius) { header.Area = 1; header.Cell = cell; header.Radius = radius; return this; }
    public Query Within(long cell, int width, int height) { header.Area = 2; header.Cell = cell; header.Radius = width; header.Height = height; return this; }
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
        byte[] bytes = new byte[QueryHeader.ByteSize + clauses.Count * Clause.ByteSize];
        fixed (byte* pointer = bytes) EncodeInto(pointer, after);
        return bytes;
    }

    internal int EncodeInto(byte* pointer, long after)
    {
        QueryHeader current = header;
        current.After = after;
        current.ClauseCount = clauses.Count;
        *(QueryHeader*)pointer = current;
        for (int i = 0; i < clauses.Count; i++)
            *(Clause*)(pointer + QueryHeader.ByteSize + i * Clause.ByteSize) = clauses[i];
        return QueryHeader.ByteSize + clauses.Count * Clause.ByteSize;
    }
}
