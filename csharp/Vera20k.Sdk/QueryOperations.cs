namespace Vera20k;

public sealed unsafe partial class Query
{
    public static Query Modifiers() => new(QueryScope.Modifiers);
    public static Query SuperWeapons() => new(QueryScope.SuperWeapons);

    public Query Country(long country) => Where(Prop.Country, Op.Eq, Vera20k.Types.Id(country));
    public Query WhereVariable(Var variable, Op op, long value)
        => WhereVariable(variable.Id, op, value);
    public Query WhereVariable(int variableId, Op op, long value)
        => WithClause(new Clause { Subject = (byte)FilterSubject.Var, Scope = (byte)VarTarget.Subject, Prop = variableId, Op = (byte)op, Value = value });
    public Query WithClause(Clause clause) { clauses.Add(clause); return this; }
    public FindResult Page(long[] output, long after = 0)
    {
        return Sim.Find(this, output, after);
    }
    public long First()
    {
        long[] output = new long[1];
        long after = 0;
        do
        {
            FindResult page = Page(output, after);
            if (Sim.LastStatus != Status.Ok) return Refs.None;
            if (page.Count > 0) return output[0];
            after = page.Next;
        } while (after != 0);
        return Refs.None;
    }
}
