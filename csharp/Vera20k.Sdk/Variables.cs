namespace Vera20k;

public class Var
{
    private int resolved;
    public string Name { get; }
    public Var(int id, string name = "") { resolved = id; Name = name; }
    public static GlobalVar Local(int number) => new("", number);
    public static GlobalVar Global(int number) => new("", 100 + number);
    public int Id
    {
        get
        {
            if (resolved < 0 && Name.Length != 0) resolved = Sim.Lookup(NameKind.Variable, Name);
            return resolved;
        }
    }
    public long Read(long scope) => Sim.VarGet(scope, Id);
    public Status Write(long scope, long value) => Sim.VarSet(scope, Id, value);
}

public sealed class GlobalVar : Var
{
    public GlobalVar(string name, int id = -1) : base(id, name) { }
    public long Get() => Read(0);
    public Status Set(long value) => Write(0, value);
}

public sealed class HouseVar : Var
{
    public HouseVar(string name) : base(-1, name) { }
    public long Get(long house) => Read(house);
    public Status Set(long house, long value) => Write(house, value);
}

public sealed class ObjectVar : Var
{
    public ObjectVar(string name) : base(-1, name) { }
    public long Get(long target) => Read(target);
    public Status Set(long target, long value) => Write(target, value);
}
