using System;

namespace Vera20k;

public sealed unsafe partial class Query
{
    public static Query Projectiles() => new(QueryScope.Projectiles);
    /// <summary>Standard player seat only. Filters candidate carriers from the entering unit's viewpoint.</summary>
    public Query CanEnter(long unit) => SeenBy(unit).Where(Prop.CanEnter, Op.Eq, 1);
    public static Query Modifiers() => new(QueryScope.Modifiers);
    public static Query SuperWeapons() => new(QueryScope.SuperWeapons);

    public Query Country(long country) => Where(Prop.Country, Op.Eq, Vera20k.Types.Id(country));
    public Query WhereVariable(Var variable, Op op, long value)
        => WhereVariable(variable.Id, op, value);
    public Query WhereVariable(int variableId, Op op, long value)
        => WithClause(new Clause { Subject = (byte)FilterSubject.Var, Scope = (byte)VarTarget.Subject, Prop = variableId, Op = (byte)op, Value = value });
    public Query WithClause(Clause clause) { clauses.Add(clause); return this; }
    public FindResult Page(Span<long> output, long after = 0)
    {
        return Sim.Find(this, output, after);
    }
    /// <summary>Search one page only. Zero with Ok means exhausted; zero with Refused can mean
    /// an empty incomplete page or a host refusal. Use SearchFirst to distinguish progress
    /// from failure and continue searches across simulation frames.</summary>
    public long First()
    {
        Span<long> output = stackalloc long[1];
        FindResult page = Page(output);
        if (Sim.LastStatus != Status.Ok) return Refs.None;
        if (page.Count > 0) return output[0];
        if (page.Next != 0) Sim.Check((int)Status.Refused);
        return Refs.None;
    }
    /// <summary>Snapshot this query for one-page advances across simulation frames.</summary>
    public QuerySearch SearchFirst() => new(this);

    internal Query Snapshot()
    {
        var copy = new Query(header.Scope) { header = header };
        copy.clauses.AddRange(clauses);
        return copy;
    }
}
